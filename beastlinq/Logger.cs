using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

// Логування в файл. Сам логер ніколи не валить гру: якщо файл недоступний, помилка ковтається.
public static class Logger
{
    private static readonly object sync = new object();

    // шлях абсолютний (поруч з exe), а не відносний "game.log"
    public static readonly string DefaultPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "game.log");

    public static string FilePath { get; set; } = DefaultPath;

    public static void Info(string message)
    {
        Write("INFO", message);
    }

    public static void Warn(string message)
    {
        Write("WARN", message);
    }

    // пишемо весь ланцюжок винятків (InnerException) і stack trace
    public static void Error(string message, Exception ex = null)
    {
        StringBuilder sb = new StringBuilder(message);
        for (Exception e = ex; e != null; e = e.InnerException)
        {
            sb.Append(" | ").Append(e.GetType().Name).Append(": ").Append(e.Message);
        }
        if (ex != null && ex.StackTrace != null)
        {
            sb.Append(Environment.NewLine).Append(ex.StackTrace);
        }
        Write("ERROR", sb.ToString());
    }

    private static void Write(string level, string message)
    {
        try
        {
            // InvariantCulture: формат дати не залежить від мови Windows
            string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            string line = time + " [" + level + "] " + message + Environment.NewLine;
            lock (sync)
            {
                File.AppendAllText(FilePath, line);
            }
        }
        catch (Exception ex)
        {
            // логування не повинно ламати гру, але причину видно у вікні Output (Debug)
            Debug.WriteLine("Logger failed: " + ex.Message);
        }
    }
}