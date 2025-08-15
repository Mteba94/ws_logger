namespace logging.Interface;

public interface IFileLogger
{
    void Log(string fileName, string methodName, string logType, string data, string error = null!);
}
