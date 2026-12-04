using System;
using System.Linq;
using Combat;
using NUnit.Framework;
using RunMap;

public class EquipmentTests
{
    [TearDown]
    public void TearDown() => RunState.Clear();

    [Test]
    public void Library_IsConsistent()
    {
        var all = EquipmentLibrary.All;
        Assert.AreEqual(all.Length, all.Select(e => e.name).Distinct().Count(), "trùng tên (save lưu theo tên)");

        foreach (var e in all.Where(e => e.tier == EquipTier.Common))
            Assert.IsTrue(e.fx == ItemFx.None && e.set == null && e.only == null, e.name + ": Common chỉ có chỉ số");

        foreach (ItemFx fx in Enum.GetValues(typeof(ItemFx)))
        {
            if (fx == ItemFx.None) continue;
            var items = all.Where(e => e.fx == fx).ToList();
            Assert.AreEqual(1, items.Count, fx + ": mỗi hiệu ứng đúng 1 món");
            Assert.IsFalse(string.IsNullOrEmpty(items[0].fxText), fx + ": thiếu mô tả");
            StringAssert.Contains(items[0].fxText, items[0].Stats());
        }

        foreach (var set in EquipmentSets.All)
        {
            var pieces = all.Where(e => e.set == set).ToList();
            Assert.AreEqual(3, pieces.Count, set);
            Assert.AreEqual(3, pieces.Select(e => e.slot).Distinct().Count(), set + ": mỗi slot 1 món");
            Assert.IsNotEmpty(EquipmentSets.Bonus(set, 2), set);
            Assert.IsNotEmpty(EquipmentSets.Bonus(set, 3), set);
        }
    }

    [Test]
    public void Pick_KeepsTierOdds_RegardlessOfItemsPerTier()
    {
        GameRng.Seed(7);
        const int n = 20000;
        var count = new int[3];
        for (int i = 0; i < n; i++) count[(int)EquipmentLibrary.Pick(1)[0].tier]++;
        Assert.AreEqual(0.45, count[0] / (double)n, 0.02, "Common");
        Assert.AreEqual(0.40, count[1] / (double)n, 0.02, "Rare");
        Assert.AreEqual(0.15, count[2] / (double)n, 0.02, "Epic");

        var three = EquipmentLibrary.Pick(3);
        Assert.AreEqual(3, three.Select(e => e.name).Distinct().Count(), "không trùng món");
        Assert.AreEqual(0, EquipmentLibrary.Pick(1, new[] { 0, 0, 0 }).Count, "tỉ trọng 0 hết: không treo");
    }

    [Test]
    public void HeroOnlyItem_CannotBeWornByOthers()
    {
        RunState.NewRun(1);
        var sabre = EquipmentLibrary.All.First(e => e.name == "Duelist's Sabre");
        StringAssert.Contains("Kael only", sabre.Stats());

        RunState.Equip(Hero.Brann, sabre);
        Assert.IsNull(RunState.GearOf(Hero.Brann)[EquipSlot.Weapon]);
        RunState.Equip(Hero.Kael, sabre);
        Assert.AreSame(sabre, RunState.GearOf(Hero.Kael)[EquipSlot.Weapon]);
        Assert.IsTrue(RunState.GearOf(Hero.Kael).Has(ItemFx.DuelistSabre));
    }

    [Test]
    public void SetCount_CountsPiecesAcrossTheParty()
    {
        RunState.NewRun(1);
        Assert.AreEqual(0, RunState.SetCount(EquipmentSets.Bladedancer));
        RunState.Equip(Hero.Kael, EquipmentLibrary.All.First(e => e.name == "Dancer's Blade"));
        RunState.Equip(Hero.Lyra, EquipmentLibrary.All.First(e => e.name == "Dancer's Vest"));
        Assert.AreEqual(2, RunState.SetCount(EquipmentSets.Bladedancer));
        Assert.AreEqual(0, RunState.SetCount(EquipmentSets.DrownedWatch));

        RunState.Equip(Hero.Lyra, EquipmentLibrary.All.First(e => e.name == "Leather Vest")); // thay áo set → còn 1
        Assert.AreEqual(1, RunState.SetCount(EquipmentSets.Bladedancer));
    }
}
