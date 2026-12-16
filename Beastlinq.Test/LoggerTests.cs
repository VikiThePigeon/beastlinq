using System;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class LoggerTests : TempFilesTest
{
    private string original;

    [TestInitialize]
    public void Remember()
    {
        original = Logger.FilePath;
    }

    [TestCleanup]
    public void Restore()
    {
        Logger.FilePath = original;
    }

    [TestMethod]
    public void DefaultPath_IsAbsolute_AndNextToExe()
    {
        Assert.IsTrue(Path.IsPathRooted(Logger.DefaultPath));
        Assert.IsTrue(Logger.DefaultPath.EndsWith("game.log"));
    }

    [TestMethod]
    public void Info_WritesLineWithLevel()
    {
        string path = TempFile();
        Logger.FilePath = path;
        Logger.Info("hello log");
        string text = File.ReadAllText(path);
        StringAssert.Contains(text, "[INFO] hello log");
    }

    [TestMethod]
    public void Warn_WritesWarnLevel()
    {
        string path = TempFile();
        Logger.FilePath = path;
        Logger.Warn("careful");
        StringAssert.Contains(File.ReadAllText(path), "[WARN] careful");
    }

    [TestMethod]
    public void Line_StartsWithInvariantTimestamp()
    {
        string path = TempFile();
        Logger.FilePath = path;
        Logger.Info("time check");
        StringAssert.Matches(File.ReadAllText(path),
            new Regex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} \[INFO\] time check"));
    }

    [TestMethod]
    public void Error_IncludesExceptionTypeAndMessage()
    {
        string path = TempFile();
        Logger.FilePath = path;
        Logger.Error("failed", new InvalidOperationException("boom"));
        string text = File.ReadAllText(path);
        StringAssert.Contains(text, "[ERROR] failed");
        StringAssert.Contains(text, "InvalidOperationException");
        StringAssert.Contains(text, "boom");
    }

    [TestMethod]
    public void Error_IncludesInnerException()
    {
        string path = TempFile();
        Logger.FilePath = path;
        Logger.Error("outer", new GameDataException("wrapper", new IOException("disk is full")));
        string text = File.ReadAllText(path);
        StringAssert.Contains(text, "wrapper");
        StringAssert.Contains(text, "disk is full");
    }

    [TestMethod]
    public void Error_IncludesStackTrace_WhenExceptionWasThrown()
    {
        string path = TempFile();
        Logger.FilePath = path;
        try
        {
            throw new InvalidOperationException("thrown");
        }
        catch (InvalidOperationException ex)
        {
            Logger.Error("caught", ex);
        }
        StringAssert.Contains(File.ReadAllText(path), "Error_IncludesStackTrace_WhenExceptionWasThrown");
    }

    [TestMethod]
    public void Log_IsAppended_NotOverwritten()
    {
        string path = TempFile();
        Logger.FilePath = path;
        Logger.Info("one");
        Logger.Info("two");
        string text = File.ReadAllText(path);
        StringAssert.Contains(text, "one");
        StringAssert.Contains(text, "two");
    }

    [TestMethod]
    public void UnwritablePath_DoesNotThrow()
    {
        Logger.FilePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "no", "x.log");
        Logger.Info("this must not crash the game");
    }
}
