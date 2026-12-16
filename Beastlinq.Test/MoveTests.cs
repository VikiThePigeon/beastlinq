using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class MoveTests
{
    [TestMethod]
    public void AttackMove_SuperEffective_DealsBoostedDamage()
    {
        // шкода = 20 + 12/2 = 26, помножити на 1.5 = 39
        Creature user = new FireCreature("Flam", 50, 12);
        Creature target = new GrassCreature("Gr", 100, 5);
        new AttackMove("Ember", 20).Use(user, target);
        Assert.AreEqual(61, target.HP);
    }

    [TestMethod]
    public void AttackMove_NotVeryEffective_DealsReducedDamage()
    {
        // 26 * 0.5 = 13
        Creature user = new FireCreature("Flam", 50, 12);
        Creature target = new WaterCreature("Wa", 100, 5);
        new AttackMove("Ember", 20).Use(user, target);
        Assert.AreEqual(87, target.HP);
    }

    [TestMethod]
    public void AttackMove_Neutral_DealsNormalDamage()
    {
        Creature user = new FireCreature("Flam", 50, 12);
        Creature target = new LightCreature("Li", 100, 5);
        new AttackMove("Ember", 20).Use(user, target);
        Assert.AreEqual(74, target.HP);
    }

    [TestMethod]
    public void HealMove_RestoresUserAndDoesNotTouchTarget()
    {
        Creature user = new WaterCreature("Lumi", 50, 5);
        Creature target = new FireCreature("Flam", 50, 5);
        user.TakeDamage(30);
        new HealMove("Slime", 10).Use(user, target);
        Assert.AreEqual(30, user.HP);
        Assert.AreEqual(50, target.HP);
    }

    // поліморфізм: працюємо з базовим типом Move, а поведінка різна
    [TestMethod]
    public void Use_BehavesDifferentlyForDifferentMoveTypes()
    {
        Creature user = new FireCreature("Flam", 50, 10);
        Creature target = new LightCreature("Li", 50, 10);
        user.TakeDamage(20);

        Move attack = new AttackMove("Hit", 10);
        Move heal = new HealMove("Rest", 10);

        attack.Use(user, target);
        Assert.IsTrue(target.HP < 50);
        Assert.AreEqual(30, user.HP);

        heal.Use(user, target);
        Assert.AreEqual(40, user.HP);
    }

    [TestMethod]
    public void Constructor_NegativePower_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new AttackMove("Bad", -1));
    }

    [TestMethod]
    public void Constructor_EmptyName_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new HealMove("", 5));
    }
}
