using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Combat
{
    public enum EquipSlot { Weapon = 0, Chest = 1, Legs = 2 }
    public enum EquipTier { Common = 0, Rare = 1, Epic = 2 }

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
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>9 món trang bị: 3 bậc × 3 slot. Thêm món mới vào All.</summary>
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
        };

        static readonly int[] TierWeight = { 60, 30, 10 };

        /// <summary>Chọn ngẫu nhiên tối đa count món khác nhau, bậc thấp ra nhiều hơn.</summary>
        public static List<EquipmentData> Pick(int count)
        {
            var pool = new List<EquipmentData>(All);
            var result = new List<EquipmentData>();
            while (result.Count < count && pool.Count > 0)
            {
                int total = 0;
                foreach (var e in pool) total += TierWeight[(int)e.tier];
                int r = Random.Range(0, total);
                foreach (var e in pool)
                {
                    r -= TierWeight[(int)e.tier];
                    if (r >= 0) continue;
                    result.Add(e);
                    pool.Remove(e);
                    break;
                }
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
