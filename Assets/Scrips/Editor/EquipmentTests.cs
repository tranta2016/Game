using System;
using System.Linq;
using Combat;
using NUnit.Framework;
using RunMap;
using UnityEngine;
using UnityEngine.UI;
using GameUI;

public class EquipmentTests
{
    GameObject screen;

    [TearDown]
    public void TearDown()
    {
        RunState.Clear();
        if (screen) UnityEngine.Object.DestroyImmediate(screen);
    }

    static float Left(RectTransform r) => r.anchoredPosition.x - r.sizeDelta.x / 2;
    static float Right(RectTransform r) => r.anchoredPosition.x + r.sizeDelta.x / 2;
    // a nằm trong b (cùng cha), lùi vào padX/padY
    static bool Inside(RectTransform a, RectTransform b, float padX = 0, float padY = 0) =>
        Left(a) >= Left(b) + padX - 0.01f && Right(a) <= Right(b) - padX + 0.01f &&
        a.anchoredPosition.y - a.sizeDelta.y / 2 >= b.anchoredPosition.y - b.sizeDelta.y / 2 + padY - 0.01f &&
        a.anchoredPosition.y + a.sizeDelta.y / 2 <= b.anchoredPosition.y + b.sizeDelta.y / 2 - padY + 0.01f;

    [Test]
    public void EquipmentPrefab_RowsAlignWithHeroes_SocketLeftOfDescription()
    {
        screen = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("UI/EquipmentScreen"));
        DungeonTheme.Skin(screen.transform);
        var page = screen.transform.Find("Canvas/Page");
        string[] heroes = { "Kael", "Brann", "Lyra" };
        for (int i = 0; i < 3; i++)
        {
            var hero = (RectTransform)page.Find(heroes[i]);
            var row = (RectTransform)page.Find("Slot" + i);
            Assert.AreEqual(150 - 160 * i, row.anchoredPosition.y, 0.01f, "hàng cách nhau 160");
            Assert.AreEqual(row.anchoredPosition.y, hero.anchoredPosition.y, 0.01f, heroes[i] + " lệch hàng với ô đồ");

            var v = row.GetComponent<GearSlotView>();
            Assert.AreSame(ShapeFactory.Plate, v.border.sprite, "viền tier dùng Plate sáng như ô Shop, skin đồng tối làm màu tier gần đen");
            var socket = (RectTransform)row.Find("SocketBorder");
            var desc = (RectTransform)row.Find("Border");
            Assert.IsTrue(v.fixedLayout);
            Assert.AreSame(socket.GetComponent<Image>(), v.border, "viền màu tier là ô icon");
            Assert.AreEqual(socket.sizeDelta.x, socket.sizeDelta.y, "ô icon vuông");
            Assert.Less(Right(socket), Left(desc), "ô icon nằm trái ô mô tả");
            Assert.IsTrue(Inside(v.icon.rectTransform, socket), "icon nằm trong ô icon");
            Assert.Greater(v.icon.transform.GetSiblingIndex(), row.Find("SocketInner").GetSiblingIndex(), "icon vẽ trên khung");
            foreach (var t in new[] { v.slotText, v.nameText, v.statsText })
                Assert.IsTrue(Inside(t.rectTransform, desc, GearSlotView.PadX, GearSlotView.PadY), t.name + " tràn khung mô tả");
            Assert.GreaterOrEqual(v.statsText.rectTransform.sizeDelta.y, 140 - 2 * GearSlotView.PadY - 0.01f, "chỉ số dùng hết chiều cao ô, không bị co chữ tí hon");
            Assert.Less(Right(v.nameText.rectTransform), Left(v.statsText.rectTransform), "tên bên trái, chỉ số bên phải");

            Assert.AreEqual(-700, Left(hero), 0.01f, "cụm căn giữa: mép trái");
            Assert.AreEqual(700, row.anchoredPosition.x + Right(desc), 0.01f, "cụm căn giữa: mép phải");
        }
    }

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
