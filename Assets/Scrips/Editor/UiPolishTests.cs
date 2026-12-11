using System.IO;
using Combat;
using GameUI;
using NUnit.Framework;
using RunMap;

/// <summary>Logic sau các phần UI mới: số liệu run (lưu, tổng kết), so sánh chỉ số khi mặc đồ.</summary>
public class UiPolishTests
{
    string oldPath;

    [SetUp]
    public void Use_TempFile()
    {
        oldPath = RunState.SavePath;
        RunState.SavePath = Path.Combine(Path.GetTempPath(), "cardgame_ui_polish_test.json");
        RunState.DeleteSave();
    }

    [TearDown]
    public void Restore()
    {
        RunState.DeleteSave();
        RunState.SavePath = oldPath;
        RunState.Clear();
    }

    [Test]
    public void RunStats_CountGoldAndCards_SurviveSaveLoad_ResetOnNewRun()
    {
        RunState.NewRun(7);
        int gold = RunState.Gold, deck = RunState.Deck.Count;
        RunState.EarnGold(40);
        RunState.AddCard(CardLibrary.Slash());
        RunState.Stats.battlesWon = 3;
        RunState.Stats.seconds = 125f;
        Assert.AreEqual(gold + 40, RunState.Gold);
        Assert.AreEqual(deck + 1, RunState.Deck.Count);

        RunState.Save();
        RunState.Clear();
        Assert.AreEqual(0, RunState.Stats.goldEarned, "Clear xoá số liệu");
        Assert.IsTrue(RunState.Load());
        Assert.AreEqual(40, RunState.Stats.goldEarned);
        Assert.AreEqual(1, RunState.Stats.cardsAdded);
        Assert.AreEqual(3, RunState.Stats.battlesWon);
        Assert.AreEqual(125f, RunState.Stats.seconds, 0.01f);

        RunState.NewRun(8);
        Assert.AreEqual(0, RunState.Stats.battlesWon, "run mới bắt đầu từ 0");
    }

    [Test]
    public void RunSummary_Capture_KeepsStatsAfterClear_AndFormatsTime()
    {
        RunState.NewRun(3);
        RunState.Stats.enemiesSlain = 9;
        var r = RunSummary.Result.Capture(false);
        RunState.Clear();
        var lines = RunSummary.Lines(r);
        Assert.AreEqual("9", lines.Find(l => l.label == "Enemies slain").value);
        StringAssert.EndsWith($"/ {r.floors}", lines[0].value);
        Assert.AreEqual("2:05", RunSummary.Clock(125f));
        Assert.AreEqual("1:01:01", RunSummary.Clock(3661f));
    }

    /// <summary>Ảnh thả vào Resources/UI (icon, nền, băng rôn...) phải nhập thành Sprite, không thì UiArt trả null và UI im lặng dùng bản cũ.</summary>
    [Test]
    public void UiArtFiles_AllLoadAsSprites()
    {
        int n = 0;
        foreach (var folder in new[] { "Icons", "Rooms", "Banners", "Tutorial" })
        {
            string dir = Path.Combine(UnityEngine.Application.dataPath, "Resources/UI", folder);
            if (!Directory.Exists(dir)) continue;
            foreach (var f in Directory.GetFiles(dir, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                Assert.IsNotNull(UiArt.Get(folder + "/" + name), $"{folder}/{name}.png chưa nhập thành Sprite (thiếu .meta?)");
                n++;
            }
        }
        Assert.Greater(n, 0);
    }

    [Test]
    public void StatDelta_ShowsGainsGreen_LossesRed_SkipsEqual()
    {
        var next = new EquipmentData { name = "A", damage = 3, block = 0, hp = 5, sanityResist = 0.1f };
        var cur = new EquipmentData { name = "B", damage = 2, block = 2, hp = 5 };
        string d = MapPanel.StatDelta(next, cur);
        StringAssert.Contains("<color=#7CFC7C>+1 Damage</color>", d);
        StringAssert.Contains("<color=#FF7070>-2 Block</color>", d);
        StringAssert.Contains("+10% Sanity Resist", d);
        StringAssert.DoesNotContain("Max HP", d);
        StringAssert.Contains("+3 Damage", MapPanel.StatDelta(next, null), "ô trống: so với 0");
    }
}
