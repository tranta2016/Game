using System.Collections;
using Combat;
using NUnit.Framework;
using RunMap;
using UnityEngine.TestTools;

/// <summary>Chạy trận thật với trang bị gắn sẵn và kiểm tra từng hiệu ứng item / thưởng set (helper ở CombatTestBase).</summary>
public class ItemFxPlayTests : CombatTestBase
{
    // ───────────────────────── Set ─────────────────────────

    [UnityTest]
    public IEnumerator DrownedWatch_2Pieces_GivesBlockEachTurn()
    {
        yield return StartFight(CardLibrary.Guard, (Hero.Kael, "Watch Pike"), (Hero.Brann, "Watch Coat"));
        Assert.AreEqual(3, cm.party.block, "lượt đầu +3 Block");
        cm.party.block = 10;
        cm.StartTurnItemFx();
        Assert.AreEqual(3, cm.party.block, "2 món: Block cũ vẫn mất hết");
    }

    [UnityTest]
    public IEnumerator DrownedWatch_3Pieces_HalvesBlockInsteadOfLosingIt()
    {
        yield return StartFight(CardLibrary.Guard,
            (Hero.Kael, "Watch Pike"), (Hero.Brann, "Watch Coat"), (Hero.Lyra, "Watch Boots"));
        cm.party.block = 10;
        cm.StartTurnItemFx();
        Assert.AreEqual(5 + 3, cm.party.block);
    }

    [UnityTest]
    public IEnumerator Bladedancer_Combo3Draws_Combo5GivesEnergy()
    {
        yield return StartFight(Variant("Slash", "Quick Slash"),
            (Hero.Kael, "Dancer's Blade"), (Hero.Brann, "Dancer's Vest"), (Hero.Lyra, "Dancer's Sash"));
        int hand = cm.hand.Count;
        for (int i = 0; i < 3; i++) yield return Play("Quick Slash");
        Assert.AreEqual(hand - 3 + 1, cm.hand.Count, "Combo 3: rút thêm 1");
        int energy = cm.energy;
        yield return Play("Quick Slash");
        yield return Play("Quick Slash");
        Assert.AreEqual(energy + 1, cm.energy, "Combo 5: +1 Energy (lá 0 cost)");
        Assert.AreEqual(hand - 5 + 1, cm.hand.Count, "rút thêm chỉ 1 lần mỗi lượt");
    }

    [UnityTest]
    public IEnumerator LanternKeeper_2Pieces_CalmsMostStressedAtEndOfTurn()
    {
        yield return StartFight(CardLibrary.Guard, (Hero.Kael, "Keeper's Rod"), (Hero.Brann, "Keeper's Shawl"));
        H(Hero.Kael).sanity = 20; H(Hero.Brann).sanity = 50; H(Hero.Lyra).sanity = 10;
        cm.EndTurnItemFx();
        Assert.AreEqual(45f, H(Hero.Brann).sanity, 0.01f);
        Assert.AreEqual(20f, H(Hero.Kael).sanity, 0.01f);
    }

    [UnityTest]
    public IEnumerator LanternKeeper_3Pieces_RecoveryCalmsTeamAndGivesUlt()
    {
        yield return StartFight(CardLibrary.Guard,
            (Hero.Kael, "Keeper's Rod"), (Hero.Brann, "Keeper's Shawl"), (Hero.Lyra, "Keeper's Sandals"));
        var kael = H(Hero.Kael);
        kael.insane = true; kael.sanity = 10;
        H(Hero.Brann).sanity = 50; H(Hero.Lyra).sanity = 30;
        cm.ultPoints = 0;
        cm.ReduceSanity(kael, 10);
        Assert.IsFalse(kael.insane);
        Assert.AreEqual(30f, H(Hero.Brann).sanity, 0.01f);
        Assert.AreEqual(10f, H(Hero.Lyra).sanity, 0.01f);
        Assert.AreEqual(1f, cm.ultPoints, 0.01f);
    }

    [UnityTest]
    public IEnumerator LanternKeeper_RecoveryOnEnemyTurn_EpiphanyBeforePlayerTurn()
    {
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Keeper's Rod"), (Hero.Brann, "Keeper's Shawl"));
        CombatManager.AutoEpiphany = options => options[0]; // chọn thay chuột
        var kael = H(Hero.Kael);
        kael.insane = true; kael.sanity = 5; // cuối lượt Lantern Keeper −5 → hồi phục ngay trong lượt quái
        foreach (var e in cm.enemies) e.current = Intent.Defend(1); // quái không đánh: chỉ kiểm tra Epiphany
        cm.EndPlayerTurn();
        yield return null;
        yield return WaitIdle();
        CombatManager.AutoEpiphany = null;
        Assert.IsFalse(kael.insane);
        Assert.IsTrue(RunState.Deck.Exists(c => c.title != "Slash"), "phải chọn Epiphany trước lượt người chơi");
    }

    // ───────────────────────── Riêng từng hero ─────────────────────────

    [UnityTest]
    public IEnumerator DuelistSabre_ThirdAttackHitsTwice_OncePerTurn()
    {
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Duelist's Sabre"));
        var foe = Foe;
        int hit = 6 + 3; // Slash + vũ khí
        yield return Play("Slash", foe);
        yield return Play("Slash", foe);
        Assert.AreEqual(999 - 2 * hit, foe.hp);
        yield return Play("Slash", foe);
        Assert.AreEqual(999 - 4 * hit, foe.hp, "lá thứ 3 (Combo 2): 2 hit");
        yield return Play("Slash", foe);
        Assert.AreEqual(999 - 5 * hit, foe.hp, "chỉ 1 lần mỗi lượt");
    }

    [UnityTest]
    public IEnumerator BerserkerGreaves_KaelInsaneGivesStrengthOncePerFight()
    {
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Berserker Greaves"));
        var kael = H(Hero.Kael);
        cm.AddSanity(kael, 999);
        Assert.IsTrue(kael.insane);
        Assert.AreEqual(3, cm.party.strength);
        cm.ReduceSanity(kael, 999);
        cm.AddSanity(kael, 999);
        Assert.AreEqual(3, cm.party.strength, "chỉ 1 lần mỗi trận");
    }

    [UnityTest]
    public IEnumerator BerserkerGreaves_OtherHeroInsane_DoesNothing()
    {
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Berserker Greaves"));
        cm.AddSanity(H(Hero.Brann), 999);
        Assert.AreEqual(0, cm.party.strength);
    }

    [UnityTest]
    public IEnumerator TowerShield_ApplyingWeakGivesBlock()
    {
        yield return StartFight(Variant("Guard", "Deterrent"), (Hero.Brann, "Tower Shield"));
        yield return Play("Deterrent");
        Assert.AreEqual(4 + 3, cm.party.block);
    }

    [UnityTest]
    public IEnumerator WardenPlate_FullyBlockedHitCalmsTarget()
    {
        yield return StartFight(CardLibrary.Guard, (Hero.Brann, "Warden's Plate"));
        foreach (var h in cm.heroes) h.sanity = 20;
        cm.party.block = 50;
        yield return EnemyAttack(5);
        Assert.AreEqual(60f - 3f, TotalSanity(), 0.01f);
    }

    [UnityTest]
    public IEnumerator MoonlitStaff_ZeroCostCardCalmsEveryone()
    {
        yield return StartFight(Variant("Spark", "Quick Spark"), (Hero.Lyra, "Moonlit Staff"));
        foreach (var h in cm.heroes) h.sanity = 20;
        yield return Play("Quick Spark");
        foreach (var h in cm.heroes) Assert.AreEqual(18f, h.sanity, 0.01f, h.id.ToString());
    }

    [UnityTest]
    public IEnumerator SageRobe_FirstDrawCardDrawsOneMore_OncePerTurn()
    {
        yield return StartFight(CardLibrary.QuickStudy, (Hero.Lyra, "Sage's Robe"));
        int hand = cm.hand.Count;
        yield return Play("Quick Study");
        Assert.AreEqual(hand - 1 + 3, cm.hand.Count);
        yield return Play("Quick Study");
        Assert.AreEqual(hand - 2 + 5, cm.hand.Count, "lần 2 chỉ rút 2");
    }

    // ───────────────────────── Liên kết giữa hero ─────────────────────────

    [UnityTest]
    public IEnumerator CommanderBlade_UltimateGivesStrength()
    {
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Commander's Blade"));
        cm.ultPoints = 5;
        yield return Run(cm.UseUltimate((int)Hero.Kael));
        Assert.AreEqual(1, cm.party.strength);
    }

    [UnityTest]
    public IEnumerator GuardianVow_FirstAttackHitsTheWearer()
    {
        yield return StartFight(CardLibrary.Guard, (Hero.Brann, "Guardian's Vow"));
        cm.party.block = 0;
        yield return EnemyAttack(5, 1, Hero.Kael);
        Assert.Greater(H(Hero.Brann).sanity, 0f, "Brann nhận đòn");
        Assert.AreEqual(0f, H(Hero.Kael).sanity);
        Assert.AreEqual(0f, H(Hero.Lyra).sanity);
    }

    [UnityTest]
    public IEnumerator AvengerGreaves_AllyHurtBoostsWearerAttacksNextTurn()
    {
        // Brann kéo đòn (Guardian's Vow) để chắc chắn người bị đánh là đồng đội của Kael
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Avenger's Greaves"), (Hero.Brann, "Guardian's Vow"));
        cm.party.block = 0;
        yield return EnemyAttack(5);
        cm.StartTurnItemFx();
        cm.energy = 99;
        var foe = Foe;
        yield return Play("Slash", foe);
        Assert.AreEqual(999 - (6 + 3), foe.hp);
    }

    // ───────────────────────── Theo build lá bài ─────────────────────────

    [UnityTest]
    public IEnumerator ExecutionerAxe_KillGivesEnergy()
    {
        yield return StartFight(CardLibrary.Slash, (Hero.Kael, "Executioner's Axe"));
        var foe = Foe;
        foe.hp = 1;
        cm.energy = 3;
        yield return Play("Slash", foe);
        Assert.IsTrue(foe.IsDead);
        Assert.AreEqual(3 - 1 + 1, cm.energy);
    }

    [UnityTest]
    public IEnumerator ChampionPlate_PowerCardGivesBlock()
    {
        yield return StartFight(CardLibrary.BattleCry, (Hero.Brann, "Champion's Plate"));
        yield return Play("Battle Cry");
        Assert.AreEqual(6, cm.party.block);
    }

    [UnityTest]
    public IEnumerator HourglassGreaves_RetainedCardsGiveBlock()
    {
        yield return StartFight(Variant("Heavy Blow", "Patient Strike"), (Hero.Lyra, "Hourglass Greaves"));
        int retained = cm.hand.FindAll(c => c.Shown.retain).Count;
        Assert.Greater(retained, 0);
        cm.EndTurnItemFx();
        Assert.AreEqual(2 * retained, cm.party.block);
    }
}
