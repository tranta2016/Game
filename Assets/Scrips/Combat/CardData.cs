using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Combat
{
    public enum Hero { Kael = 0, Brann = 1, Lyra = 2 }
    public enum CardType { Attack, Skill, Power, Curse }
    public enum TargetMode { SingleEnemy, None }

    /// <summary>Thông tin cố định của 3 nhân vật: tên, vai trò, màu.</summary>
    public static class HeroInfo
    {
        public const int Count = 3;

        public static string Name(Hero h) => h.ToString();

        public static string Role(Hero h) => h switch
        {
            Hero.Kael => "Swordsman",
            Hero.Brann => "Guardian",
            _ => "Mage",
        };

        public static Color Color(Hero h) => h switch
        {
            Hero.Kael => new Color(0.80f, 0.28f, 0.25f),
            Hero.Brann => new Color(0.25f, 0.48f, 0.80f),
            _ => new Color(0.60f, 0.38f, 0.85f),
        };
    }

    /// <summary>Dữ liệu của một lá bài. Một lá có thể kết hợp nhiều hiệu ứng.</summary>
    [System.Serializable]
    public class CardData
    {
        public string title;
        public Hero owner;
        public int cost;
        public CardType type;
        public TargetMode target;

        public int damage;      // sát thương mỗi đòn
        public int hits = 1;    // số đòn
        public bool hitAll;     // đánh tất cả quái
        public int block;       // Block chung cho cả đội
        public int draw;        // rút thêm bài
        public int energy;      // nhận thêm năng lượng
        public int strength;    // Strength chung (cộng vào mọi đòn đánh)
        public int heal;        // hồi máu chung
        public int sanityAll;   // giảm sanity của cả đội (kể cả người đang điên)

        // Lá debuff (Dread) xuất hiện khi chủ lá bài phát điên
        public bool isDebuff;
        public float sanityRelief;  // giảm sanity của chủ lá
        public int holdPenalty;     // mất máu nếu còn trên tay cuối lượt

        public CardData Clone() => (CardData)MemberwiseClone();

        public string Describe(int teamStrength, int bonusBlock = 0)
        {
            var sb = new StringBuilder();
            if (isDebuff)
            {
                sb.Append($"Reduce {HeroInfo.Name(owner)}'s Sanity by {sanityRelief:0.#}.\n");
                sb.Append($"<color=#FF8080>Held at end of turn: lose {holdPenalty} HP.</color>");
                return sb.ToString();
            }
            if (damage > 0)
            {
                int dmg = damage + teamStrength;
                string dmgText = teamStrength > 0 ? $"<color=#7CFC7C>{dmg}</color>"
                               : teamStrength < 0 ? $"<color=#FF7070>{dmg}</color>"
                               : dmg.ToString();
                sb.Append($"Deal {dmgText} damage");
                if (hits > 1) sb.Append($" {hits} times");
                if (hitAll) sb.Append(" to ALL enemies");
                sb.Append(".\n");
            }
            if (block > 0) sb.Append(bonusBlock > 0 ? $"Gain <color=#7CFC7C>{block + bonusBlock}</color> Block.\n" : $"Gain {block} Block.\n");
            if (strength > 0) sb.Append($"Gain {strength} Strength.\n");
            if (heal > 0) sb.Append($"Restore {heal} HP.\n");
            if (sanityAll > 0) sb.Append($"Reduce ALL heroes' Sanity by {sanityAll}.\n");
            if (energy > 0) sb.Append($"Gain {energy} Energy.\n");
            if (draw > 0) sb.Append($"Draw {draw} card{(draw > 1 ? "s" : "")}.\n");
            return sb.ToString().TrimEnd();
        }

        /// <summary>Khung lá bài mang màu của nhân vật sở hữu.</summary>
        public Color FrameColor => isDebuff ? new Color(0.25f, 0.1f, 0.3f) : HeroInfo.Color(owner);

        /// <summary>Ô minh hoạ mang màu theo loại bài.</summary>
        public Color ArtColor => type switch
        {
            CardType.Attack => new Color(0.85f, 0.45f, 0.42f),
            CardType.Skill => new Color(0.45f, 0.65f, 0.90f),
            CardType.Power => new Color(0.92f, 0.78f, 0.40f),
            _ => new Color(0.45f, 0.2f, 0.5f),
        };
    }

    /// <summary>Danh sách lá bài của từng nhân vật. Thêm lá mới ở đây.</summary>
    public static class CardLibrary
    {
        // ── Kael – Kiếm sĩ ──
        public static CardData Slash() => new CardData
            { title = "Slash", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 6 };
        public static CardData HeavyBlow() => new CardData
            { title = "Heavy Blow", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 13 };
        public static CardData DoubleCut() => new CardData
            { title = "Double Cut", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, hits = 2 };
        public static CardData BattleCry() => new CardData
            { title = "Battle Cry", owner = Hero.Kael, cost = 1, type = CardType.Power, target = TargetMode.None, strength = 2 };

        // ── Brann – Hộ vệ ──
        public static CardData Guard() => new CardData
            { title = "Guard", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 5 };
        public static CardData ShieldBash() => new CardData
            { title = "Shield Bash", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4, block = 4 };
        public static CardData Sweep() => new CardData
            { title = "Sweep", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 4, hitAll = true };
        public static CardData Fortify() => new CardData
            { title = "Fortify", owner = Hero.Brann, cost = 2, type = CardType.Skill, target = TargetMode.None, block = 12 };

        // ── Lyra – Pháp sư ──
        public static CardData Spark() => new CardData
            { title = "Spark", owner = Hero.Lyra, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4 };
        public static CardData QuickStudy() => new CardData
            { title = "Quick Study", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, draw = 2 };
        public static CardData FocusMind() => new CardData
            { title = "Focus Mind", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, sanityAll = 15 };
        public static CardData ManaSurge() => new CardData
            { title = "Mana Surge", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, energy = 1 };
        public static CardData Mend() => new CardData
            { title = "Mend", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, heal = 5 };

        /// <summary>Các lá có thể xuất hiện ở Shop và Rương. Thêm lá mới vào đây.</summary>
        public static readonly System.Func<CardData>[] RewardPool =
        {
            Slash, HeavyBlow, DoubleCut, BattleCry,
            Guard, ShieldBash, Sweep, Fortify,
            Spark, QuickStudy, FocusMind, ManaSurge, Mend,
        };

        /// <summary>Lá Dread thay cho mọi lá của nhân vật đang điên.</summary>
        public static CardData Dread(Hero owner, float relief, int holdPenalty) => new CardData
        {
            title = "Dread", owner = owner, cost = 1, type = CardType.Curse, target = TargetMode.None,
            isDebuff = true, sanityRelief = relief, holdPenalty = holdPenalty
        };

        public static List<CardData> HeroDeck(Hero h)
        {
            var d = new List<CardData>();
            switch (h)
            {
                case Hero.Kael:
                    for (int i = 0; i < 3; i++) d.Add(Slash());
                    d.Add(HeavyBlow()); d.Add(DoubleCut()); d.Add(BattleCry());
                    break;
                case Hero.Brann:
                    for (int i = 0; i < 3; i++) d.Add(Guard());
                    d.Add(ShieldBash()); d.Add(Sweep()); d.Add(Fortify());
                    break;
                case Hero.Lyra:
                    d.Add(Spark()); d.Add(Spark());
                    d.Add(QuickStudy()); d.Add(FocusMind()); d.Add(ManaSurge()); d.Add(Mend());
                    break;
            }
            return d;
        }

        /// <summary>Bộ bài chung = gộp bài của cả 3 nhân vật (18 lá).</summary>
        public static List<CardData> TeamDeck()
        {
            var deck = new List<CardData>();
            for (int i = 0; i < HeroInfo.Count; i++) deck.AddRange(HeroDeck((Hero)i));
            return deck;
        }
    }
}
