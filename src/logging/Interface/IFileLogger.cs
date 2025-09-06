namespace logging.Interface;

public interface IFileLogger
{
    void Log(string fileName, string methodName, string logType, object data, string error = null!);
}
