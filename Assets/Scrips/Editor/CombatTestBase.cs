using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Combat;
using NUnit.Framework;
using RunMap;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Nền chung cho test chạy trận thật (scene SampleScene): vào Play Mode, dựng trận với bộ bài / trang bị cho sẵn,
/// đánh lá, cho quái hành động. Không đụng save thật (file lưu tạm) và trả lại cờ gợi ý (Hints) như cũ.
/// </summary>
public abstract class CombatTestBase
{
    static readonly string[] HintIds = { "play", "intent", "endturn", "ultimate" };
    readonly Dictionary<string, int> savedHints = new Dictionary<string, int>();
    protected CombatManager cm;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        // sau khi vào Play Mode (domain reload xoá static) mới đặt
        foreach (var id in HintIds) savedHints[id] = PlayerPrefs.GetInt(GameUI.Hints.Key(id), 0);
        GameUI.ConceptPopup.Suppressed = true;   // bảng giải thích dừng game (timeScale = 0) sẽ treo test
        RunState.SavePath = Path.Combine(Application.temporaryCachePath, "combat_test_run.json");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        foreach (var kv in savedHints)
            if (kv.Value == 0) PlayerPrefs.DeleteKey(GameUI.Hints.Key(kv.Key));
            else PlayerPrefs.SetInt(GameUI.Hints.Key(kv.Key), kv.Value);
        if (File.Exists(RunState.SavePath)) File.Delete(RunState.SavePath);
        RunState.Clear();
        yield return new ExitPlayMode();
    }

    protected static EquipmentData Item(string name) => Array.Find(EquipmentLibrary.All, e => e.name == name)
                                                        ?? throw new ArgumentException("Không có món " + name);

    protected static Func<CardData> Variant(string baseTitle, string title) =>
        () => CardLibrary.AllVariants(baseTitle).Find(c => c.title == title);

    /// <summary>Lá thưởng của hero theo tên (CardLibrary.HeroRewards).</summary>
    protected static Func<CardData> Reward(string title) =>
        () => Array.Find(CardLibrary.HeroRewards, m => m().title == title)?.Invoke()
              ?? throw new ArgumentException("Không có lá " + title);

    /// <summary>Vào trận với bộ bài toàn 1 loại lá và trang bị cho sẵn, chờ tới lượt người chơi.</summary>
    protected IEnumerator StartFight(Func<CardData> card, params (Hero hero, string item)[] gear)
    {
        RunState.NewRun(123);
        RunState.Deck = new List<CardData>();
        for (int i = 0; i < 20; i++) RunState.Deck.Add(card());
        foreach (var (hero, item) in gear) RunState.Equip(hero, Item(item));

        Time.timeScale = 20f;
        SceneManager.LoadScene("SampleScene");
        yield return null;
        cm = UnityEngine.Object.FindFirstObjectByType<CombatManager>();
        Assert.IsNotNull(cm, "không thấy CombatManager trong SampleScene");
        yield return WaitIdle();

        foreach (var e in cm.enemies) // quái trâu, sạch trạng thái, không tự chết
        {
            e.hp = e.maxHp = 999;
            e.block = e.weak = e.strength = e.vulnerable = e.bleed = 0;
        }
        foreach (var h in cm.heroes) { h.sanity = 0; h.insane = false; }
        cm.energy = 99;
        cm.epiphanyChance = 0f; // màn chọn Epiphany chờ click chuột → test treo
        Assert.IsNotNull(Foe, "trận không có quái");
    }

    protected IEnumerator WaitIdle()
    {
        float t = 0;
        while (cm.state != CombatManager.State.PlayerTurn && cm.state != CombatManager.State.Over)
        {
            t += Time.unscaledDeltaTime;
            if (t > 30f) Assert.Fail($"Trận kẹt ở trạng thái {cm.state}");
            yield return null;
        }
    }

    /// <summary>Chạy một coroutine của game trên CombatManager và chờ nó xong.</summary>
    protected IEnumerator Run(IEnumerator routine)
    {
        bool done = false;
        cm.StartCoroutine(Wrap(routine, () => done = true));
        float t = 0;
        while (!done)
        {
            t += Time.unscaledDeltaTime;
            if (t > 30f) Assert.Fail("Coroutine chạy quá lâu");
            yield return null;
        }
    }

    static IEnumerator Wrap(IEnumerator r, Action onDone)
    {
        yield return r;
        onDone();
    }

    protected Enemy Foe => cm.enemies.Find(e => !e.IsDead);
    protected HeroUnit H(Hero h) => cm.heroes[(int)h];

    protected IEnumerator Play(string title, Enemy target = null)
    {
        var card = cm.hand.Find(c => c.Base.title == title);
        Assert.IsNotNull(card, $"Không có lá {title} trên tay");
        cm.StartCoroutine(cm.PlayCard(card, target ?? Foe));
        yield return null;
        yield return WaitIdle();
    }

    /// <summary>Quái đầu tiên đánh một đòn dmg × times nhắm hero target (Guardian's Vow được áp lại như đầu lượt).</summary>
    protected IEnumerator EnemyAttack(int dmg, int times = 1, Hero target = Hero.Kael)
    {
        var e = Foe;
        e.current = Intent.Attack(dmg, times);
        e.target = (int)target;
        cm.vowEnemy = null;
        cm.ResolveTargets();
        yield return Run(cm.EnemyAct(e));
    }

    protected IEnumerator EnemyDoes(Intent intent)
    {
        var e = Foe;
        e.current = intent;
        yield return Run(cm.EnemyAct(e));
    }

    protected float TotalSanity() { float s = 0; foreach (var h in cm.heroes) s += h.sanity; return s; }
}
