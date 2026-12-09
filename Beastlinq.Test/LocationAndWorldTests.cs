using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class LocationAndWorldTests
{
    [TestMethod]
    public void Connect_LinksBothWays()
    {
        Location a = new Location("A");
        Location b = new Location("B");
        a.Connect(b);
        Assert.AreSame(b, a.Neighbours[0]);
        Assert.AreSame(a, b.Neighbours[0]);
    }

    [TestMethod]
    public void Wild_IsFifoQueue_AndReturnsNullWhenEmpty()
    {
        Location l = new Location("L");
        Creature c1 = new FireCreature("One", 10, 1);
        Creature c2 = new FireCreature("Two", 10, 1);
        l.AddWild(c1);
        l.AddWild(c2);

        Assert.AreSame(c1, l.GetWild());
        Assert.AreSame(c2, l.GetWild());
        Assert.IsNull(l.GetWild());
    }

    // поліморфізм: OnEnter у місті лікує, у звичайній локації - ні
    [TestMethod]
    public void OnEnter_CityHeals_PlainLocationDoesNot()
    {
        Creature c = new FireCreature("F", 10, 1);
        Player p = new Player("Evo", new Location("Start"));
        p.AddCreature(c);

        c.TakeDamage(6);
        new Location("Field").OnEnter(p);
        Assert.AreEqual(4, c.HP);

        new CityLocation("City").OnEnter(p);
        Assert.AreEqual(10, c.HP);
    }

    [TestMethod]
    public void GameWorld_Start_IsCityLocation()
    {
        GameWorld w = GameWorld.CreateDefault();
        Assert.IsInstanceOfType(w.Start, typeof(CityLocation));
        Assert.AreEqual(2, w.Start.Neighbours.Count);
    }

    [TestMethod]
    public void GameWorld_HasWildCreaturesInFirstLocation()
    {
        GameWorld w = GameWorld.CreateDefault();
        Creature wild = w.Get("Field").GetWild();
        Assert.IsNotNull(wild);
        Assert.AreEqual("Shorat", wild.Name);
    }

    [TestMethod]
    public void GameWorld_UnknownLocation_Throws()
    {
        GameWorld w = GameWorld.CreateDefault();
        Assert.ThrowsExactly<GameDataException>(() => w.Get("Mars"));
        Assert.ThrowsExactly<GameDataException>(() => w.Get(null));
    }
}
