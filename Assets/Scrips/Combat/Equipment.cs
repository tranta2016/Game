using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Combat
{
    public enum EquipSlot { Weapon = 0, Chest = 1, Legs = 2 }
    public enum EquipTier { Common = 0, Rare = 1, Epic = 2 }

    /// <summary>Hiệu ứng đặc biệt của trang bị; logic nằm trong CombatManager (mục "Hiệu ứng trang bị").</summary>
    public enum ItemFx
    {
        None,
        DuelistSabre, BerserkerGreaves, TowerShield, WardenPlate, MoonlitStaff, SageRobe,  // riêng từng hero
        CommanderBlade, GuardianVow, AvengerGreaves,                                       // liên kết giữa hero
        ExecutionerAxe, ChampionPlate, HourglassGreaves,                                   // theo build lá bài
    }

    public class EquipmentData
    {
        public string name;
        public EquipSlot slot;
        public EquipTier tier;
        public int damage;          // cộng vào mỗi đòn từ bài của người mặc
        public int block;           // cộng vào bài có Block của người mặc
        public int hp;              // cộng vào máu tối đa chung của đội
        public float sanityResist;  // 0.1 = nhận ít hơn 10% sanity
        public int price;
        public ItemFx fx;           // None = món chỉ số thuần
        public string fxText;       // mô tả hiệu ứng (khớp số trong CombatManager)
        public string set;          // tên set (EquipmentSets), null = không thuộc set
        public Hero? only;          // chỉ hero này mặc được, null = ai cũng được

        public bool CanEquip(Hero h) => only == null || only.Value == h;

        public static string SlotName(EquipSlot s) => s switch
        {
            EquipSlot.Weapon => "Weapon",
            EquipSlot.Chest => "Chest Armor",
            _ => "Leg Armor",
        };

        public Color TierColor => tier switch
        {
            EquipTier.Common => new Color(0.75f, 0.75f, 0.78f),
            EquipTier.Rare => new Color(0.35f, 0.65f, 1f),
            _ => new Color(0.75f, 0.4f, 1f),
        };

        public string Stats()
        {
            var sb = new StringBuilder();
            if (damage > 0) sb.Append($"+{damage} Damage\n");
            if (block > 0) sb.Append($"+{block} Block\n");
            if (hp > 0) sb.Append($"+{hp} Max HP\n");
            if (sanityResist > 0) sb.Append($"{sanityResist * 100f:0}% Sanity Resist\n");
            if (fx != ItemFx.None) sb.Append($"<color=#FFD24A>{fxText}</color>\n");
            if (set != null) sb.Append($"<color=#7FD0FF>{set} Set</color>\n");
            if (only != null) sb.Append($"<color=#FF9090>{HeroInfo.Name(only.Value)} only</color>\n");
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>3 set đồ, mỗi set 3 món (Vũ khí/Áo/Quần). Số món đếm trên CẢ ĐỘI (RunState.SetCount).</summary>
    public static class EquipmentSets
    {
        public const string DrownedWatch = "Drowned Watch", Bladedancer = "Bladedancer", LanternKeeper = "Lantern Keeper";
        public static readonly string[] All = { DrownedWatch, Bladedancer, LanternKeeper };

        /// <summary>Thưởng khi đủ pieces món (2 hoặc 3).</summary>
        public static string Bonus(string set, int pieces) => (set, pieces) switch
        {
            (DrownedWatch, 2) => "Start of each turn: +3 Block.",
            (DrownedWatch, 3) => "Block is halved instead of lost at turn start.",
            (Bladedancer, 2) => "Reach Combo 3 in a turn: draw 1.",
            (Bladedancer, 3) => "Reach Combo 5 in a turn: +1 Energy.",
            (LanternKeeper, 2) => "End of turn: most stressed hero -5 Sanity.",
            (LanternKeeper, 3) => "A hero recovers from INSANE: all heroes -20 Sanity, +1 Ultimate.",
            _ => "",
        };
    }

    /// <summary>Trang bị: 9 món chỉ số (3 bậc × 3 slot) + món set / hiệu ứng. Thêm món mới vào CUỐI All (test dùng chỉ số).</summary>
    public static class EquipmentLibrary
    {
        public static readonly EquipmentData[] All =
        {
            new EquipmentData { name = "Iron Blade",    slot = EquipSlot.Weapon, tier = EquipTier.Common, damage = 2, price = 70 },
            new EquipmentData { name = "Steel Saber",   slot = EquipSlot.Weapon, tier = EquipTier.Rare,   damage = 3, price = 110 },
            new EquipmentData { name = "Runed Edge",    slot = EquipSlot.Weapon, tier = EquipTier.Epic,   damage = 5, price = 160 },

            new EquipmentData { name = "Leather Vest",  slot = EquipSlot.Chest,  tier = EquipTier.Common, block = 2, sanityResist = 0.05f, price = 70 },
            new EquipmentData { name = "Chain Mail",    slot = EquipSlot.Chest,  tier = EquipTier.Rare,   block = 3, sanityResist = 0.10f, price = 110 },
            new EquipmentData { name = "Warded Plate",  slot = EquipSlot.Chest,  tier = EquipTier.Epic,   block = 5, sanityResist = 0.15f, price = 160 },

            new EquipmentData { name = "Leather Pants", slot = EquipSlot.Legs,   tier = EquipTier.Common, hp = 6,  sanityResist = 0.05f, price = 70 },
            new EquipmentData { name = "Chain Greaves", slot = EquipSlot.Legs,   tier = EquipTier.Rare,   hp = 10, sanityResist = 0.08f, price = 110 },
            new EquipmentData { name = "Warded Legs",   slot = EquipSlot.Legs,   tier = EquipTier.Epic,   hp = 15, sanityResist = 0.12f, price = 160 },

            // ── Set (Rare): thưởng set nằm ở EquipmentSets ──
            new EquipmentData { name = "Watch Pike",       slot = EquipSlot.Weapon, tier = EquipTier.Rare, damage = 2, set = EquipmentSets.DrownedWatch, price = 110 },
            new EquipmentData { name = "Watch Coat",       slot = EquipSlot.Chest,  tier = EquipTier.Rare, block = 2, sanityResist = 0.05f, set = EquipmentSets.DrownedWatch, price = 110 },
            new EquipmentData { name = "Watch Boots",      slot = EquipSlot.Legs,   tier = EquipTier.Rare, hp = 6, sanityResist = 0.05f, set = EquipmentSets.DrownedWatch, price = 110 },
            new EquipmentData { name = "Dancer's Blade",   slot = EquipSlot.Weapon, tier = EquipTier.Rare, damage = 2, set = EquipmentSets.Bladedancer, price = 110 },
            new EquipmentData { name = "Dancer's Vest",    slot = EquipSlot.Chest,  tier = EquipTier.Rare, block = 2, sanityResist = 0.05f, set = EquipmentSets.Bladedancer, price = 110 },
            new EquipmentData { name = "Dancer's Sash",    slot = EquipSlot.Legs,   tier = EquipTier.Rare, hp = 6, sanityResist = 0.05f, set = EquipmentSets.Bladedancer, price = 110 },
            new EquipmentData { name = "Keeper's Rod",     slot = EquipSlot.Weapon, tier = EquipTier.Rare, damage = 2, set = EquipmentSets.LanternKeeper, price = 110 },
            new EquipmentData { name = "Keeper's Shawl",   slot = EquipSlot.Chest,  tier = EquipTier.Rare, block = 2, sanityResist = 0.05f, set = EquipmentSets.LanternKeeper, price = 110 },
            new EquipmentData { name = "Keeper's Sandals", slot = EquipSlot.Legs,   tier = EquipTier.Rare, hp = 6, sanityResist = 0.05f, set = EquipmentSets.LanternKeeper, price = 110 },

            // ── Riêng từng hero (Epic) ──
            new EquipmentData { name = "Duelist's Sabre",   slot = EquipSlot.Weapon, tier = EquipTier.Epic, damage = 3, only = Hero.Kael, price = 160,
                fx = ItemFx.DuelistSabre, fxText = "Kael's Attack at Combo 2+: +1 hit (once per turn)." },
            new EquipmentData { name = "Berserker Greaves", slot = EquipSlot.Legs,   tier = EquipTier.Epic, hp = 8, only = Hero.Kael, price = 160,
                fx = ItemFx.BerserkerGreaves, fxText = "When Kael goes INSANE: +3 Strength (once per fight)." },
            new EquipmentData { name = "Tower Shield",      slot = EquipSlot.Weapon, tier = EquipTier.Epic, damage = 1, only = Hero.Brann, price = 160,
                fx = ItemFx.TowerShield, fxText = "Whenever you apply Weak: +3 Block." },
            new EquipmentData { name = "Warden's Plate",    slot = EquipSlot.Chest,  tier = EquipTier.Epic, block = 4, sanityResist = 0.10f, only = Hero.Brann, price = 160,
                fx = ItemFx.WardenPlate, fxText = "A fully blocked enemy hit: target hero -3 Sanity." },
            new EquipmentData { name = "Moonlit Staff",     slot = EquipSlot.Weapon, tier = EquipTier.Epic, damage = 1, only = Hero.Lyra, price = 160,
                fx = ItemFx.MoonlitStaff, fxText = "Each 0-cost card played: all heroes -2 Sanity." },
            new EquipmentData { name = "Sage's Robe",       slot = EquipSlot.Chest,  tier = EquipTier.Epic, block = 2, sanityResist = 0.10f, only = Hero.Lyra, price = 160,
                fx = ItemFx.SageRobe, fxText = "First card with Draw each turn draws 1 more." },

            // ── Liên kết giữa hero ──
            new EquipmentData { name = "Commander's Blade", slot = EquipSlot.Weapon, tier = EquipTier.Rare, damage = 2, price = 110,
                fx = ItemFx.CommanderBlade, fxText = "When the wearer uses their Ultimate: +1 Strength." },
            new EquipmentData { name = "Guardian's Vow",    slot = EquipSlot.Chest,  tier = EquipTier.Epic, block = 3, sanityResist = 0.10f, price = 160,
                fx = ItemFx.GuardianVow, fxText = "The first enemy attack each turn aimed at an ally hits the wearer instead." },
            new EquipmentData { name = "Avenger's Greaves", slot = EquipSlot.Legs,   tier = EquipTier.Epic, hp = 8, price = 160,
                fx = ItemFx.AvengerGreaves, fxText = "Each time an ally loses HP: wearer's Attacks +3 damage next turn (max +9)." },

            // ── Theo build lá bài ──
            new EquipmentData { name = "Executioner's Axe", slot = EquipSlot.Weapon, tier = EquipTier.Epic, damage = 2, price = 160,
                fx = ItemFx.ExecutionerAxe, fxText = "Wearer's card kills an enemy: +1 Energy (once per turn)." },
            new EquipmentData { name = "Champion's Plate",  slot = EquipSlot.Chest,  tier = EquipTier.Epic, block = 3, sanityResist = 0.10f, price = 160,
                fx = ItemFx.ChampionPlate, fxText = "Each Power card played: +6 Block." },
            new EquipmentData { name = "Hourglass Greaves", slot = EquipSlot.Legs,   tier = EquipTier.Rare, hp = 5, price = 110,
                fx = ItemFx.HourglassGreaves, fxText = "End of turn: +2 Block per Retained card in hand." },
        };

        static readonly int[] TierWeight = { 45, 40, 15 };   // Shop / Rương. 60/30/10 cũ: item hiệu ứng hầu như không xuất hiện

        /// <summary>Chọn ngẫu nhiên tối đa count món khác nhau, bậc thấp ra nhiều hơn.
        /// tierWeight = tỉ trọng Common/Rare/Epic, null = mặc định của Shop/Rương.</summary>
        public static List<EquipmentData> Pick(int count, int[] tierWeight = null)
        {
            var w = tierWeight ?? TierWeight;
            var pool = new List<EquipmentData>(All);
            var result = new List<EquipmentData>();
            while (result.Count < count && pool.Count > 0)
            {
                // Chọn bậc trước (chỉ bậc còn món), rồi chọn đều 1 món trong bậc:
                // thêm món mới vào một bậc không làm lệch tỉ lệ giữa các bậc.
                int total = 0;
                for (int t = 0; t < w.Length; t++)
                    if (pool.Exists(e => (int)e.tier == t)) total += w[t];
                if (total <= 0) break;
                int r = RunMap.GameRng.Range(0, total), tier = 0;
                for (; tier < w.Length; tier++)
                {
                    if (!pool.Exists(e => (int)e.tier == tier)) continue;
                    r -= w[tier];
                    if (r < 0) break;
                }
                var inTier = pool.FindAll(e => (int)e.tier == tier);
                var pick = inTier[RunMap.GameRng.Range(0, inTier.Count)];
                result.Add(pick);
                pool.Remove(pick);
            }
            return result;
        }
    }

    /// <summary>3 slot trang bị của một nhân vật.</summary>
    public class HeroGear
    {
        public const float MaxSanityResist = 0.6f;
        public static readonly HeroGear None = new HeroGear();

        public readonly EquipmentData[] slots = new EquipmentData[3];

        public EquipmentData this[EquipSlot s] => slots[(int)s];

        public bool Has(ItemFx fx) => System.Array.Exists(slots, e => e != null && e.fx == fx);

        public int Damage => Sum(e => e.damage);
        public int Block => Sum(e => e.block);
        public int Hp => Sum(e => e.hp);
        public float SanityResist
        {
            get
            {
                float r = 0;
                foreach (var e in slots) if (e != null) r += e.sanityResist;
                return Mathf.Min(r, MaxSanityResist);
            }
        }

        int Sum(System.Func<EquipmentData, int> f)
        {
            int s = 0;
            foreach (var e in slots) if (e != null) s += f(e);
            return s;
        }
    }
}
