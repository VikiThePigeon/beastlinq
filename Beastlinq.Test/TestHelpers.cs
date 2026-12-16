using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

// Підміна клавіатури: віддає заготовлені команди, потім null
public class ScriptedInput : IInputSource
{
    private readonly Queue<string> lines;

    public ScriptedInput(params string[] commands)
    {
        lines = new Queue<string>(commands);
    }

    public string ReadLine()
    {
        return lines.Count == 0 ? null : lines.Dequeue();
    }
}

[TestClass]
public class TestSetup
{
    public static string DefaultLog;

    // всі тести пишуть лог у тимчасовий файл, а не в game.log
    [AssemblyInitialize]
    public static void Init(TestContext context)
    {
        DefaultLog = Path.Combine(Path.GetTempPath(), "beastlinq_tests.log");
        Logger.FilePath = DefaultLog;
    }
}

public abstract class TempFilesTest
{
    private readonly List<string> files = new List<string>();

    protected string TempFile(string content = null)
    {
        string path = Path.Combine(Path.GetTempPath(), "beastlinq_" + Guid.NewGuid().ToString("N") + ".txt");
        files.Add(path);
        if (content != null)
            File.WriteAllText(path, content);
        return path;
    }

    [TestCleanup]
    public void DeleteTempFiles()
    {
        foreach (string f in files)
        {
            try { if (File.Exists(f)) File.Delete(f); } catch (IOException) { }
        }
        files.Clear();
    }
}
