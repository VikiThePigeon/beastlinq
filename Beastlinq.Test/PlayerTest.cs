using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class PlayerTests
{
    private static Player NewPlayer(out Location start)
    {
        start = new Location("A");
        return new Player("Evo", start);
    }

    [TestMethod]
    public void AddCreature_AddsToParty()
    {
        Location a;
        Player p = NewPlayer(out a);
        p.AddCreature(new FireCreature("F", 10, 1));
        Assert.AreEqual(1, p.Party.Count);
    }

    [TestMethod]
    public void AddCreature_NullIsIgnored()
    {
        Location a;
        Player p = NewPlayer(out a);
        p.AddCreature(null);
        Assert.AreEqual(0, p.Party.Count);
    }

    [TestMethod]
    public void Party_CannotBeModifiedFromOutside()
    {
        Location a;
        Player p = NewPlayer(out a);
        Assert.IsFalse(p.Party is List<Creature>);
    }

    [TestMethod]
    public void GetActive_SkipsDeadCreatures()
    {
        Location a;
        Player p = NewPlayer(out a);
        Creature first = new FireCreature("F1", 10, 1);
        Creature second = new FireCreature("F2", 10, 1);
        p.AddCreature(first);
        p.AddCreature(second);
        first.TakeDamage(999);
        Assert.AreSame(second, p.GetActive());
    }

    [TestMethod]
    public void AllDead_TrueOnlyWhenEveryoneIsDead()
    {
        Location a;
        Player p = NewPlayer(out a);
        Creature c = new FireCreature("F", 10, 1);
        p.AddCreature(c);
        Assert.IsFalse(p.AllDead());
        c.TakeDamage(999);
        Assert.IsTrue(p.AllDead());
        Assert.IsNull(p.GetActive());
    }

    [TestMethod]
    public void HealAll_RestoresEveryCreature()
    {
        Location a;
        Player p = NewPlayer(out a);
        Creature c = new FireCreature("F", 10, 1);
        p.AddCreature(c);
        c.TakeDamage(7);
        p.HealAll();
        Assert.AreEqual(10, c.HP);
    }

    [TestMethod]
    public void MoveTo_And_GoBack_UseHistoryStack()
    {
        Location a;
        Player p = NewPlayer(out a);
        Location b = new Location("B");
        Location c = new Location("C");

        p.MoveTo(b);
        p.MoveTo(c);
        Assert.AreSame(c, p.Current);

        Assert.IsTrue(p.GoBack());
        Assert.AreSame(b, p.Current);
        Assert.IsTrue(p.GoBack());
        Assert.AreSame(a, p.Current);
        Assert.IsFalse(p.GoBack());
    }

    [TestMethod]
    public void Respawn_MovesHome_HealsAndClearsHistory()
    {
        Location a;
        Player p = NewPlayer(out a);
        Location home = new Location("Home");
        Creature c = new FireCreature("F", 10, 1);
        p.AddCreature(c);
        p.MoveTo(new Location("B"));
        c.TakeDamage(999);

        p.Respawn(home);

        Assert.AreSame(home, p.Current);
        Assert.AreEqual(10, c.HP);
        Assert.IsFalse(p.GoBack());
    }
}
