using System;
using System.IO;
using System.Text;
using Microsoft.UI.Xaml;

namespace GoProMediaManager.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        try
        {
            // Explicitly initialize Windows App SDK bootstrap if unpackaged on Windows
            if (OperatingSystem.IsWindows())
            {
                try
                {
                    Microsoft.Windows.ApplicationModel.DynamicDependency.Bootstrap.Initialize(0x00010006); // 1.6
                }
                catch (Exception bootstrapEx)
                {
                    LogStartupError("Windows App SDK Bootstrap initialization warning: " + bootstrapEx.Message);
                }
            }

            Application.Start((p) =>
            {
                var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(
                    Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
                System.Threading.SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }
        catch (Exception ex)
        {
            LogStartupError("Fatal startup error in Application.Start: " + ex.ToString());
        }
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogStartupError("Global Unhandled Exception: " + ex.ToString());
        }
    }

    private static void LogStartupError(string message)
    {
        try
        {
            string logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GoProMediaManager",
                "logs");

            Directory.CreateDirectory(logDir);
            string errorLogPath = Path.Combine(logDir, "startup_error.log");

            string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
            File.AppendAllText(errorLogPath, logLine, Encoding.UTF8);
        }
        catch
        {
            // Fallback ignore if logging fails
        }
    }
}
