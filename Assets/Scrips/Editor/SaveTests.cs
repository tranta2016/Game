using System.Collections.Generic;
using System.IO;
using Combat;
using NUnit.Framework;
using RunMap;

public class SaveTests
{
    string oldPath;

    [SetUp]
    public void Use_TempFile()
    {
        oldPath = RunState.SavePath;
        RunState.SavePath = Path.Combine(Path.GetTempPath(), "cardgame_save_test.json");
        RunState.DeleteSave();
    }

    [TearDown]
    public void Restore()
    {
        RunState.DeleteSave();
        RunState.SavePath = oldPath;
        RunState.Clear();
    }

    static List<NodeType> Rolls()
    {
        GameRng.Seed(5);
        var r = new List<NodeType>();
        for (int i = 0; i < 6; i++) r.Add(RunState.RollUnknown());
        return r;
    }

    [Test]
    public void SaveThenLoad_RestoresWholeRun()
    {
        RunState.NewRun(42);
        RunState.Gold = 123;
        RunState.Deck[0] = CardLibrary.AllVariants("Slash")[0];   // Slash → Quick Slash
        RunState.Deck.Add(CardLibrary.Mend());
        RunState.Equip(Hero.Kael, EquipmentLibrary.All[0]);               // Iron Blade
        RunState.Equip(Hero.Brann, EquipmentLibrary.All[8]);              // Warded Legs (+15 HP)
        RunState.PartyHp = 50; RunState.PartyMaxHp = 95;
        RunState.Sanity[1] = 0.4f; RunState.Insane[2] = true; RunState.Sanity[2] = 1f;
        RunState.PendingChest = true;
        var node = RunState.Map.floors[1][0];
        node.visited = true; RunState.Current = node;
        GameRng.Seed(1); RunState.RollUnknown(); RunState.RollUnknown();   // đổi tỉ lệ phòng "?"
        RunState.Save();
        var rolls = Rolls();

        RunState.Clear();
        Assert.IsTrue(RunState.Load());

        Assert.AreEqual(42, RunState.Map.seed);
        Assert.AreEqual(50, RunState.PartyHp);
        Assert.AreEqual(95, RunState.PartyMaxHp);
        Assert.AreEqual(123, RunState.Gold);
        Assert.AreEqual(19, RunState.Deck.Count);
        Assert.AreEqual("Quick Slash", RunState.Deck[0].title);
        Assert.IsTrue(RunState.Deck[0].upgraded);
        Assert.AreEqual("Slash", RunState.Deck[0].baseTitle);
        Assert.AreEqual("Iron Blade", RunState.GearOf(Hero.Kael)[EquipSlot.Weapon].name);
        Assert.AreEqual("Warded Legs", RunState.GearOf(Hero.Brann)[EquipSlot.Legs].name);
        Assert.IsNull(RunState.GearOf(Hero.Lyra)[EquipSlot.Chest]);
        Assert.AreEqual(0.4f, RunState.Sanity[1], 1e-4);
        Assert.IsTrue(RunState.Insane[2]);
        Assert.IsTrue(RunState.PendingChest);
        Assert.AreEqual(node.floor, RunState.Current.floor);
        Assert.AreEqual(node.col, RunState.Current.col);
        Assert.IsTrue(RunState.Current.visited);
        Assert.AreSame(RunState.Map.floors[node.floor].Find(n => n.col == node.col), RunState.Current);
        Assert.AreEqual(rolls, Rolls());
        Assert.IsNull(RunState.TakeEntering());
    }

    [Test]
    public void SaveWhileEntering_ResumesSameRoom()
    {
        RunState.NewRun(7);
        var node = RunState.Map.floors[2][0];
        RunState.Save(node);

        RunState.Clear();
        Assert.IsTrue(RunState.Load());
        var back = RunState.TakeEntering();
        Assert.AreSame(RunState.Map.floors[node.floor].Find(n => n.col == node.col), back);
        Assert.IsFalse(back.visited);
        Assert.IsNull(RunState.TakeEntering(), "chỉ lấy được một lần");
    }

    [Test]
    public void RoomSeed_IsStablePerRoomAndDiffersBetweenRooms()
    {
        RunState.NewRun(7);
        var a = RunState.Map.floors[1][0];
        var b = RunState.Map.floors[3][0];
        Assert.AreEqual(RunState.RoomSeed(a), RunState.RoomSeed(a));
        Assert.AreNotEqual(RunState.RoomSeed(a), RunState.RoomSeed(b));
        Assert.AreNotEqual(RunState.RoomSeed(a), RunState.RoomSeed(a, 1));
    }

    [Test]
    public void CorruptOrMissingSave_IsIgnored()
    {
        Assert.IsFalse(RunState.HasSave);
        Assert.IsFalse(RunState.Load());

        File.WriteAllText(RunState.SavePath, "{ not json");
        Assert.IsFalse(RunState.HasSave);
        Assert.IsFalse(RunState.Load());
        Assert.IsFalse(RunState.Active);

        File.WriteAllText(RunState.SavePath, "{\"version\":999}");
        Assert.IsFalse(RunState.Load());
    }

    [Test]
    public void DeleteSave_RemovesFile()
    {
        RunState.NewRun(3);
        RunState.Save();
        Assert.IsTrue(RunState.HasSave);
        RunState.DeleteSave();
        Assert.IsFalse(RunState.HasSave);
    }
}
