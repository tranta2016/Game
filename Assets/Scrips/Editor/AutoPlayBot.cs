using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Combat;
using GameBot;
using NUnit.Framework;
using RunMap;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Bot tự chơi trọn run (map → phòng → trận → boss) bằng code game thật, ghi số liệu cân bằng.
/// Trận: CombatManager thật. Shop/Rương/Rest/Event: MapPanel thật, bot "bấm nút" thay người.
/// Chạy riêng (lâu): unity test "D:/Unity/Game" --mode EditMode --filter AutoPlayBot --timeout 7200
/// Báo cáo: Logs/bot_report.md (+ Logs/bot_runs.json). Không đụng save thật, trả lại cờ gợi ý (Hints).
/// </summary>
public class AutoPlayBot
{
    const int FirstSeed = 1000, StartGold = 100;
    static readonly int Runs = int.TryParse(Environment.GetEnvironmentVariable("BOT_RUNS"), out var r) && r > 0 ? r : 30;
    const float Speed = 100f;            // Time.timeScale tối đa Unity cho phép
    const float StuckSeconds = 120f;     // thời gian thật tối đa chờ một bước trước khi coi là kẹt
    const int MaxTurns = 60;

    static readonly string[] HintIds = { "play", "intent", "endturn", "ultimate" };
    readonly Dictionary<string, int> savedHints = new Dictionary<string, int>();

    // ───────────────────────── Số liệu ─────────────────────────

    [Serializable]
    class FightLog
    {
        public string group, type;
        public int floor, hpBefore, hpAfter, maxHp, turns, insane, ults;
        public bool won;
    }

    [Serializable]
    class RunLog
    {
        public int seed, floor, insane, ults, epiphanies, divines, goldEnd, deckEnd, scarsEnd;
        public bool won;
        public string endedBy = "", aborted = "";
        public float seconds;
        public List<FightLog> fights = new List<FightLog>();
        public List<string> rooms = new List<string>(), restChoices = new List<string>(), events = new List<string>();
        public List<string> cardsAdded = new List<string>(), gear = new List<string>(), removed = new List<string>();
    }

    [Serializable] class RunList { public List<RunLog> runs = new List<RunLog>(); }

    RunLog log;
    FightLog fight;
    CombatManager cm;
    bool aborted;
    readonly List<string> gameErrors = new List<string>();

    // ───────────────────────── Setup ─────────────────────────

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        foreach (var id in HintIds) savedHints[id] = PlayerPrefs.GetInt(GameUI.Hints.Key(id), 0);
        GameUI.ConceptPopup.Suppressed = true;   // bảng giải thích dừng game (timeScale = 0) sẽ treo bot
        RunState.SavePath = Path.Combine(Application.temporaryCachePath, "bot_run.json");
        CombatManager.AutoEpiphany = PickEpiphany;
        LogAssert.ignoreFailingMessages = true;   // lỗi game được ghi vào báo cáo, không làm dừng cả 30 run
        Application.logMessageReceived += OnLog;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Application.logMessageReceived -= OnLog;
        CombatManager.AutoEpiphany = null;
        Time.timeScale = 1f;
        foreach (var kv in savedHints)
            if (kv.Value == 0) PlayerPrefs.DeleteKey(GameUI.Hints.Key(kv.Key));
            else PlayerPrefs.SetInt(GameUI.Hints.Key(kv.Key), kv.Value);
        if (File.Exists(RunState.SavePath)) File.Delete(RunState.SavePath);
        RunState.Clear();
        yield return new ExitPlayMode();
    }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        string first = (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Assets/")) ?? "";
        gameErrors.Add($"seed {log?.seed}: {msg.Split('\n')[0]} @ {first.Trim()}");
    }

    [UnityTest, Explicit("Chạy lâu: --filter AutoPlayBot"), Timeout(int.MaxValue)]
    public IEnumerator PlayRuns()
    {
        var all = new RunList();
        Time.timeScale = Speed;   // cả hoạt cảnh rương / panel trước trận đầu
        for (int i = 0; i < Runs; i++)
        {
            log = new RunLog { seed = FirstSeed + i };
            aborted = false;
            float t0 = Time.realtimeSinceStartup;
            yield return PlayRun(log.seed);
            log.seconds = Time.realtimeSinceStartup - t0;
            all.runs.Add(log);
            Debug.Log($"[Bot] run {i + 1}/{Runs} seed {log.seed}: {(log.won ? "WIN" : "LOSS")} floor {log.floor} " +
                      $"{log.endedBy} {log.aborted} ({log.seconds:0}s)");
            RunState.Clear();
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/bot_runs.json", JsonUtility.ToJson(all, true));
        File.WriteAllText("Logs/bot_report.md", Report(all.runs));
    }

    // ───────────────────────── Một run ─────────────────────────

    IEnumerator PlayRun(int seed)
    {
        RunState.NewRun(seed);
        RunState.Gold = StartGold;
        while (RunState.Active && !aborted)
        {
            var options = RunState.Current == null ? RunState.Map.floors[0] : RunState.Current.next;
            if (options.Count == 0) { log.aborted = "hết đường đi"; break; }
            var node = BotBrain.ChooseNode(options);

            // như MapManager.Choose
            GameRng.Seed(RunState.RoomSeed(node));
            node.visited = true;
            RunState.Current = node;
            RunState.RecoverOnNode();
            log.floor = node.floor;

            var room = node.type == NodeType.Event ? RunState.RollUnknown() : node.type;
            log.rooms.Add(node.type == NodeType.Event ? $"?{room}" : room.ToString());
            switch (room)
            {
                case NodeType.Combat:
                case NodeType.Elite:
                case NodeType.Boss:
                    yield return Fight(node, room);
                    if (!RunState.Active) yield break;     // thua hoặc hạ Boss: GameOver đã xoá run
                    if (RunState.PendingChest)
                    {
                        RunState.PendingChest = false;
                        GameRng.Seed(RunState.RoomSeed(node, 1));
                        yield return Chest("Elite Reward");
                    }
                    break;
                case NodeType.Shop: yield return Shop(); break;
                case NodeType.Treasure: yield return Chest("Treasure"); break;
                case NodeType.Ancient: yield return Chest("Ancient's Blessing"); break;
                case NodeType.Rest: yield return Rest(); break;
                case NodeType.Event: yield return Event(); break;
            }
        }
    }

    // ───────────────────────── Trận ─────────────────────────

    IEnumerator Fight(MapNode node, NodeType type)
    {
        bool boss = node.type == NodeType.Boss;
        Snapshot();   // GameOver xoá run khi thua / hạ Boss: giữ số liệu trước trận
        SceneManager.LoadScene("SampleScene");
        yield return null;
        yield return null;
        cm = UnityEngine.Object.FindFirstObjectByType<CombatManager>();
        if (cm == null) { Abort("không thấy CombatManager"); yield break; }
        Time.timeScale = Speed;
        yield return WaitIdle();
        if (aborted) yield break;

        fight = new FightLog
        {
            group = string.Join(" + ", cm.enemies.Select(e => e.displayName)),
            type = type.ToString(), floor = node.floor, hpBefore = cm.party.hp, maxHp = cm.party.maxHp,
        };
        log.fights.Add(fight);
        var wasInsane = cm.heroes.Select(h => h.insane).ToArray();

        while (cm.state != CombatManager.State.Over && !aborted)
        {
            if (++fight.turns > MaxTurns) { Abort($"trận quá {MaxTurns} lượt: {fight.group}"); yield break; }
            yield return PlayTurn();
            if (aborted || cm.state == CombatManager.State.Over) break;
            cm.EndPlayerTurn();
            yield return null;
            yield return WaitIdle(wasInsane);
        }
        if (aborted) yield break;

        fight.hpAfter = cm.party.hp;
        fight.won = cm.party.hp > 0 && cm.enemies.TrueForAll(e => e.IsDead);
        if (!fight.won) { log.endedBy = $"{type}: {fight.group}"; yield break; }
        if (boss) { log.won = true; log.endedBy = "Boss"; yield break; }

        // Thưởng sau trận: chọn lá (Card Reward), rồi đồ rơi nếu có
        for (int step = 0; cm.lootOpen && !aborted; step++)
        {
            if (step > 10) { Abort("kẹt ở thưởng sau trận"); yield break; }
            var p = UnityEngine.Object.FindFirstObjectByType<MapPanel>();
            if (p == null) { yield return null; continue; }
            var gear = p.items.Find(x => x.gear != null && !x.sold);
            if (gear != null) yield return BotBrain.OfferGear(p, gear, 0f, Note);
            else yield return BotBrain.PickCard(p, 0f, Note);
            yield return null;
        }
        Snapshot();
    }

    void Snapshot()
    {
        log.goldEnd = RunState.Gold;
        log.deckEnd = RunState.Deck?.Count ?? 0;
        log.scarsEnd = BotBrain.TotalScars();
    }

    IEnumerator PlayTurn()
    {
        for (int guard = 0; guard < 40 && cm.state == CombatManager.State.PlayerTurn; guard++)
        {
            BotBrain.NextMove(cm, out int ult, out var card, out var target);
            if (ult >= 0)
            {
                fight.ults++; log.ults++;
                cm.StartCoroutine(cm.UseUltimate(ult));
                yield return null;
                yield return WaitIdle();
                continue;
            }
            if (card == null) yield break;
            cm.StartCoroutine(cm.PlayCard(card, target));
            yield return null;
            yield return WaitIdle();
        }
    }

    CardData PickEpiphany(List<CardData> options)
    {
        var pick = BotBrain.PickEpiphany(options);
        if (log != null) { log.epiphanies++; if (pick.divine) log.divines++; }
        return pick;
    }

    /// <summary>Ghi lựa chọn BotBrain vừa làm vào số liệu run.</summary>
    void Note(string kind, string text)
    {
        switch (kind)
        {
            case "card": log.cardsAdded.Add(text); break;
            case "gear": log.gear.Add(text); break;
            case "removed": log.removed.Add(text); break;
            case "rest": log.restChoices.Add(text); break;
            case "event": log.events.Add(text); break;
            case "epiphany": log.epiphanies++; if (text == "divine") log.divines++; break;
        }
    }

    // ───────────────────────── Phòng (MapPanel thật, BotBrain bấm) ─────────────────────────

    bool panelClosed;

    MapPanel OpenPanel()
    {
        panelClosed = false;
        return MapPanel.Spawn();
    }

    void Done() => panelClosed = true;

    IEnumerator Finish(MapPanel p)
    {
        if (!panelClosed) BotBrain.Leave(p);
        yield return WaitUntil(() => panelClosed, "đóng panel");
        if (p != null) UnityEngine.Object.Destroy(p.gameObject);
        yield return null;
    }

    IEnumerator Chest(string title)
    {
        var p = OpenPanel();
        yield return null;
        p.OpenChest(title, Done);
        yield return BotBrain.Chest(p, 0f, Note);
        yield return Finish(p);
    }

    IEnumerator Shop()
    {
        var p = OpenPanel();
        yield return null;
        p.OpenShop(Done);
        yield return BotBrain.Shop(p, 0f, Note);
        yield return Finish(p);
    }

    IEnumerator Rest()
    {
        var p = OpenPanel();
        yield return null;
        p.OpenRest(Done);
        yield return BotBrain.Rest(p, 0f, Note);
        yield return Finish(p);
    }

    IEnumerator Event()
    {
        var p = OpenPanel();
        yield return null;
        p.OpenEvent(Done);
        yield return BotBrain.Event(p, 0f, Note);
        yield return Finish(p);
    }

    // ───────────────────────── Chờ ─────────────────────────

    void Abort(string why)
    {
        aborted = true;
        log.aborted = why;
        Debug.LogWarning($"[Bot] seed {log.seed} dừng: {why}");
    }

    IEnumerator WaitIdle(bool[] wasInsane = null)
    {
        float t = 0f;
        while (cm != null && cm.state != CombatManager.State.PlayerTurn && cm.state != CombatManager.State.Over)
        {
            if (wasInsane != null) TrackInsane(wasInsane);
            t += Time.unscaledDeltaTime;
            if (t > StuckSeconds) { Abort($"kẹt ở {cm.state} (tầng {log.floor})"); yield break; }
            yield return null;
        }
        if (wasInsane != null) TrackInsane(wasInsane);
    }

    void TrackInsane(bool[] was)
    {
        for (int i = 0; i < was.Length; i++)
        {
            bool now = cm.heroes[i].insane;
            if (now && !was[i]) { log.insane++; fight.insane++; }
            was[i] = now;
        }
    }

    IEnumerator WaitUntil(Func<bool> done, string what)
    {
        float t = 0f;
        while (!done())
        {
            t += Time.unscaledDeltaTime;
            if (t > StuckSeconds) { Abort($"kẹt: {what}"); yield break; }
            yield return null;
        }
    }

    // ───────────────────────── Báo cáo ─────────────────────────

    string Report(List<RunLog> runs)
    {
        var sb = new StringBuilder();
        int n = runs.Count, wins = runs.Count(r => r.won);
        var done = runs.Where(r => string.IsNullOrEmpty(r.aborted)).ToList();
        sb.AppendLine($"# Bot report: {n} runs (seed {FirstSeed}..{FirstSeed + n - 1}), Gold đầu {StartGold}");
        sb.AppendLine($"Thắng {wins}/{n} ({100f * wins / Mathf.Max(1, n):0}%) · dừng giữa chừng {n - done.Count} · " +
                      $"thời gian TB {runs.Average(r => r.seconds):0}s/run");
        sb.AppendLine($"Tầng đạt được TB {runs.Average(r => r.floor):0.0} / {RunMap.MapGenerator.Generate(FirstSeed).floors.Count - 1}");

        sb.AppendLine("\n## Chết ở đâu");
        foreach (var g in runs.Where(r => !r.won && string.IsNullOrEmpty(r.aborted)).GroupBy(r => r.endedBy).OrderByDescending(g => g.Count()))
            sb.AppendLine($"- {g.Key}: {g.Count()} (tầng {string.Join(",", g.Select(r => r.floor))})");
        sb.AppendLine("Phân bố tầng chết: " + string.Join(" ", runs.Where(r => !r.won).GroupBy(r => r.floor / 3 * 3)
            .OrderBy(g => g.Key).Select(g => $"[{g.Key}-{g.Key + 2}]={g.Count()}")));

        var fights = runs.SelectMany(r => r.fights).Where(f => f.won || f.hpAfter <= 0).ToList();
        sb.AppendLine("\n## Trận theo loại");
        foreach (var g in fights.GroupBy(f => f.type))
            sb.AppendLine($"- {g.Key}: {g.Count()} trận, mất TB {g.Average(f => f.hpBefore - f.hpAfter):0.0} HP " +
                          $"({g.Average(f => 100f * (f.hpBefore - f.hpAfter) / Mathf.Max(1, f.maxHp)):0}% máu tối đa), " +
                          $"{g.Average(f => f.turns):0.0} lượt, INSANE {g.Sum(f => f.insane)}, thua {g.Count(f => !f.won)}");

        sb.AppendLine("\n## Nhóm quái gây mất máu nhiều nhất (TB HP mất / trận)");
        foreach (var g in fights.GroupBy(f => $"{f.type}: {f.group}").OrderByDescending(g => g.Average(f => f.hpBefore - f.hpAfter)).Take(10))
            sb.AppendLine($"- {g.Key}: {g.Average(f => f.hpBefore - f.hpAfter):0.0} HP, {g.Average(f => f.turns):0.0} lượt, " +
                          $"{g.Count()} trận, thua {g.Count(f => !f.won)}");

        sb.AppendLine("\n## Sanity / Ultimate / Epiphany (TB mỗi run)");
        sb.AppendLine($"- Sẹo còn lại cuối run (cả đội) TB {runs.Average(r => r.scarsEnd):0.0}");
        sb.AppendLine($"- INSANE {runs.Average(r => r.insane):0.0} lần · Ultimate {runs.Average(r => r.ults):0.0} lần · " +
                      $"Epiphany {runs.Average(r => r.epiphanies):0.0} (Divine tổng {runs.Sum(r => r.divines)})");

        sb.AppendLine("\n## Kinh tế / bộ bài");
        sb.AppendLine($"- Gold cuối TB {runs.Average(r => r.goldEnd):0} · bộ bài cuối TB {runs.Average(r => r.deckEnd):0.0} lá");
        sb.AppendLine("- Rest: " + Count(runs.SelectMany(r => r.restChoices)));
        sb.AppendLine("- Event: " + Count(runs.SelectMany(r => r.events)));
        sb.AppendLine("- Phòng đã vào: " + Count(runs.SelectMany(r => r.rooms)));
        sb.AppendLine("- Lá thêm vào: " + Count(runs.SelectMany(r => r.cardsAdded)));
        sb.AppendLine("- Lá bỏ đi: " + Count(runs.SelectMany(r => r.removed)));
        sb.AppendLine("- Trang bị mặc: " + Count(runs.SelectMany(r => r.gear).Select(g => g.Split('→')[0])));

        sb.AppendLine("\n## Dừng giữa chừng / lỗi game");
        foreach (var r in runs.Where(r => !string.IsNullOrEmpty(r.aborted))) sb.AppendLine($"- seed {r.seed}: {r.aborted}");
        foreach (var g in gameErrors.GroupBy(e => e.Substring(e.IndexOf(':') + 1)).Take(20))
            sb.AppendLine($"- x{g.Count()} {g.First()}");
        return sb.ToString();
    }

    static string Count(IEnumerable<string> items) =>
        string.Join(", ", items.GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));
}
