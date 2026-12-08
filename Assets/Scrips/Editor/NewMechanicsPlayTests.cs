using System.Collections;
using System.Linq;
using Combat;
using NUnit.Framework;
using UnityEngine.TestTools;

/// <summary>Trạng thái mới (Vulnerable, Bleed, Thorns, Ward, Taunt, Weak của đội), mục tiêu báo trước và intent mới của quái.</summary>
public class NewMechanicsPlayTests : CombatTestBase
{
    [UnityTest]
    public IEnumerator Vulnerable_TakesHalfMoreDamage()
    {
        yield return StartFight(Reward("Lunge"));   // 7 dmg + 1 Vulnerable (gây sau sát thương)
        var foe = Foe;
        yield return Play("Lunge", foe);
        Assert.AreEqual(999 - 7, foe.hp);
        Assert.AreEqual(1, foe.vulnerable);
        yield return Play("Lunge", foe);
        Assert.AreEqual(999 - 7 - 10, foe.hp, "7 × 1.5 = 10");
    }

    [UnityTest]
    public IEnumerator Bleed_TicksWhenEnemyActs_ThenDrops()
    {
        yield return StartFight(Reward("Gash"));    // 5 dmg + 4 Bleed
        var foe = Foe;
        yield return Play("Gash", foe);
        Assert.AreEqual(4, foe.bleed);
        Assert.AreEqual(999 - 5, foe.hp);
        cm.EndPlayerTurn();
        yield return null;
        yield return WaitIdle();
        Assert.AreEqual(999 - 5 - 4, foe.hp);
        Assert.AreEqual(3, foe.bleed);
    }

    [UnityTest]
    public IEnumerator Hemorrhage_DoublesBleed()
    {
        yield return StartFight(Reward("Hemorrhage"));
        var foe = Foe;
        foe.bleed = 4;
        yield return Play("Hemorrhage", foe);
        Assert.AreEqual(8, foe.bleed);
    }

    [UnityTest]
    public IEnumerator Thorns_ReflectEveryHit()
    {
        yield return StartFight(Reward("Spiked Guard"));   // 5 Block, 2 Thorns
        yield return Play("Spiked Guard");
        Assert.AreEqual(2, cm.party.thorns);
        var foe = Foe;
        yield return EnemyAttack(1, 3);
        Assert.AreEqual(999 - 3 * 2, foe.hp);
    }

    [UnityTest]
    public IEnumerator Ward_AbsorbsSanity()
    {
        yield return StartFight(Reward("Hush"));   // 6 Ward
        yield return Play("Hush");
        cm.AddSanity(H(Hero.Kael), 10f);
        Assert.AreEqual(4f, H(Hero.Kael).sanity, 0.01f);
        Assert.AreEqual(0, cm.party.ward);
    }

    [UnityTest]
    public IEnumerator AttackHitsTheHeroShownOnTheIntent()
    {
        yield return StartFight(CardLibrary.Guard);
        cm.party.block = 0;
        yield return EnemyAttack(5, 1, Hero.Lyra);
        Assert.Greater(H(Hero.Lyra).sanity, 0f);
        Assert.AreEqual(0f, H(Hero.Kael).sanity);
        Assert.AreEqual(0f, H(Hero.Brann).sanity);
    }

    [UnityTest]
    public IEnumerator Taunt_PullsEveryAttackToBrann()
    {
        yield return StartFight(Reward("Taunt"));
        foreach (var e in cm.enemies) { e.current = Intent.Attack(5); e.target = (int)Hero.Lyra; }
        yield return Play("Taunt");
        Assert.IsTrue(cm.enemies.All(e => cm.TargetOf(e).id == Hero.Brann));
        cm.party.block = 0;
        yield return Run(cm.EnemyAct(Foe));
        Assert.Greater(H(Hero.Brann).sanity, 0f);
        Assert.AreEqual(0f, H(Hero.Lyra).sanity);
        cm.StartTurnStatuses();
        Assert.IsFalse(cm.tauntActive, "Taunt hết khi sang lượt mới");
    }

    [UnityTest]
    public IEnumerator SirensLure_TargetsTheMostStressedHero()
    {
        yield return StartFight(CardLibrary.Guard);
        var foe = Foe;
        foe.lure = true;
        foe.current = Intent.Attack(5);
        foe.target = (int)Hero.Kael;
        H(Hero.Lyra).sanity = 70f;
        H(Hero.Brann).sanity = 30f;
        cm.vowEnemy = null;
        cm.ResolveTargets();
        Assert.AreEqual(Hero.Lyra, cm.TargetOf(foe).id);
    }

    [UnityTest]
    public IEnumerator Scream_RaisesEveryonesSanity()
    {
        yield return StartFight(CardLibrary.Guard);
        yield return EnemyDoes(Intent.Scream(10));
        foreach (var h in cm.heroes) Assert.AreEqual(10f, h.sanity, 0.01f, h.id.ToString());
    }

    [UnityTest]
    public IEnumerator Curse_ShufflesBrineIntoDiscard_AndBrineExhausts()
    {
        yield return StartFight(CardLibrary.Brine);
        int before = cm.discardPile.Count(c => c.title == "Brine");
        yield return EnemyDoes(Intent.Curse(2));
        Assert.AreEqual(before + 2, cm.discardPile.Count(c => c.title == "Brine"));

        int discard = cm.discardPile.Count, hand = cm.hand.Count;
        yield return Play("Brine");
        Assert.AreEqual(hand - 1, cm.hand.Count);
        Assert.AreEqual(discard, cm.discardPile.Count, "Exhaust: không vào chồng bỏ bài");
    }

    [UnityTest]
    public IEnumerator Weaken_PartyDealsLessDamage()
    {
        yield return StartFight(CardLibrary.Slash);   // 6 dmg
        yield return EnemyDoes(Intent.Weaken(1));
        Assert.AreEqual(1, cm.party.weak);
        var foe = Foe;
        yield return Play("Slash", foe);
        Assert.AreEqual(999 - 4, foe.hp, "6 × 0.75 = 4");
    }

    [UnityTest]
    public IEnumerator IronSkin_GivesBlockEveryTurn()
    {
        yield return StartFight(Reward("Iron Skin"));
        yield return Play("Iron Skin");
        cm.StartTurnItemFx();      // xoá Block như đầu lượt
        cm.StartTurnStatuses();
        Assert.AreEqual(3, cm.party.block);
    }

    [UnityTest]
    public IEnumerator Overcharge_TradesSanityForEnergy()
    {
        yield return StartFight(Reward("Overcharge"));
        cm.energy = 3;
        yield return Play("Overcharge");
        Assert.AreEqual(5, cm.energy);
        Assert.AreEqual(8f, H(Hero.Lyra).sanity, 0.01f);
    }
}
