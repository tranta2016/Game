using System.Collections.Generic;
using RunMap;
using UnityEngine;

namespace Combat
{
    /// <summary>Biome của Act 1, mỗi run chọn ngẫu nhiên 1. Hiện chỉ còn Underdocks; thêm biome mới = thêm giá trị enum + nhóm trận bên dưới.</summary>
    public enum Biome { Underdocks }

    /// <summary>Ô sprite trong CombatManager dùng khi chưa có ảnh riêng ở Resources/Enemies/.</summary>
    public enum SpriteSlot { A, B, Boss }

    /// <summary>Thông số một loại quái. Chỉ số là mức gốc ở tầng đầu, CombatManager nhân theo tầng.</summary>
    public class EnemyDef
    {
        public string name;
        public string spriteKey;           // Resources/Enemies/<spriteKey>.png
        public SpriteSlot fallback;        // không có ảnh riêng → dùng ô sprite này của CombatManager
        public int hp;
        public Color color;                // màu hình tròn tạm khi không có sprite nào
        public Vector2 size = new Vector2(2f, 1.7f);
        public Intent[] pattern;
        public Intent[] phase2;            // null = không đổi chiêu khi dưới 50% máu
        // Biên độ hiệu ứng thở (idle). Chỉ loài thở bằng phổi mới phồng lên xuống;
        // mang/da/máy móc/xác chết đuối thì đứng yên (0).
        public float breathe;
        public float sway;                 // lắc lư nghiêng qua lại (độ), cho quái nổi trên nước; 0 = không
        public bool lure;                  // đòn luôn nhắm hero có Sanity cao nhất (Siren's Lure)
        public string background;          // Resources/Backgrounds/<background>.png riêng cho trận có quái này; null = nền theo loại trận
    }

    /// <summary>
    /// Danh sách quái và các nhóm trận theo biome.
    /// Trận dễ (weak) chỉ dùng cho 3 hàng phòng đầu Act, như StS2.
    /// </summary>
    public static class EnemyRoster
    {
        static Intent A(int dmg, int times = 1) => Intent.Attack(dmg, times);
        static Intent D(int block) => Intent.Defend(block);
        static Intent B(int str) => Intent.Buff(str);
        static Intent Scream(int sanity) => Intent.Scream(sanity);
        static Intent Curse(int cards) => Intent.Curse(cards);
        static Intent Weaken(int turns) => Intent.Weaken(turns);

        public static readonly Dictionary<string, EnemyDef> Defs = new Dictionary<string, EnemyDef>();

        static EnemyDef Add(EnemyDef d) { Defs[d.name] = d; return d; }

        static EnemyRoster()
        {
            // ───────── Underdocks (hầm cống ngập nước: ít quái, đánh mạnh, nhiều giáp) ─────────
            // Thường – dễ
            Add(new EnemyDef { name = "Bilge Rat", breathe = 0.02f, spriteKey = "bilge_rat", fallback = SpriteSlot.B, hp = 16,
                color = new Color(0.45f, 0.38f, 0.32f), size = new Vector2(1.7f, 1.3f) * 0.65f,
                pattern = new[] { A(3, 2), A(6), B(1) } });
            Add(new EnemyDef { name = "Barnacle Crab", spriteKey = "barnacle_crab", fallback = SpriteSlot.B, hp = 22,
                color = new Color(0.75f, 0.4f, 0.3f), size = new Vector2(1.9f, 1.4f) * 0.65f,
                pattern = new[] { D(6), A(3, 3), A(8) } });
            Add(new EnemyDef { name = "Sludge Leech", spriteKey = "sludge_leech", fallback = SpriteSlot.A, hp = 27,
                color = new Color(0.35f, 0.45f, 0.3f), size = new Vector2(2f, 1.3f) * 0.65f,
                pattern = new[] { A(5), Curse(1), A(9) } });   // Curse: nhét Brine vào chồng bỏ bài
            // Thường – mạnh
            Add(new EnemyDef { name = "Drowned Deckhand", spriteKey = "drowned_deckhand", fallback = SpriteSlot.A, hp = 42,
                color = new Color(0.4f, 0.55f, 0.6f), size = new Vector2(1.8f, 2.4f),
                pattern = new[] { A(9), A(4, 2), D(7), Weaken(1) } });
            Add(new EnemyDef { name = "Pump Golem", spriteKey = "pump_golem", fallback = SpriteSlot.A, hp = 52,
                color = new Color(0.55f, 0.45f, 0.35f), size = new Vector2(2.4f, 2.5f),
                pattern = new[] { D(10), A(6, 2), A(14) } });
            Add(new EnemyDef { name = "Ironshell Clam", spriteKey = "ironshell_clam", fallback = SpriteSlot.A, hp = 54,
                color = new Color(0.45f, 0.5f, 0.6f), size = new Vector2(2.3f, 1.7f) * 0.75f,
                pattern = new[] { D(14), A(11) } });
            // Elite
            // Siren's Lure: đòn luôn nhắm người đang gần điên nhất → Scream đẩy Sanity lên, đòn đánh đẩy qua ngưỡng
            Add(new EnemyDef { name = "Sluice Siren", spriteKey = "sluice_siren", fallback = SpriteSlot.A, hp = 70, lure = true,
                background = "underdocks_siren",
                color = new Color(0.3f, 0.6f, 0.65f), size = new Vector2(2.6f, 3f),
                pattern = new[] { Scream(12), A(5, 3), D(10), A(15) },   // bot: Siren quá dễ (thua 2%)
                phase2 = new[] { Scream(16), A(6, 3), A(15) } });
            // Bosun: Weaken làm trận kéo dài, phase 2 bắt lính (nhét Brine)
            Add(new EnemyDef { name = "Drowned Bosun", spriteKey = "drowned_bosun", fallback = SpriteSlot.A, hp = 85,
                color = new Color(0.35f, 0.4f, 0.45f), size = new Vector2(3f, 3.1f),
                pattern = new[] { A(12), Weaken(1), A(6, 3), B(3) },     // bot: Elite ×1.25 với 14/16 → thua 36% vs Siren 14%
                phase2 = new[] { B(2), A(14), Curse(2), A(7, 3) } });
            // Boss
            Add(new EnemyDef { name = "Bilgemaw", sway = 2f, spriteKey = "bilgemaw", fallback = SpriteSlot.Boss, hp = 110,   // bot: 130 → thua 67%, 115 → ~70% sau phần A
                color = new Color(0.25f, 0.4f, 0.4f), size = new Vector2(4.2f, 3.4f),
                pattern = new[] { D(15), A(10), A(4, 4), B(2) },
                phase2 = new[] { B(1), A(18), A(6, 4), D(12) } });  // bot: B(3) + đòn 6×4 → Strength dồn, thua ~70%
        }

        // Mỗi phần tử là một trận: tên các quái, trái → phải
        static readonly Dictionary<Biome, string[][]> weak = new Dictionary<Biome, string[][]>
        {
            [Biome.Underdocks] = new[]
            {
                new[] { "Bilge Rat", "Bilge Rat" },
                new[] { "Barnacle Crab", "Sludge Leech" },
                new[] { "Sludge Leech", "Bilge Rat" },
                new[] { "Barnacle Crab", "Bilge Rat" },
                new[] { "Bilge Rat", "Bilge Rat", "Bilge Rat" },
                new[] { "Barnacle Crab", "Barnacle Crab" },
                new[] { "Sludge Leech", "Sludge Leech" },
            },
        };
        static readonly Dictionary<Biome, string[][]> strong = new Dictionary<Biome, string[][]>
        {
            [Biome.Underdocks] = new[]
            {
                new[] { "Drowned Deckhand" },
                new[] { "Pump Golem" },
                new[] { "Ironshell Clam", "Bilge Rat" },
                new[] { "Barnacle Crab", "Drowned Deckhand" },
                new[] { "Bilge Rat", "Bilge Rat", "Sludge Leech" },
                new[] { "Drowned Deckhand", "Bilge Rat" },
                new[] { "Pump Golem", "Bilge Rat" },
                new[] { "Ironshell Clam", "Sludge Leech" },
                new[] { "Barnacle Crab", "Barnacle Crab", "Bilge Rat" },
            },
        };
        static readonly Dictionary<Biome, string[][]> elites = new Dictionary<Biome, string[][]>
        {
            [Biome.Underdocks] = new[] { new[] { "Sluice Siren" }, new[] { "Drowned Bosun" } },
        };
        static readonly Dictionary<Biome, string[][]> bosses = new Dictionary<Biome, string[][]>
        {
            [Biome.Underdocks] = new[] { new[] { "Bilgemaw" } },
        };

        /// <summary>Số hàng phòng đầu Act chỉ gặp trận dễ.</summary>
        public const int WeakRows = 3;

        public static string[] Pick(Biome biome, NodeType type, bool weakFight)
        {
            string[][] pool = type == NodeType.Boss ? bosses[biome]
                : type == NodeType.Elite ? elites[biome]
                : weakFight ? weak[biome] : strong[biome];
            return pool[GameRng.Range(0, pool.Length)];
        }

        /// <summary>Vị trí x của từng quái theo số lượng trong trận.</summary>
        public static float[] Slots(int count) => count switch
        {
            1 => new[] { 4.7f },
            2 => new[] { 2.4f, 6.6f },
            _ => new[] { 1.4f, 4.3f, 7.2f },
        };

        /// <summary>
        /// Nền riêng của biome ở Resources/Backgrounds/, null = dùng nền chung trong ArtLibrary.
        /// Quái có nền riêng (EnemyDef.background) thì dùng nền đó. Còn lại ở Underdocks: trận thường random 1 trong 3,
        /// Elite và Boss mỗi loại một nền.
        /// </summary>
        public static Sprite Background(Biome biome, NodeType type, string[] group)
        {
            foreach (var n in group)
                if (Defs[n].background != null) return Resources.Load<Sprite>("Backgrounds/" + Defs[n].background);
            if (biome != Biome.Underdocks) return null;
            string key = type == NodeType.Boss ? "underdocks_boss"
                : type == NodeType.Elite ? "underdocks_elite"
                : "underdocks_" + Random.Range(1, 4);
            return Resources.Load<Sprite>("Backgrounds/" + key);
        }

        /// <summary>
        /// Điểm trên ảnh nền (0..1, gốc dưới-trái) mà party phải đứng lên; null = nền căn giữa như thường.
        /// underdocks_boss: giữa mặt ván bến tàu (ván chiếm x 0..0.47, mặt ván y 0.38..0.49).
        /// </summary>
        public static Vector2? FloorAnchor(Sprite background) =>
            background != null && background.name == "underdocks_boss" ? new Vector2(0.2f, 0.44f) : (Vector2?)null;

        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        /// <summary>Ảnh riêng ở Resources/Enemies/, null nếu chưa có.</summary>
        public static Sprite LoadSprite(EnemyDef d)
        {
            if (!spriteCache.TryGetValue(d.spriteKey, out var s) || s == null)
            {
                s = Resources.Load<Sprite>("Enemies/" + d.spriteKey);
                spriteCache[d.spriteKey] = s;
            }
            return s;
        }
    }
}
