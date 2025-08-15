using logging.Interface;
using logging.Model;
using Microsoft.Extensions.Options;

namespace logging.Service;

public class FileLogger : IFileLogger
{
    private readonly object _lockObject = new object();
    private readonly string _logFilePath;

    public FileLogger(IOptions<LogsSettings> settings)
    {
        _logFilePath = settings.Value.Directorio;
    }

    public void Log(string fileName, string methodName, string logType, string data, string error = null!)
    {
        // Verificación para saber si el log es de entrada o salida
        string typePrefix;
        if (logType == "0")
        {
            typePrefix = "INPUT:";
        }
        else if (logType == "1")
        {
            typePrefix = "OUTPUT:";
        }
        else
        {
            typePrefix = "LOG:"; // Tipo por defecto si no es 0 ni 1
        }

        string fileNameFN = GetDynamicLogFileName(fileName);

        // Formato de la cadena de log
        string logEntry = $"{DateTime.Now:MM/dd/yyyy h:mm:ss tt} - METODO: {methodName} - {typePrefix} {data}";

        string filePath = Path.Combine(_logFilePath, fileNameFN);

        // Asegurar que el directorio existe antes de escribir
        string? directoryPath = Path.GetDirectoryName(filePath);

        if (directoryPath != null && !Directory.Exists(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        // Escribir en el archivo de forma segura
        lock (_lockObject)
        {
            File.AppendAllText(filePath, logEntry + Environment.NewLine);
        }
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
}
