using System;

public class ConsoleInput : IInputSource
{
    public string ReadLine()
    {
        return Console.ReadLine();
    }
}
