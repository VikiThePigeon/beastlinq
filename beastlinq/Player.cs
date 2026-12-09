using System;
using System.Collections.Generic;

class Player
{
    //стартові стати(лока імя) інкапсуляція шоб не можна було змінювати локацію ззовні і монстра теж
    public string Name { get; private set; }
    public Location Current { get; private set; }
    private readonly List<Creature> party = new List<Creature>();
    private readonly Stack<Location> history = new Stack<Location>();//history of locations
    public IReadOnlyList<Creature> Party
    {
        get { return party.AsReadOnly(); }
    }
    public Player(string name, Location start)
    {
        Name = name;
        Current = start;
    }
    //метод додавання крітера в команду
    public void AddCreature(Creature c)
    {
        if (c == null)
        {
            Logger.Warn("AddCreature called with null");
            return;
        }
        party.Add(c);
        Logger.Info(Name + " got " + c.Name);
    }
    //перший крітер
    public Creature GetActive()
    {
        foreach (Creature c in Party)
        {
            if (!c.IsDead())
                return c;
        }
        return null;
    }
    //метод перевірки чи померли всі чувачки
    public bool AllDead()
    {
        return GetActive() == null;
    }
    //хілка
    public void HealAll()
    {
        foreach (Creature c in Party)
        {
            c.Heal();
        }
    }
    public void MoveTo(Location next)
    {
        history.Push(Current);
        Logger.Info(Name + " moved from " + Current.Name + " to " + next.Name);
        Current = next;
    }
    public bool GoBack()
    {
        if (History.Count > 0)
        {
            Current = history.Pop();
            Logger.Info(Name + " went back to " + Current.Name);
            return true;
        }
        return false;
    }
    //респавн після смерті
    public void Respawn(Location home)
    {
        Current = home;
        history.Clear();
        HealAll();
        Logger.Info(Name + " respawned in " + home.Name);
    }
}
