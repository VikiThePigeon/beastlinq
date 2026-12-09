using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class CreatureTests
{
    [TestMethod]
    public void TakeDamage_ReducesHp()
    {
        Creature c = new FireCreature("Flam", 40, 10);
        c.TakeDamage(15);
        Assert.AreEqual(25, c.HP);
    }

    [TestMethod]
    public void TakeDamage_HpNeverBelowZero_AndCreatureDies()
    {
        Creature c = new FireCreature("Flam", 40, 10);
        c.TakeDamage(999);
        Assert.AreEqual(0, c.HP);
        Assert.IsTrue(c.IsDead);
    }

    [TestMethod]
    public void TakeDamage_NegativeValueIsIgnored()
    {
        Creature c = new FireCreature("Flam", 40, 10);
        c.TakeDamage(-10);
        Assert.AreEqual(40, c.HP);
    }

    [TestMethod]
    public void Restore_CannotExceedMaxHp()
    {
        Creature c = new FireCreature("Flam", 40, 10);
        c.TakeDamage(10);
        c.Restore(50);
        Assert.AreEqual(40, c.HP);
    }

    [TestMethod]
    public void Heal_RestoresFullHp()
    {
        Creature c = new FireCreature("Flam", 40, 10);
        c.TakeDamage(35);
        c.Heal();
        Assert.AreEqual(40, c.HP);
    }

    [TestMethod]
    public void Constructor_InvalidHp_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new FireCreature("X", 0, 5));
    }

    [TestMethod]
    public void Constructor_EmptyName_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new FireCreature("  ", 10, 5));
    }

    [TestMethod]
    public void Constructor_NegativeAttack_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new FireCreature("X", 10, -1));
    }

    [TestMethod]
    public void Constructor_WithoutMoves_GetsTwoDefaultMoves()
    {
        Creature c = new GrassCreature("Gr", 10, 1);
        Assert.AreEqual(2, c.Moves.Count);
    }

    [TestMethod]
    public void Moves_CannotBeModifiedFromOutside()
    {
        Creature c = new GrassCreature("Gr", 10, 1);
        Assert.IsFalse(c.Moves is List<Move>);
    }

    [TestMethod]
    public void Element_IsDefinedByDerivedClass()
    {
        Assert.AreEqual("Fire", new FireCreature("a", 1, 1).Element);
        Assert.AreEqual("Water", new WaterCreature("a", 1, 1).Element);
        Assert.AreEqual("Grass", new GrassCreature("a", 1, 1).Element);
        Assert.AreEqual("Dark", new DarkCreature("a", 1, 1).Element);
        Assert.AreEqual("Light", new LightCreature("a", 1, 1).Element);
    }

    // поліморфізм: той самий виклик - різний результат залежно від типу
    [TestMethod]
    public void GetMultiplier_DependsOnCreatureType()
    {
        Assert.AreEqual(1.5, new FireCreature("a", 1, 1).GetMultiplier("Grass"));
        Assert.AreEqual(0.5, new FireCreature("a", 1, 1).GetMultiplier("Water"));
        Assert.AreEqual(1.0, new FireCreature("a", 1, 1).GetMultiplier("Dark"));
        Assert.AreEqual(1.5, new WaterCreature("a", 1, 1).GetMultiplier("Fire"));
        Assert.AreEqual(1.5, new GrassCreature("a", 1, 1).GetMultiplier("Water"));
        Assert.AreEqual(1.5, new DarkCreature("a", 1, 1).GetMultiplier("Light"));
        Assert.AreEqual(1.5, new LightCreature("a", 1, 1).GetMultiplier("Dark"));
    }
}
