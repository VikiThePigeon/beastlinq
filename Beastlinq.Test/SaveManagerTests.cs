using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class SaveManagerTests : TempFilesTest
{
    [TestMethod]
    public void SaveThenLoad_RestoresEverything()
    {
        GameWorld world = GameWorld.CreateDefault();
        Player p = new Player("Evo", world.Get("Field"));
        Creature c = new FireCreature("Flaminny", 45, 12, new AttackMove("Ember", 20), new HealMove("Rest", 7));
        c.TakeDamage(15);
        p.AddCreature(c);
        p.AddCreature(new LightCreature("Mappy", 40, 10));

        string path = TempFile();
        SaveManager.Save(p, path);
        Player loaded = SaveManager.Load(path, world);

        Assert.AreEqual("Evo", loaded.Name);
        Assert.AreEqual("Field", loaded.Current.Name);
        Assert.AreEqual(2, loaded.Party.Count);

        Creature lc = loaded.Party[0];
        Assert.AreEqual("Fire", lc.Element);
        Assert.AreEqual("Flaminny", lc.Name);
        Assert.AreEqual(30, lc.HP);
        Assert.AreEqual(45, lc.MaxHP);
        Assert.AreEqual(12, lc.Attack);
        Assert.AreEqual(2, lc.Moves.Count);
        Assert.IsInstanceOfType(lc.Moves[0], typeof(AttackMove));
        Assert.IsInstanceOfType(lc.Moves[1], typeof(HealMove));
        Assert.AreEqual(7, lc.Moves[1].Power);
        Assert.AreEqual("Light", loaded.Party[1].Element);
    }

    [TestMethod]
    public void Load_MissingFile_ThrowsGameDataException()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Load_Garbage_ThrowsGameDataException()
    {
        string path = TempFile("this is not a save file");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Load_UnknownLocation_ThrowsGameDataException()
    {
        string path = TempFile("player=Evo\nlocation=Mars\n");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Load_BadNumber_ThrowsGameDataException()
    {
        string path = TempFile("player=Evo\nlocation=City\ncreature=Fire|X|abc|10|5|A:Hit:5\n");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Load_HpAboveMax_ThrowsGameDataException()
    {
        string path = TempFile("player=Evo\nlocation=City\ncreature=Fire|X|10|99|5|A:Hit:5\n");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Load_UnknownElement_ThrowsGameDataException()
    {
        string path = TempFile("player=Evo\nlocation=City\ncreature=Plasma|X|10|10|5|A:Hit:5\n");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Load_MissingPlayerOrLocation_ThrowsGameDataException()
    {
        string path = TempFile("player=Evo\n");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Load(path, GameWorld.CreateDefault()));
    }

    [TestMethod]
    public void Save_ToNonExistingFolder_ThrowsGameDataException()
    {
        Player p = new Player("Evo", new Location("City"));
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "save.txt");
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Save(p, path));
    }

    [TestMethod]
    public void Save_NameWithForbiddenCharacter_Throws()
    {
        Player p = new Player("Evo", new Location("City"));
        p.AddCreature(new FireCreature("Bad|Name", 10, 1));
        Assert.ThrowsExactly<GameDataException>(() => SaveManager.Save(p, TempFile()));
    }

    [TestMethod]
    public void Save_NullPlayer_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SaveManager.Save(null, TempFile()));
    }
}
