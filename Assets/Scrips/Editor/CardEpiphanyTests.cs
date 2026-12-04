using System.Linq;
using Combat;
using NUnit.Framework;

public class CardEpiphanyTests
{
    [Test]
    public void EveryStarterCardHasVariants_AndVariantsCannotAwakenAgain()
    {
        foreach (var hero in new[] { Hero.Kael, Hero.Brann, Hero.Lyra })
        foreach (var c in CardLibrary.HeroDeck(hero))
        {
            var all = CardLibrary.AllVariants(c.title);
            Assert.IsNotNull(all, c.title);
            Assert.AreEqual(5, all.Count, c.title);
            Assert.AreEqual(all.Count, new System.Collections.Generic.HashSet<string>(all.ConvertAll(x => x.title)).Count,
                c.title + ": trùng tên biến thể (Meditation loại theo tên)");

            var v = CardLibrary.Epiphanies(c, 1f);   // 1f: có bản Divine thì chắc chắn hiện
            Assert.AreEqual(3, v.Count, c.title);
            var divine = v.FindAll(x => x.divine);
            Assert.AreEqual(1, divine.Count, c.title + ": mỗi lá gốc có đúng 1 bản Divine");
            Assert.IsFalse(all.Exists(x => x.title == divine[0].title), c.title + ": Divine trùng tên biến thể thường");
            foreach (var x in v)
            {
                Assert.IsTrue(x.upgraded, x.title);
                Assert.AreEqual(c.title, x.baseTitle, x.title);
                Assert.AreEqual(c.owner, x.owner, x.title);
                Assert.IsFalse(CardLibrary.CanAwaken(x), x.title);
                Assert.IsNull(CardLibrary.Epiphanies(x), x.title);
            }
        }
        Assert.IsNull(CardLibrary.Epiphanies(CardLibrary.Dread(Hero.Brann, 30, 2)));
    }

    [Test]
    public void Meditation_OffersOtherForms_OfTheSameCard()
    {
        Assert.IsFalse(CardLibrary.CanMeditate(CardLibrary.Slash()));       // chưa bừng tỉnh → dùng Epiphany
        Assert.IsNull(CardLibrary.Meditations(CardLibrary.Dread(Hero.Kael, 30, 2)));
        foreach (var hero in new[] { Hero.Kael, Hero.Brann, Hero.Lyra })
        foreach (var c in CardLibrary.HeroDeck(hero))
        foreach (var current in CardLibrary.AllVariants(c.title))
        {
            Assert.IsTrue(CardLibrary.CanMeditate(current), current.title);
            var m = CardLibrary.Meditations(current, 1f);
            Assert.AreEqual(System.Math.Min(3, CardLibrary.AllVariants(c.title).Count - 1), m.Count, current.title);
            foreach (var x in m)
            {
                Assert.AreNotEqual(current.title, x.title);
                Assert.AreEqual(c.title, x.baseTitle, x.title);
            }
        }
    }

    [Test]
    public void NeutralCards_AreInRewardPool_AndBelongToNoHero()
    {
        var neutral = System.Array.ConvertAll(CardLibrary.RewardPool, m => m()).Where(c => c.neutral).ToList();
        Assert.AreEqual(6, neutral.Count);
        foreach (var c in neutral)
        {
            Assert.IsFalse(CardLibrary.CanAwaken(c), c.title);
            Assert.AreEqual("Neutral", c.OwnerName);
            Assert.IsTrue(Combat.Glossary.For(c).Exists(s => s.Contains("Neutral")), c.title);
        }
        foreach (var hero in new[] { Hero.Kael, Hero.Brann, Hero.Lyra })
            Assert.IsFalse(CardLibrary.HeroDeck(hero).Exists(c => c.neutral));   // không có trong bộ bài khởi đầu
    }

    [Test]
    public void NoDivine_WhenChanceIsZero()
    {
        foreach (var hero in new[] { Hero.Kael, Hero.Brann, Hero.Lyra })
        foreach (var c in CardLibrary.HeroDeck(hero))
            Assert.IsFalse(CardLibrary.Epiphanies(c).Exists(x => x.divine), c.title);
        StringAssert.Contains("Divine", new CardData { divine = true }.Describe(0));
    }

    [Test]
    public void SpecVariants_HaveNewEffects()
    {
        var bash = CardLibrary.AllVariants("Shield Bash");
        Assert.IsTrue(bash.Exists(v => v.title == "Body Slam" && v.blockDamage));
        var deterrent = CardLibrary.AllVariants("Guard").Find(v => v.title == "Deterrent");
        Assert.AreEqual(TargetMode.SingleEnemy, deterrent.target);
        Assert.AreEqual(1, deterrent.weak);
        var soothe = CardLibrary.AllVariants("Focus Mind").Find(v => v.title == "Soothe");
        Assert.AreEqual(30, soothe.sanityTop);
        var burst = CardLibrary.AllVariants("Mana Surge").Find(v => v.title == "Mana Burst");
        Assert.AreEqual(CardType.Power, burst.type);
        Assert.AreEqual(2, burst.energy);
    }

    [Test]
    public void ComboScaling()
    {
        var rising = CardLibrary.AllVariants("Double Cut").Find(v => v.title == "Rising Cut");  // 3×2, +1 hit/Combo, max 5
        Assert.AreEqual(2, rising.Hits(0));
        Assert.AreEqual(4, rising.Hits(2));
        Assert.AreEqual(5, rising.Hits(9));

        var followUp = CardLibrary.AllVariants("Slash").Find(v => v.title == "Follow-up");     // Combo 1+: +1 hit
        Assert.AreEqual(1, followUp.Hits(0));
        Assert.AreEqual(2, followUp.Hits(1));

        var finisher = CardLibrary.AllVariants("Heavy Blow").Find(v => v.title == "Finisher"); // 8 + 4/Combo
        Assert.AreEqual(8, finisher.DamageAt(0));
        Assert.AreEqual(20, finisher.DamageAt(3));
    }

    [Test]
    public void BlockDamage_UsesPartyBlock_AndDescribesRuleOutsideCombat()
    {
        var slam = new CardData { title = "Body Slam", type = CardType.Attack, blockDamage = true };
        Assert.AreEqual(0, slam.DamageAt(0, 0));
        Assert.AreEqual(17, slam.DamageAt(3, 17));        // Combo không ảnh hưởng
        StringAssert.Contains("equal to your Block", slam.Describe(0, 0));
        StringAssert.Contains("19", slam.Describe(2, 0, 0, 17)); // 17 Block + 2 Strength (số có thẻ <color>)
    }

    [Test]
    public void WeakAndSanityTop_AreDescribed()
    {
        StringAssert.Contains("Apply 1 Weak to ALL enemies", new CardData { weak = 1, hitAll = true }.Describe(0));
        StringAssert.Contains("Apply 2 Weak.", new CardData { weak = 2 }.Describe(0));
        StringAssert.Contains("most stressed hero's Sanity by 30", new CardData { sanityTop = 30 }.Describe(0));
    }
}
