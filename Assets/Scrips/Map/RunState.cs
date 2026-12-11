using System.Collections.Generic;
using System.IO;
using Combat;
using UnityEngine;

namespace RunMap
{
    /// <summary>Tiến độ của run hiện tại, sống qua các lần đổi scene (static). Lưu ra file JSON để Continue.</summary>
    public static class RunState
    {
        public static MapData Map;           // null = chưa có run
        public static MapNode Current;       // node vừa chọn, null = chưa đi bước nào
        public static int PartyHp = -1;      // -1 = đầy máu
        public static int PartyMaxHp = -1;
        public static int Gold;
        public static List<CardData> Deck;  // null = chưa có run, combat dùng bộ bài mặc định
        public static HeroGear[] Gear;      // theo thứ tự Hero; null = chưa có run
        public static bool PendingChest;    // vừa hạ Elite → mở rương khi về map
        public static Biome Biome;          // biome của Act 1, chọn ngẫu nhiên mỗi run (EnemyRoster)
        public static float[] Sanity;       // theo thứ tự Hero, tỉ lệ 0..1 của Sanity tối đa; null = chưa có run
        public static bool[] Insane;        // INSANE giữ sang trận sau cho tới khi Sanity về 0
        public static int[] Scars;          // vết sẹo theo Hero: +1 mỗi lần phát điên, tối đa MaxScars
        public static RunStats Stats = new RunStats();   // cho màn tổng kết run

        /// <summary>Số liệu cả run, lưu cùng save (save cũ không có thì JsonUtility tạo bản rỗng).</summary>
        [System.Serializable]
        public class RunStats
        {
            public int battlesWon, elitesWon, enemiesSlain, goldEarned, cardsAdded;
            public float seconds;
        }

        public const float SanityRecoverPerNode = 0.05f; // mỗi node đi qua: -5% Sanity (bot: 10% thì Sanity không bao giờ đọng lại)
        public const int MaxScars = 3;
        public const float ScarFloor = 0.10f;            // mỗi sẹo: hồi theo node không kéo Sanity xuống dưới 10%
        public const float TherapyRelief = 0.40f;        // Rest → Therapy: -40% Sanity cả đội
        public const float RestHealRatio = 0.30f;        // Rest → Rest: hồi 30% máu tối đa

        public const int StartGold = 999; // shortcut: tạm 999 để test, trả về 100 khi cân bằng game

        public static bool Active => Map != null;

        // ───── Phòng "?" (cơ chế Unknown room của Slay the Spire) ─────
        // Mỗi lần vào "?", tung theo tỉ lệ hiện tại; phần còn lại là Event.
        // Loại không ra thì tăng thêm đúng mức gốc, loại vừa ra thì quay về mức gốc.
        const float UnknownMonsterBase = 0.10f, UnknownShopBase = 0.03f, UnknownTreasureBase = 0.02f;
        static float unknownMonster, unknownShop, unknownTreasure;

        static void ResetUnknownOdds()
        {
            unknownMonster = UnknownMonsterBase;
            unknownShop = UnknownShopBase;
            unknownTreasure = UnknownTreasureBase;
        }

        /// <summary>Quyết định phòng "?" hoá ra là gì: Combat, Shop, Treasure hoặc Event.</summary>
        public static NodeType RollUnknown()
        {
            float r = GameRng.Value;
            NodeType result;
            if (r < unknownMonster) result = NodeType.Combat;
            else if (r < unknownMonster + unknownShop) result = NodeType.Shop;
            else if (r < unknownMonster + unknownShop + unknownTreasure) result = NodeType.Treasure;
            else result = NodeType.Event;

            unknownMonster = result == NodeType.Combat ? UnknownMonsterBase : unknownMonster + UnknownMonsterBase;
            unknownShop = result == NodeType.Shop ? UnknownShopBase : unknownShop + UnknownShopBase;
            unknownTreasure = result == NodeType.Treasure ? UnknownTreasureBase : unknownTreasure + UnknownTreasureBase;
            return result;
        }

        public static void NewRun(int seed)
        {
            Map = MapGenerator.Generate(seed);
            Biome = (Biome)new System.Random(seed).Next(System.Enum.GetValues(typeof(Biome)).Length);
            ResetUnknownOdds();
            Current = null;
            PendingChest = false;
            PartyHp = PartyMaxHp = -1;
            Gold = StartGold;
            Deck = CardLibrary.TeamDeck();
            Gear = new HeroGear[HeroInfo.Count];
            for (int i = 0; i < Gear.Length; i++) Gear[i] = new HeroGear();
            Sanity = new float[HeroInfo.Count];
            Insane = new bool[HeroInfo.Count];
            Scars = new int[HeroInfo.Count];
            Stats = new RunStats();
        }

        /// <summary>Đi qua một node: mỗi hero hồi SanityRecoverPerNode nhưng không xuống dưới mức sẹo (Scars × ScarFloor).</summary>
        public static void RecoverOnNode()
        {
            if (Sanity == null) return;
            for (int i = 0; i < Sanity.Length; i++)
            {
                float floor = ScarCount(i) * ScarFloor;
                if (Sanity[i] <= floor) continue;
                Sanity[i] = UnityEngine.Mathf.Max(floor, Sanity[i] - SanityRecoverPerNode);
                if (Sanity[i] <= 0.0001f) Insane[i] = false;
            }
        }

        public static int ScarCount(int hero) => Scars != null && hero < Scars.Length ? Scars[hero] : 0;

        public static void AddScar(int hero)
        {
            if (Scars != null && hero < Scars.Length) Scars[hero] = UnityEngine.Mathf.Min(MaxScars, Scars[hero] + 1);
        }

        /// <summary>Xoá count sẹo (hero = -1: cả đội).</summary>
        public static void HealScars(int count, int hero = -1)
        {
            if (Scars == null) return;
            for (int i = 0; i < Scars.Length; i++)
                if (hero < 0 || i == hero) Scars[i] = UnityEngine.Mathf.Max(0, Scars[i] - count);
        }

        /// <summary>Giảm Sanity (hero = -1: cả đội); về 0 thì hết INSANE (ngoài trận: không có Free Ult / Epiphany).</summary>
        public static void RelieveSanity(float ratio, int hero = -1)
        {
            if (Sanity == null) return;
            for (int i = 0; i < Sanity.Length; i++)
            {
                if (hero >= 0 && i != hero) continue;
                Sanity[i] = UnityEngine.Mathf.Max(0f, Sanity[i] - ratio);
                if (Sanity[i] <= 0.0001f) Insane[i] = false;
            }
        }

        /// <summary>Tăng Sanity ngoài trận (đã trừ kháng từ trang bị); đầy thì INSANE.</summary>
        public static void RaiseSanity(int hero, float ratio)
        {
            if (Sanity == null) return;
            ratio *= 1f - GearOf((Hero)hero).SanityResist;
            Sanity[hero] = UnityEngine.Mathf.Min(1f, Sanity[hero] + ratio);
            if (Sanity[hero] >= 0.9999f && !Insane[hero]) { Insane[hero] = true; AddScar(hero); }
        }

        public static void CureInsane(int hero)
        {
            if (Sanity == null) return;
            Sanity[hero] = 0f;
            Insane[hero] = false;
        }

        /// <summary>Rest: hồi máu chung theo tỉ lệ máu tối đa. -1 = đang đầy máu.</summary>
        public static void RestHeal()
        {
            if (PartyHp <= 0) return;
            PartyHp = UnityEngine.Mathf.Min(PartyMaxHp, PartyHp + UnityEngine.Mathf.RoundToInt(PartyMaxHp * RestHealRatio));
        }

        /// <summary>Nhận Gold (thưởng trận, rương, sự kiện), đếm vào số liệu run.</summary>
        public static void EarnGold(int amount)
        {
            Gold += amount;
            Stats.goldEarned += amount;
        }

        /// <summary>Thêm lá vào bộ bài (thưởng, mua, nhân bản), đếm vào số liệu run.</summary>
        public static void AddCard(CardData c)
        {
            if (Deck == null) return;
            Deck.Add(c);
            Stats.cardsAdded++;
        }

        public static HeroGear GearOf(Hero h) => Gear != null ? Gear[(int)h] : HeroGear.None;

        public static int TotalGearHp()
        {
            int s = 0;
            if (Gear != null) foreach (var g in Gear) s += g.Hp;
            return s;
        }

        /// <summary>Số món của set đang mặc trên CẢ ĐỘI.</summary>
        public static int SetCount(string set)
        {
            int n = 0;
            if (Gear != null)
                foreach (var g in Gear)
                    foreach (var e in g.slots)
                        if (e != null && e.set == set) n++;
            return n;
        }

        /// <summary>Mặc đồ vào slot của nhân vật, món cũ bị bỏ. Máu hiện tại đổi theo máu tối đa.
        /// Đồ riêng của hero khác thì không mặc được (bỏ qua).</summary>
        public static void Equip(Hero h, EquipmentData item)
        {
            if (!item.CanEquip(h)) return;
            var gear = Gear[(int)h];
            int delta = item.hp - (gear[item.slot]?.hp ?? 0);
            gear.slots[(int)item.slot] = item;
            if (PartyHp > 0) // -1 = đầy máu, combat tự tính lại máu tối đa
            {
                PartyMaxHp += delta;
                PartyHp = UnityEngine.Mathf.Clamp(PartyHp + delta, 1, PartyMaxHp);
            }
        }

        public static void Clear()
        {
            Map = null;
            Current = null;
            PartyHp = PartyMaxHp = -1;
            Gold = 0;
            PendingChest = false;
            entering = null;
            Deck = null;
            Gear = null;
            Sanity = null;
            Insane = null;
            Scars = null;
            Stats = new RunStats();
        }

        // ───────────────────────── Lưu / Continue ─────────────────────────
        // Lưu ở 3 lúc: vừa chọn phòng (trước khi vào), đóng phòng về map, thắng trận.
        // Continue luôn đọc file: đang dở phòng nào thì vào lại phòng đó với cùng seed (GameRng) nên ra y hệt.

        const int SaveVersion = 1;
        static MapNode entering;    // phòng đang dở lúc lưu, MapManager vào lại khi Continue
        static string savePath;

        public static string SavePath
        {
            get => savePath ??= Path.Combine(Application.persistentDataPath, "run.json");
            set => savePath = value;
        }

        [System.Serializable]
        class SaveData
        {
            public int version;
            public int seed, biome;
            public int currentFloor = -1, currentCol;
            public int enterFloor = -1, enterCol;
            public List<int> visited = new List<int>();   // floor * 100 + col
            public int partyHp, partyMaxHp, gold;
            public bool pendingChest;
            public List<CardData> deck;
            public string[] gear;                          // Hero × EquipSlot, "" = trống
            public float[] sanity;
            public bool[] insane;
            public int[] scars;                            // save cũ không có: coi như chưa có sẹo
            public float unknownMonster, unknownShop, unknownTreasure;
            public RunStats stats;
        }

        /// <summary>Seed random của một phòng; salt tách các lần tung khác nhau trong cùng phòng (vd rương sau Elite).</summary>
        public static int RoomSeed(MapNode n, int salt = 0) =>
            unchecked(Map.seed * 486187739 + n.floor * 7919 + n.col * 104729 + salt * 15485863);

        /// <summary>entering = phòng vừa chọn nhưng chưa vào: Continue sẽ vào lại phòng này.</summary>
        public static void Save(MapNode entering = null)
        {
            if (!Active) return;
            var d = new SaveData
            {
                version = SaveVersion, seed = Map.seed, biome = (int)Biome,
                partyHp = PartyHp, partyMaxHp = PartyMaxHp, gold = Gold, pendingChest = PendingChest,
                deck = Deck, sanity = Sanity, insane = Insane, scars = Scars,
                unknownMonster = unknownMonster, unknownShop = unknownShop, unknownTreasure = unknownTreasure,
                gear = new string[HeroInfo.Count * 3], stats = Stats,
            };
            foreach (var floor in Map.floors)
                foreach (var n in floor)
                    if (n.visited) d.visited.Add(n.floor * 100 + n.col);
            if (Current != null) { d.currentFloor = Current.floor; d.currentCol = Current.col; }
            if (entering != null) { d.enterFloor = entering.floor; d.enterCol = entering.col; }
            for (int i = 0; i < d.gear.Length; i++) d.gear[i] = Gear[i / 3].slots[i % 3]?.name ?? "";

            // Ghi file tạm rồi thay, tắt máy giữa chừng không làm hỏng file cũ
            string tmp = SavePath + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(SavePath)) File.Replace(tmp, SavePath, null);
                else File.Move(tmp, SavePath);
            }
            catch (System.Exception e) { Debug.LogWarning($"Không lưu được run: {e.Message}"); }
        }

        /// <summary>Có file lưu đọc được (hỏng / bản cũ = không có).</summary>
        public static bool HasSave => ReadSave() != null;

        /// <summary>Nạp run từ file; false nếu không có hoặc file hỏng (RunState giữ nguyên).</summary>
        public static bool Load()
        {
            var d = ReadSave();
            if (d == null) return false;
            var map = MapGenerator.Generate(d.seed);
            MapNode Find(int f, int c) => f >= 0 && f < map.floors.Count ? map.floors[f].Find(x => x.col == c) : null;

            foreach (int k in d.visited)
            {
                var v = Find(k / 100, k % 100);
                if (v == null) return false;
                v.visited = true;
            }
            var current = Find(d.currentFloor, d.currentCol);
            var enter = Find(d.enterFloor, d.enterCol);
            if ((d.currentFloor >= 0 && current == null) || (d.enterFloor >= 0 && enter == null)) return false;

            var gear = new HeroGear[HeroInfo.Count];
            for (int i = 0; i < gear.Length; i++) gear[i] = new HeroGear();
            for (int i = 0; i < d.gear.Length; i++)
                gear[i / 3].slots[i % 3] = System.Array.Find(EquipmentLibrary.All, e => e.name == d.gear[i]); // tên lạ → trống

            Map = map;
            Biome = (Biome)d.biome;
            Current = current;
            entering = enter;
            PartyHp = d.partyHp; PartyMaxHp = d.partyMaxHp; Gold = d.gold;
            PendingChest = d.pendingChest;
            Deck = d.deck;
            Gear = gear;
            Sanity = d.sanity; Insane = d.insane;
            Scars = d.scars != null && d.scars.Length == HeroInfo.Count ? d.scars : new int[HeroInfo.Count];
            unknownMonster = d.unknownMonster; unknownShop = d.unknownShop; unknownTreasure = d.unknownTreasure;
            Stats = d.stats ?? new RunStats();
            return true;
        }

        /// <summary>Phòng đang dở khi lưu (chỉ trả một lần), null = đang ở map.</summary>
        public static MapNode TakeEntering()
        {
            var n = entering;
            entering = null;
            return n;
        }

        public static void DeleteSave()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (System.Exception e) { Debug.LogWarning($"Không xoá được file lưu: {e.Message}"); }
        }

        static SaveData ReadSave()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                int n = HeroInfo.Count;
                if (d == null || d.version != SaveVersion || d.deck == null || d.visited == null
                    || d.gear?.Length != n * 3 || d.sanity?.Length != n || d.insane?.Length != n) return null;
                return d;
            }
            catch (System.Exception) { return null; } // file hỏng: coi như không có
        }
    }

    /// <summary>Random của gameplay (trận, phòng, phần thưởng). Seed theo phòng để Continue chơi lại y hệt;
    /// hiệu ứng hình vẫn dùng UnityEngine.Random cho khỏi lệch chuỗi.</summary>
    public static class GameRng
    {
        static System.Random rng = new System.Random();
        public static void Seed(int seed) => rng = new System.Random(seed);
        public static int Range(int min, int maxExclusive) => rng.Next(min, maxExclusive);
        public static float Value => (float)rng.NextDouble();
    }
}
