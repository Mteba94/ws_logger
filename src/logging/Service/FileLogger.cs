using logging.Interface;
using logging.Model;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Channels;

namespace logging.Service;

public class FileLogger : IFileLogger, IDisposable
{
    private readonly Channel<string> _logChannel;
    private readonly string _logFilePath;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _backgroundTask;

    public static readonly JsonSerializerOptions _options = new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public FileLogger(IOptions<LogsSettings> settings)
    {
        _logFilePath = settings.Value.Directorio;
        _logChannel = Channel.CreateUnbounded<string>();
        _backgroundTask = Task.Run(() => ProcessQueueAsync());
    }

    public void Log(string fileName, string methodName, string logType, object data, string error = null!)
    {
        string jsonString = "{}";
        try
        {
            if (data != null)
                jsonString = JsonSerializer.Serialize(data, _options);
        }
        catch
        {
            jsonString = data?.ToString() ?? "{}";
        }


        string typePrefix = logType switch
        {
            "0" => "INPUT:",
            "1" => "OUTPUT:",
            _ => "LOG:"
        };

        string logEntry = $"{DateTime.Now:MM/dd/yyyy h:mm:ss tt} - METODO: {methodName} - {typePrefix} {jsonString}";

        string fileNameFN = GetDynamicLogFileName(fileName);
        string dynamicDirectoryPath = GetDynamicLogDirectoryPath();
        string filePath = Path.Combine(dynamicDirectoryPath, fileNameFN);

        if (!Directory.Exists(dynamicDirectoryPath))
        {
            Directory.CreateDirectory(dynamicDirectoryPath);
        }

        _logChannel.Writer.TryWrite(filePath + "|" + logEntry);
    }


    private async Task ProcessQueueAsync()
    {
        await foreach (var item in _logChannel.Reader.ReadAllAsync(_cts.Token))
        {
            try
            {
                var parts = item.Split('|', 2);
                var filePath = parts[0];
                var logEntry = parts[1];

                await File.AppendAllTextAsync(filePath, logEntry + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // Aquí puedes loguear a otro destino si quieres fallbacks
            }
        }
    }

    private string GetDynamicLogDirectoryPath()
    {
        var now = DateTime.Now;
        string year = now.Year.ToString();
        string month = now.ToString("MMMM", CultureInfo.CurrentCulture); // Nombre del mes
        string day = now.Day.ToString();

        // Combina la ruta base con las carpetas dinámicas
        return Path.Combine(_logFilePath, year, month, day);
    }

    private string GetDynamicLogFileName(string filename)
    {
        var now = DateTime.Now;
        int hour = now.Hour;

        // Calcula el inicio del intervalo de 2 horas (00, 02, 04, etc.)
        int startHour = (hour / 2) * 2;
        int endHour = startHour + 2;

        // Formato para el nombre del archivo: "api_congreso 08-10 Hrs.txt"
        // El formato D2 asegura que los números de una sola cifra tengan un cero al inicio (ej. 08).
        string fileNameFN = $"{filename} {startHour:D2}-{endHour:D2}Hrs.txt";

        return fileNameFN;
    }

    public void Dispose()
    {
        _logChannel.Writer.Complete();
        _cts.Cancel();

        try
        {
            _backgroundTask.Wait();
        }
        catch (AggregateException)
        {
            // Ignora errores si se canceló
        }
    }
}
