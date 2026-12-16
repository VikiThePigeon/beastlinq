using System;

// Власний виняток: помилки даних гри (файли, збереження, невідомі типи)
public class GameDataException : Exception
{
    public GameDataException(string message) : base(message)
    {
    }

    public GameDataException(string message, Exception inner) : base(message, inner)
    {
    }
}
