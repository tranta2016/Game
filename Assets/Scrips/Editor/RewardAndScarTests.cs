using System.Collections.Generic;
using System.IO;
using System.Linq;
using Combat;
using NUnit.Framework;
using RunMap;

/// <summary>Kho bài thưởng (lá mới, độ hiếm, tỉ lệ) và vết sẹo Sanity ngoài trận.</summary>
public class RewardAndScarTests
{
    [TearDown]
    public void TearDown() => RunState.Clear();

    static List<CardData> Rewards() => CardLibrary.HeroRewards.Select(m => m()).ToList();

    [Test]
    public void EachHeroHasNineRewardCards_FourCommonThreeUncommonTwoRare()
    {
        foreach (var hero in new[] { Hero.Kael, Hero.Brann, Hero.Lyra })
        {
            var mine = Rewards().Where(c => c.owner == hero).ToList();
            Assert.AreEqual(9, mine.Count, hero.ToString());
            Assert.AreEqual(4, mine.Count(c => c.rarity == CardRarity.Common), hero + " Common");
            Assert.AreEqual(3, mine.Count(c => c.rarity == CardRarity.Uncommon), hero + " Uncommon");
            Assert.AreEqual(2, mine.Count(c => c.rarity == CardRarity.Rare), hero + " Rare");
        }
    }

    [Test]
    public void RewardPool_HasNoStarterCards_AndUniqueTitles()
    {
        var pool = CardLibrary.RewardPool.Select(m => m()).ToList();
        var starters = new HashSet<string>(CardLibrary.TeamDeck().Select(c => c.title));
        foreach (var c in pool)
        {
            Assert.AreNotEqual(CardRarity.Starter, c.rarity, c.title);
            Assert.IsFalse(starters.Contains(c.title), c.title + " là lá khởi đầu");
            Assert.IsNotEmpty(c.Describe(0), c.title);
        }
        Assert.AreEqual(pool.Count, pool.Select(c => c.title).Distinct().Count(), "trùng tên lá thưởng");
    }

    [Test]
    public void PickRewards_FollowsRarityOdds()
    {
        GameRng.Seed(11);
        const int n = 20000;
        var count = new int[4];
        for (int i = 0; i < n; i++) count[(int)CardLibrary.PickRewards(1)[0].rarity]++;
        Assert.AreEqual(0.60, count[1] / (double)n, 0.02, "Common");
        Assert.AreEqual(0.30, count[2] / (double)n, 0.02, "Uncommon");
        Assert.AreEqual(0.10, count[3] / (double)n, 0.02, "Rare");
        var three = CardLibrary.PickRewards(3);
        Assert.AreEqual(3, three.Select(c => c.title).Distinct().Count());
    }

    [Test]
    public void NewKeywords_AreExplainedInTooltips()
    {
        bool Has(CardData c, string key) => Glossary.For(c).Any(s => s.Contains($"<b>{key}</b>"));
        CardData R(string t) => Rewards().First(c => c.title == t);
        Assert.IsTrue(Has(R("Lunge"), "Vulnerable"));
        Assert.IsTrue(Has(R("Gash"), "Bleed"));
        Assert.IsTrue(Has(R("Hemorrhage"), "Bleed"));
        Assert.IsTrue(Has(R("Spiked Guard"), "Thorns"));
        Assert.IsTrue(Has(R("Hush"), "Ward"));
        Assert.IsTrue(Has(R("Taunt"), "Taunt"));
        Assert.IsTrue(Has(CardLibrary.Brine(), "Exhaust"));
        StringAssert.Contains("per hit", R("Open Wounds").Describe(0));
    }

    [Test]
    public void NodeRecovery_StopsAtScarFloor()
    {
        RunState.NewRun(1);
        RunState.Sanity[0] = 0.5f;
        RunState.Sanity[1] = 0.5f;
        RunState.Scars[1] = 2;
        RunState.RecoverOnNode();
        Assert.AreEqual(0.45f, RunState.Sanity[0], 0.001f, "không sẹo: -5%");
        for (int i = 0; i < 20; i++) RunState.RecoverOnNode();
        Assert.AreEqual(0f, RunState.Sanity[0], 0.001f);
        Assert.AreEqual(0.2f, RunState.Sanity[1], 0.001f, "2 sẹo: không xuống dưới 20%");
    }

    [Test]
    public void Scars_AddOnInsane_CapAndHeal()
    {
        RunState.NewRun(1);
        RunState.RaiseSanity(0, 1f);
        Assert.IsTrue(RunState.Insane[0]);
        Assert.AreEqual(1, RunState.Scars[0]);
        RunState.RaiseSanity(0, 1f);
        Assert.AreEqual(1, RunState.Scars[0], "đang điên: không thêm sẹo");
        for (int i = 0; i < 5; i++) RunState.AddScar(0);
        Assert.AreEqual(RunState.MaxScars, RunState.Scars[0]);
        RunState.HealScars(1);
        Assert.AreEqual(RunState.MaxScars - 1, RunState.Scars[0]);
        RunState.HealScars(RunState.MaxScars, 0);
        Assert.AreEqual(0, RunState.Scars[0]);
    }

    [Test]
    public void Scars_SurviveSaveAndLoad()
    {
        string old = RunState.SavePath;
        RunState.SavePath = Path.Combine(Path.GetTempPath(), "cardgame_scar_test.json");
        try
        {
            RunState.NewRun(5);
            RunState.Scars[2] = 2;
            RunState.Save();
            RunState.Clear();
            Assert.IsTrue(RunState.Load());
            Assert.AreEqual(2, RunState.Scars[2]);
        }
        finally
        {
            RunState.DeleteSave();
            RunState.SavePath = old;
        }
    }
}
