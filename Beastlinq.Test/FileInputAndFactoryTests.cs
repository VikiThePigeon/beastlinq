using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class FileInputAndFactoryTests : TempFilesTest
{
    [TestMethod]
    public void FileInput_ReadsLinesInOrder_ThenNull()
    {
        FileInput input = new FileInput(TempFile("first\nsecond\n"));
        Assert.AreEqual("first", input.ReadLine());
        Assert.AreEqual("second", input.ReadLine());
        Assert.IsNull(input.ReadLine());
    }

    [TestMethod]
    public void FileInput_MissingFile_ThrowsGameDataException()
    {
        Assert.ThrowsExactly<GameDataException>(() => new FileInput("definitely_missing_file_12345.txt"));
    }

    [TestMethod]
    public void Factory_CreatesCorrectTypes()
    {
        Assert.IsInstanceOfType(CreatureFactory.Create("Fire", "a", 10, 1), typeof(FireCreature));
        Assert.IsInstanceOfType(CreatureFactory.Create("Water", "a", 10, 1), typeof(WaterCreature));
        Assert.IsInstanceOfType(CreatureFactory.Create("Grass", "a", 10, 1), typeof(GrassCreature));
        Assert.IsInstanceOfType(CreatureFactory.Create("Dark", "a", 10, 1), typeof(DarkCreature));
        Assert.IsInstanceOfType(CreatureFactory.Create("Light", "a", 10, 1), typeof(LightCreature));
    }

    [TestMethod]
    public void Factory_UnknownElement_Throws()
    {
        Assert.ThrowsExactly<GameDataException>(() => CreatureFactory.Create("Plasma", "a", 10, 1));
    }

    [TestMethod]
    public void Factory_CreatesMoves_AndRejectsUnknownKind()
    {
        Assert.IsInstanceOfType(CreatureFactory.CreateMove("A", "x", 5), typeof(AttackMove));
        Assert.IsInstanceOfType(CreatureFactory.CreateMove("H", "x", 5), typeof(HealMove));
        Assert.ThrowsExactly<GameDataException>(() => CreatureFactory.CreateMove("Z", "x", 5));
    }
}
