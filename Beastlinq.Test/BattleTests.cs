using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class BattleTests
{
    private static Player PlayerWith(Creature c)
    {
        Player p = new Player("Evo", new Location("Start"));
        p.AddCreature(c);
        return p;
    }

    [TestMethod]
    public void Flee_EndsBattle_WithoutCatching()
    {
        Player p = PlayerWith(new FireCreature("Me", 50, 10));
        Creature enemy = new DarkCreature("Foe", 30, 5);
        Battle b = new Battle(p, enemy, new ScriptedInput("3"));
        b.Start();
        Assert.IsFalse(b.Caught);
        Assert.AreEqual(1, p.Party.Count);
        Assert.IsFalse(enemy.IsDead);
    }

    [TestMethod]
    public void InvalidChoice_IsRetried_ThenFlee()
    {
        Player p = PlayerWith(new FireCreature("Me", 50, 10));
        Battle b = new Battle(p, new DarkCreature("Foe", 30, 5), new ScriptedInput("abc", "", "3"));
        b.Start();
        Assert.IsFalse(b.Caught);
        // жодного ходу не було зроблено - наш крітер здоровий
        Assert.AreEqual(50, p.GetActive().HP);
    }

    [TestMethod]
    public void EndOfInput_IsTreatedAsFlee()
    {
        Player p = PlayerWith(new FireCreature("Me", 50, 10));
        Battle b = new Battle(p, new DarkCreature("Foe", 30, 5), new ScriptedInput());
        b.Start();   // не повинно зависнути чи впасти
        Assert.IsFalse(b.Caught);
    }

    [TestMethod]
    public void InvalidMoveNumber_DoesNotSpendTurn()
    {
        Player p = PlayerWith(new FireCreature("Me", 50, 10, new AttackMove("Hit", 5)));
        Battle b = new Battle(p, new DarkCreature("Foe", 30, 20), new ScriptedInput("1", "9", "3"));
        b.Start();
        Assert.AreEqual(50, p.GetActive().HP);   // ворог не атакував
    }

    [TestMethod]
    public void Catch_AlwaysSucceeds_WhenEnemyAlmostDead()
    {
        // шанс = 30 + (100 - 1) = 129% - гарантований
        Player p = PlayerWith(new FireCreature("Me", 50, 10));
        Creature enemy = new WaterCreature("Foe", 100, 5);
        enemy.TakeDamage(99);

        Battle b = new Battle(p, enemy, new ScriptedInput("2"));
        b.Start();

        Assert.IsTrue(b.Caught);
        Assert.AreEqual(2, p.Party.Count);
        Assert.AreEqual(100, enemy.HP);   // піймана істота лікується
    }

    [TestMethod]
    public void Attack_KillsEnemy_AndEndsBattle()
    {
        Player p = PlayerWith(new FireCreature("Me", 50, 10, new AttackMove("Big", 50)));
        Creature enemy = new LightCreature("Foe", 10, 5);

        Battle b = new Battle(p, enemy, new ScriptedInput("1", "1"));
        b.Start();

        Assert.IsTrue(enemy.IsDead);
        Assert.IsFalse(b.Caught);
        Assert.AreEqual(50, p.GetActive().HP);   // ворог помер до своєї атаки
    }

    [TestMethod]
    public void WeakPlayerCreature_Faints()
    {
        Player p = PlayerWith(new FireCreature("Me", 1, 1, new AttackMove("Tiny", 1)));
        Creature enemy = new DarkCreature("Foe", 1000, 50);

        Battle b = new Battle(p, enemy, new ScriptedInput("1", "1"));
        b.Start();

        Assert.IsTrue(p.AllDead());
        Assert.IsFalse(b.Caught);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Player p = PlayerWith(new FireCreature("Me", 50, 10));
        Creature e = new DarkCreature("Foe", 30, 5);
        Assert.ThrowsExactly<ArgumentNullException>(() => new Battle(null, e, new ScriptedInput()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new Battle(p, null, new ScriptedInput()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new Battle(p, e, null));
    }
}
