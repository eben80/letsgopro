using System;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.Core.Logging;

public class StructuredFileLogger : ILogger
{
    private readonly string _categoryName;
    private readonly string _logFilePath;
    private static readonly object _lock = new();

    public StructuredFileLogger(string categoryName, string logFilePath)
    {
        _categoryName = categoryName;
        _logFilePath = logFilePath;

        string? dir = Path.GetDirectoryName(logFilePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;

        string message = formatter(state, exception);
        string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        string logLine = $"[{time}] [{logLevel}] [{_categoryName}] {message}";

        if (exception != null)
        {
            logLine += $"{Environment.NewLine}Exception: {exception.GetType().FullName}: {exception.Message}{Environment.NewLine}{exception.StackTrace}";
        }

        lock (_lock)
        {
            try
            {
                using var stream = new FileStream(_logFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(stream, Encoding.UTF8);
                writer.WriteLine(logLine);
            }
            catch
            {
                // Ignore logging write failures
            }
        }
    }
}

public class StructuredFileLoggerProvider : ILoggerProvider
{
    private readonly string _logFilePath;

    public StructuredFileLoggerProvider(string? customLogPath = null)
    {
        _logFilePath = customLogPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GoProMediaManager",
            "logs",
            "app.log");
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new StructuredFileLogger(categoryName, _logFilePath);
    }

    public string LogFilePath => _logFilePath;

    public void Dispose() { }
}
