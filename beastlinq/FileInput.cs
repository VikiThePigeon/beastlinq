using System;
using System.Collections.Generic;
using System.IO;

// Читає команди гравця з текстового файлу (по одній в рядку)
public class FileInput : IInputSource
{
    private readonly Queue<string> lines;

    public FileInput(string path)
    {
        try
        {
            lines = new Queue<string>(File.ReadAllLines(path));
            Logger.Info("Input file loaded: " + path + " (" + lines.Count + " lines)");
        }
        catch (IOException ex)
        {
            Logger.Error("Cannot read input file " + path, ex);
            throw new GameDataException("Cannot read input file '" + path + "': " + ex.Message, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            Logger.Error("No access to input file " + path, ex);
            throw new GameDataException("No access to input file '" + path + "'.", ex);
        }
    }

    public string ReadLine()
    {
        if (lines.Count == 0)
            return null;
        string line = lines.Dequeue();
        Console.WriteLine("> " + line);   // показуємо, що саме було "введено"
        return line;
    }
}
