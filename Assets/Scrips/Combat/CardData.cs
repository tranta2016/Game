using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Combat
{
    public enum Hero { Kael = 0, Brann = 1, Lyra = 2 }
    public enum CardType { Attack, Skill, Power, Curse }
    public enum TargetMode { SingleEnemy, None }
    /// <summary>Starter = lá khởi đầu và biến thể (không có trong kho thưởng).</summary>
    public enum CardRarity { Starter, Common, Uncommon, Rare }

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
        public int sanityTop;   // giảm sanity của người đang cao nhất
        public int weak;        // gây Weak lên mục tiêu (hitAll: mọi quái)
        public bool blockDamage; // sát thương mỗi đòn = Block chung hiện có

        // Lá debuff (Dread) xuất hiện khi chủ lá bài phát điên
        public bool isDebuff;
        public float sanityRelief;  // giảm sanity của chủ lá
        public int holdPenalty;     // mất máu nếu còn trên tay cuối lượt

        // Combo = số lá Attack đã đánh trước đó trong lượt (của cả đội)
        public int comboMin;        // >0: thưởng combo khi Combo >= comboMin
        public int comboHits;       // thưởng: thêm số đòn
        public int comboDraw;       // thưởng: rút thêm
        public int comboEnergy;     // thưởng: thêm năng lượng
        public int perComboDamage;  // +sát thương mỗi Combo
        public int perComboHits;    // +đòn mỗi Combo
        public int maxHits;         // trần số đòn, 0 = không giới hạn
        public int addCombo;        // lá không phải Attack nhưng vẫn cộng Combo
        public bool retain;         // cuối lượt giữ lại trên tay

        // Epiphany
        public bool upgraded;       // đã bừng tỉnh, không bừng tỉnh lại (chỉ Meditation đổi được)
        public string baseTitle;    // tên lá gốc (dùng cho ảnh), null = chưa bừng tỉnh
        public bool divine;         // biến thể Divine: hiếm, mạnh hơn

        // Lá Neutral: không thuộc hero nào (owner bị bỏ qua) → không thành Dread, không ăn trang bị, không Epiphany
        public bool neutral;
        public CardRarity rarity;   // độ hiếm trong kho thưởng (tỉ lệ ra và giá Shop)

        // Trạng thái (phần A)
        public int vulnerable;      // gây Vulnerable lên mục tiêu (hitAll: mọi quái): nhận +50% sát thương
        public int bleed;           // gây Bleed MỖI HIT trúng: quái mất máu bằng Bleed lúc hành động, rồi Bleed −1
        public bool doubleBleed;    // nhân đôi Bleed của mục tiêu
        public int thorns;          // Thorns cho đội tới lượt sau: quái đánh trúng thì nhận lại sát thương
        public int ward;            // Ward cho đội tới lượt sau: chặn Sanity sắp tăng
        public bool taunt;          // mọi quái đánh Brann trong lượt này
        public int blockPerTurn;    // Power: đầu mỗi lượt +Block
        public int wardPerTurn;     // Power: đầu mỗi lượt +Ward
        public int sanitySelf;      // chủ lá tự tăng Sanity (đánh đổi)
        public bool exhaust;        // đánh xong thì mất khỏi trận (lá rác Brine)

        public string ArtKey => string.IsNullOrEmpty(baseTitle) ? title : baseTitle;

        public CardData Clone() => (CardData)MemberwiseClone();

        public bool ComboActive(int combo) => comboMin > 0 && combo >= comboMin;

        public int Hits(int combo)
        {
            int n = Mathf.Max(1, hits) + perComboHits * combo + (ComboActive(combo) ? comboHits : 0);
            return maxHits > 0 ? Mathf.Min(n, maxHits) : n;
        }

        public int DamageAt(int combo, int partyBlock = 0) => blockDamage ? partyBlock : damage + perComboDamage * combo;

        /// <summary>combo &lt; 0 = ngoài trận (Shop/Rest): chỉ ghi luật, không tính theo Combo hiện tại.
        /// partyBlock &lt; 0 = ngoài trận: lá blockDamage ghi luật thay vì số.</summary>
        public string Describe(int teamStrength, int bonusBlock = 0, int combo = -1, int partyBlock = -1)
        {
            var sb = new StringBuilder();
            if (isDebuff)
            {
                sb.Append($"Reduce {HeroInfo.Name(owner)}'s Sanity by {sanityRelief:0.#}.\n");
                sb.Append($"<color=#FF8080>Held at end of turn: lose {holdPenalty} HP.</color>");
                return sb.ToString();
            }
            if (divine) sb.Append("<color=#FFD24A>Divine.</color>\n");
            if (retain) sb.Append("<color=#FFD24A>Retain.</color>\n");
            if (exhaust) sb.Append("<color=#C0A0FF>Exhaust.</color>\n");
            int c = Mathf.Max(0, combo);
            if (blockDamage && partyBlock < 0)
                sb.Append($"Deal damage equal to your Block{(hitAll ? " to ALL enemies" : "")}.\n");
            else if (damage > 0 || blockDamage)
            {
                int dmg = DamageAt(c, partyBlock) + teamStrength;
                string dmgText = teamStrength > 0 || dmg > damage ? $"<color=#7CFC7C>{dmg}</color>"
                               : teamStrength < 0 ? $"<color=#FF7070>{dmg}</color>"
                               : dmg.ToString();
                int n = Hits(c);
                sb.Append($"Deal {dmgText} damage");
                if (n > 1) sb.Append($" {n} times");
                if (hitAll) sb.Append(" to ALL enemies");
                sb.Append(".\n");
            }
            if (perComboDamage > 0) sb.Append($"+{perComboDamage} damage per Combo.\n");
            if (perComboHits > 0) sb.Append($"+{perComboHits} hit per Combo{(maxHits > 0 ? $" (max {maxHits})" : "")}.\n");
            if (comboMin > 0)
            {
                var bonus = new List<string>();
                if (comboHits > 0) bonus.Add($"+{comboHits} hit");
                if (comboDraw > 0) bonus.Add($"draw {comboDraw}");
                if (comboEnergy > 0) bonus.Add($"gain {comboEnergy} Energy");
                string line = $"Combo {comboMin}+: {string.Join(", ", bonus)}.";
                sb.Append(ComboActive(combo) ? $"<color=#7CFC7C>{line}</color>\n" : $"{line}\n");
            }
            if (bleed > 0) sb.Append($"Apply {bleed} Bleed{(hits > 1 || perComboHits > 0 ? " per hit" : "")}.\n");
            if (doubleBleed) sb.Append("Double the target's Bleed.\n");
            if (vulnerable > 0) sb.Append($"Apply {vulnerable} Vulnerable{(hitAll ? " to ALL enemies" : "")}.\n");
            if (weak > 0) sb.Append($"Apply {weak} Weak{(hitAll ? " to ALL enemies" : "")}.\n");
            if (taunt) sb.Append("All enemies attack Brann this turn.\n");
            if (block > 0) sb.Append(bonusBlock > 0 ? $"Gain <color=#7CFC7C>{block + bonusBlock}</color> Block.\n" : $"Gain {block} Block.\n");
            if (thorns > 0) sb.Append($"Gain {thorns} Thorns.\n");
            if (ward > 0) sb.Append($"Gain {ward} Ward.\n");
            if (blockPerTurn > 0) sb.Append($"Start of each turn: gain {blockPerTurn} Block.\n");
            if (wardPerTurn > 0) sb.Append($"Start of each turn: gain {wardPerTurn} Ward.\n");
            if (strength > 0) sb.Append($"Gain {strength} Strength.\n");
            if (heal > 0) sb.Append($"Restore {heal} HP.\n");
            if (sanityAll > 0) sb.Append($"Reduce ALL heroes' Sanity by {sanityAll}.\n");
            if (sanityTop > 0) sb.Append($"Reduce the most stressed hero's Sanity by {sanityTop}.\n");
            if (energy > 0) sb.Append($"Gain {energy} Energy.\n");
            if (draw > 0) sb.Append($"Draw {draw} card{(draw > 1 ? "s" : "")}.\n");
            if (addCombo > 0) sb.Append($"Counts as {addCombo} Combo.\n");
            if (sanitySelf > 0) sb.Append($"<color=#FF8080>{HeroInfo.Name(owner)} gains {sanitySelf} Sanity.</color>\n");
            if (exhaust && sb.ToString().Trim() == "<color=#C0A0FF>Exhaust.</color>") sb.Append("Does nothing.\n");
            return sb.ToString().TrimEnd();
        }

        /// <summary>Khung lá bài mang màu của nhân vật sở hữu.</summary>
        public Color FrameColor => isDebuff ? new Color(0.25f, 0.1f, 0.3f) : OwnerColor;

        public string OwnerName => neutral ? "Neutral" : HeroInfo.Name(owner);
        public Color OwnerColor => neutral ? new Color(0.55f, 0.55f, 0.58f) : HeroInfo.Color(owner);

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

        // ── Epiphany: mỗi lá gốc có tối đa 5 biến thể, mỗi lần bừng tỉnh hiện ngẫu nhiên 3 ──
        static CardData Ep(string from, CardData c)
        {
            c.upgraded = true;
            c.baseTitle = from;
            return c;
        }

        static CardData Div(string from, CardData c)
        {
            c.divine = true;
            return Ep(from, c);
        }

        /// <summary>Tỉ lệ một lựa chọn Epiphany được thay bằng bản Divine.</summary>
        public const float DivineChance = 0.1f;
        /// <summary>Hồi phục khỏi INSANE: tỉ lệ Epiphany kèm theo chắc chắn có bản Divine (bot: chắc chắn thì Divine chiếm ~30%, quá phổ biến).</summary>
        public const float RecoveryDivineChance = 0.5f;

        /// <summary>Bản Divine của từng lá gốc, mỗi lá tối đa 1. Lá chưa có thì không bao giờ ra Divine.</summary>
        static readonly Dictionary<string, System.Func<CardData>> Divine = new Dictionary<string, System.Func<CardData>>
        {
            // ── Kael ──
            ["Slash"] = () => Div("Slash", new CardData { title = "Heaven's Edge", owner = Hero.Kael, cost = 0, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 8, comboMin = 1, comboHits = 1 }),
            ["Double Cut"] = () => Div("Double Cut", new CardData { title = "Thousand Cuts", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 2, hits = 2, perComboHits = 1, maxHits = 8 }),
            ["Heavy Blow"] = () => Div("Heavy Blow", new CardData { title = "Godslayer", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 10, perComboDamage = 5, retain = true }),
            ["Battle Cry"] = () => Div("Battle Cry", new CardData { title = "Avatar of War", owner = Hero.Kael, cost = 0, type = CardType.Power, target = TargetMode.None, strength = 4 }),
            // ── Brann ──
            ["Guard"] = () => Div("Guard", new CardData { title = "Aegis", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 12, retain = true }),
            ["Shield Bash"] = () => Div("Shield Bash", new CardData { title = "Titan Slam", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, blockDamage = true, hitAll = true }),
            ["Sweep"] = () => Div("Sweep", new CardData { title = "Tidal Sweep", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 5, hits = 2, hitAll = true, weak = 1 }),
            ["Fortify"] = () => Div("Fortify", new CardData { title = "Unbreakable", owner = Hero.Brann, cost = 2, type = CardType.Skill, target = TargetMode.None, block = 20, retain = true }),
            // ── Lyra ──
            ["Spark"] = () => Div("Spark", new CardData { title = "Storm Spark", owner = Hero.Lyra, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 3, hits = 3, hitAll = true }),
            ["Quick Study"] = () => Div("Quick Study", new CardData { title = "Omniscience", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, draw = 3, energy = 1 }),
            ["Focus Mind"] = () => Div("Focus Mind", new CardData { title = "Serenity", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, sanityAll = 20, sanityTop = 20 }),
            ["Mana Surge"] = () => Div("Mana Surge", new CardData { title = "Mana Font", owner = Hero.Lyra, cost = 0, type = CardType.Power, target = TargetMode.None, energy = 2, draw = 2 }),
            ["Mend"] = () => Div("Mend", new CardData { title = "Rebirth", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, heal = 10, sanityAll = 15 }),
        };

        static readonly Dictionary<string, System.Func<CardData>[]> Variants = new Dictionary<string, System.Func<CardData>[]>
        {
            ["Slash"] = new System.Func<CardData>[]
            {
                () => Ep("Slash", new CardData { title = "Quick Slash", owner = Hero.Kael, cost = 0, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4 }),
                () => Ep("Slash", new CardData { title = "Follow-up", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 5, comboMin = 1, comboHits = 1 }),
                () => Ep("Slash", new CardData { title = "Flowing Slash", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 6, comboMin = 2, comboDraw = 1 }),
                () => Ep("Slash", new CardData { title = "Keen Slash", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 9 }),
                () => Ep("Slash", new CardData { title = "Riposte", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 5, block = 4 }),
            },
            ["Double Cut"] = new System.Func<CardData>[]
            {
                () => Ep("Double Cut", new CardData { title = "Triple Cut", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, hits = 3 }),
                () => Ep("Double Cut", new CardData { title = "Rising Cut", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, hits = 2, perComboHits = 1, maxHits = 5 }),
                () => Ep("Double Cut", new CardData { title = "Cross Cut", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4, hits = 2, comboMin = 2, comboEnergy = 1 }),
                () => Ep("Double Cut", new CardData { title = "Twin Fangs", owner = Hero.Kael, cost = 0, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, hits = 2 }),
                () => Ep("Double Cut", new CardData { title = "Swift Cuts", owner = Hero.Kael, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, hits = 2, draw = 1 }),
            },
            ["Heavy Blow"] = new System.Func<CardData>[]
            {
                () => Ep("Heavy Blow", new CardData { title = "Finisher", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 8, perComboDamage = 4, retain = true }),
                () => Ep("Heavy Blow", new CardData { title = "Whirlwind", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.None, damage = 9, hitAll = true, comboMin = 2, comboHits = 1 }),
                () => Ep("Heavy Blow", new CardData { title = "Patient Strike", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 16, retain = true }),
                () => Ep("Heavy Blow", new CardData { title = "Executioner", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 17 }),
                () => Ep("Heavy Blow", new CardData { title = "Momentum Blow", owner = Hero.Kael, cost = 2, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 12, comboMin = 2, comboEnergy = 1 }),
            },
            ["Battle Cry"] = new System.Func<CardData>[]
            {
                () => Ep("Battle Cry", new CardData { title = "War Cry", owner = Hero.Kael, cost = 1, type = CardType.Power, target = TargetMode.None, strength = 3 }),
                () => Ep("Battle Cry", new CardData { title = "Battle Rhythm", owner = Hero.Kael, cost = 0, type = CardType.Skill, target = TargetMode.None, strength = 1, addCombo = 1 }),
                () => Ep("Battle Cry", new CardData { title = "Second Wind", owner = Hero.Kael, cost = 1, type = CardType.Power, target = TargetMode.None, strength = 2, draw = 2 }),
                () => Ep("Battle Cry", new CardData { title = "Iron Will", owner = Hero.Kael, cost = 1, type = CardType.Power, target = TargetMode.None, strength = 2, block = 6 }),
                () => Ep("Battle Cry", new CardData { title = "Rallying Shout", owner = Hero.Kael, cost = 1, type = CardType.Power, target = TargetMode.None, strength = 2, sanityAll = 10 }),
            },

            // ── Brann: Block thành sát thương, khống chế bằng Weak ──
            ["Guard"] = new System.Func<CardData>[]
            {
                () => Ep("Guard", new CardData { title = "Bulwark", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 8 }),
                () => Ep("Guard", new CardData { title = "Deterrent", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.SingleEnemy, block = 4, weak = 1 }),
                () => Ep("Guard", new CardData { title = "Steady Guard", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 4, draw = 1 }),
                () => Ep("Guard", new CardData { title = "Quick Guard", owner = Hero.Brann, cost = 0, type = CardType.Skill, target = TargetMode.None, block = 4 }),
                () => Ep("Guard", new CardData { title = "Calm Guard", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 5, sanityAll = 5 }),
            },
            ["Shield Bash"] = new System.Func<CardData>[]
            {
                () => Ep("Shield Bash", new CardData { title = "Body Slam", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, blockDamage = true }),
                () => Ep("Shield Bash", new CardData { title = "Crushing Bash", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4, block = 3, weak = 1 }),
                () => Ep("Shield Bash", new CardData { title = "Rallying Bash", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4, block = 4, addCombo = 1 }),
                () => Ep("Shield Bash", new CardData { title = "Heavy Bash", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 6, block = 6 }),
                () => Ep("Shield Bash", new CardData { title = "Shield Toss", owner = Hero.Brann, cost = 0, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, block = 3 }),
            },
            ["Sweep"] = new System.Func<CardData>[]
            {
                () => Ep("Sweep", new CardData { title = "Crippling Sweep", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 4, hitAll = true, weak = 1 }),
                () => Ep("Sweep", new CardData { title = "Wide Sweep", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 3, hits = 2, hitAll = true }),
                () => Ep("Sweep", new CardData { title = "Guarded Sweep", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 4, hitAll = true, block = 4 }),
                () => Ep("Sweep", new CardData { title = "Heavy Sweep", owner = Hero.Brann, cost = 2, type = CardType.Attack, target = TargetMode.None, damage = 9, hitAll = true }),
                () => Ep("Sweep", new CardData { title = "Momentum Sweep", owner = Hero.Brann, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 4, hitAll = true, comboMin = 2, comboHits = 1 }),
            },
            ["Fortify"] = new System.Func<CardData>[]
            {
                () => Ep("Fortify", new CardData { title = "Iron Fortress", owner = Hero.Brann, cost = 2, type = CardType.Skill, target = TargetMode.None, block = 16 }),
                () => Ep("Fortify", new CardData { title = "Entrench", owner = Hero.Brann, cost = 2, type = CardType.Skill, target = TargetMode.None, block = 12, retain = true }),
                () => Ep("Fortify", new CardData { title = "Counterweight", owner = Hero.Brann, cost = 2, type = CardType.Skill, target = TargetMode.None, block = 9, weak = 1, hitAll = true }),
                () => Ep("Fortify", new CardData { title = "Shield Wall", owner = Hero.Brann, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 9 }),
                () => Ep("Fortify", new CardData { title = "Sanctuary", owner = Hero.Brann, cost = 2, type = CardType.Skill, target = TargetMode.None, block = 10, sanityAll = 10 }),
            },

            // ── Lyra: quản lý Sanity, năng lượng/rút bài, nối Combo ──
            ["Spark"] = new System.Func<CardData>[]
            {
                () => Ep("Spark", new CardData { title = "Arc", owner = Hero.Lyra, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3, hits = 2 }),
                () => Ep("Spark", new CardData { title = "Chain Spark", owner = Hero.Lyra, cost = 1, type = CardType.Attack, target = TargetMode.None, damage = 3, hitAll = true }),
                () => Ep("Spark", new CardData { title = "Mind Spark", owner = Hero.Lyra, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 4, sanityAll = 5 }),
                () => Ep("Spark", new CardData { title = "Quick Spark", owner = Hero.Lyra, cost = 0, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 3 }),
                () => Ep("Spark", new CardData { title = "Bright Spark", owner = Hero.Lyra, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 7 }),
            },
            ["Quick Study"] = new System.Func<CardData>[]
            {
                () => Ep("Quick Study", new CardData { title = "Deep Study", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, draw = 3 }),
                () => Ep("Quick Study", new CardData { title = "Recall", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, draw = 2, comboMin = 2, comboEnergy = 1 }),
                () => Ep("Quick Study", new CardData { title = "Calm Study", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, draw = 1, sanityAll = 6 }),
                () => Ep("Quick Study", new CardData { title = "Prepared Study", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, draw = 2, retain = true }),
                () => Ep("Quick Study", new CardData { title = "Battle Study", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, draw = 1, addCombo = 1 }),
            },
            ["Focus Mind"] = new System.Func<CardData>[]
            {
                () => Ep("Focus Mind", new CardData { title = "Soothe", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, sanityTop = 30 }),
                () => Ep("Focus Mind", new CardData { title = "Steady Mind", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, sanityAll = 12, retain = true }),
                () => Ep("Focus Mind", new CardData { title = "Breathe", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, sanityAll = 8 }),
                () => Ep("Focus Mind", new CardData { title = "Mindful Guard", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, sanityAll = 10, block = 5 }),
                () => Ep("Focus Mind", new CardData { title = "Clarity", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, sanityAll = 10, draw = 1 }),
            },
            ["Mana Surge"] = new System.Func<CardData>[]
            {
                () => Ep("Mana Surge", new CardData { title = "Focused Surge", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, energy = 1, retain = true }),
                () => Ep("Mana Surge", new CardData { title = "Mana Burst", owner = Hero.Lyra, cost = 0, type = CardType.Power, target = TargetMode.None, energy = 2 }),
                () => Ep("Mana Surge", new CardData { title = "Mana Flow", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, energy = 1, comboMin = 1, comboDraw = 1 }),
                () => Ep("Mana Surge", new CardData { title = "Calm Surge", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, energy = 1, sanityAll = 5 }),
                () => Ep("Mana Surge", new CardData { title = "Overflow", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, energy = 2, draw = 1 }),
            },
            ["Mend"] = new System.Func<CardData>[]
            {
                () => Ep("Mend", new CardData { title = "Renew", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, heal = 4, sanityAll = 8 }),
                () => Ep("Mend", new CardData { title = "Greater Mend", owner = Hero.Lyra, cost = 2, type = CardType.Skill, target = TargetMode.None, heal = 11 }),
                () => Ep("Mend", new CardData { title = "Quick Mend", owner = Hero.Lyra, cost = 0, type = CardType.Skill, target = TargetMode.None, heal = 3 }),
                () => Ep("Mend", new CardData { title = "Shielding Mend", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, heal = 4, block = 4 }),
                () => Ep("Mend", new CardData { title = "Lasting Mend", owner = Hero.Lyra, cost = 1, type = CardType.Skill, target = TargetMode.None, heal = 5, retain = true }),
            },
        };

        public static bool CanAwaken(CardData c) => c != null && !c.upgraded && !c.isDebuff && Variants.ContainsKey(c.title);

        /// <summary>Lá đã bừng tỉnh, đổi sang biến thể khác được (Meditation).</summary>
        public static bool CanMeditate(CardData c) =>
            c != null && c.upgraded && !c.isDebuff && c.baseTitle != null && Variants.ContainsKey(c.baseTitle);

        /// <summary>Mọi biến thể thường của lá gốc, đúng thứ tự khai báo (không gồm Divine).</summary>
        public static List<CardData> AllVariants(string baseTitle) =>
            Variants.TryGetValue(baseTitle, out var makers) ? new List<System.Func<CardData>>(makers).ConvertAll(m => m()) : null;

        /// <summary>Tối đa 3 biến thể ngẫu nhiên để chọn; null nếu lá không bừng tỉnh được.
        /// divineChance: tỉ lệ lựa chọn cuối bị thay bằng bản Divine (nếu lá có).</summary>
        public static List<CardData> Epiphanies(CardData c, float divineChance = 0f) =>
            CanAwaken(c) ? Roll(c.title, null, divineChance) : null;

        /// <summary>Như Epiphanies nhưng cho lá đã bừng tỉnh: không gồm biến thể đang có.</summary>
        public static List<CardData> Meditations(CardData c, float divineChance = 0f) =>
            CanMeditate(c) ? Roll(c.baseTitle, c.title, divineChance) : null;

        static List<CardData> Roll(string baseTitle, string exclude, float divineChance)
        {
            var options = AllVariants(baseTitle);
            options.RemoveAll(v => v.title == exclude);
            while (options.Count > 3) options.RemoveAt(RunMap.GameRng.Range(0, options.Count)); // bỏ ngẫu nhiên, giữ thứ tự
            if (options.Count > 0 && divineChance > 0f && Divine.TryGetValue(baseTitle, out var make)
                && RunMap.GameRng.Value < divineChance)
            {
                var d = make();
                if (d.title != exclude) options[options.Count - 1] = d;
            }
            return options;
        }

        // ── Neutral: chỉ có ở Shop / Rương, không thuộc hero nào ──
        static CardData N(CardData c)
        {
            c.neutral = true;
            return c;
        }

        public static CardData TeamStrike() => N(new CardData
            { title = "Team Strike", rarity = CardRarity.Common, cost = 1, type = CardType.Attack, target = TargetMode.SingleEnemy, damage = 6, addCombo = 1 });
        public static CardData SmokeBomb() => N(new CardData
            { title = "Smoke Bomb", rarity = CardRarity.Common, cost = 1, type = CardType.Skill, target = TargetMode.None, weak = 1, hitAll = true, block = 3 });
        public static CardData Adrenaline() => N(new CardData   // Rare: bot chọn lá này quá nhiều khi còn là Common
            { title = "Adrenaline", rarity = CardRarity.Rare, cost = 0, type = CardType.Power, target = TargetMode.None, energy = 1, draw = 1 });
        public static CardData SecondBreath() => N(new CardData
            { title = "Second Breath", rarity = CardRarity.Uncommon, cost = 1, type = CardType.Skill, target = TargetMode.None, heal = 4, sanityAll = 6 });
        public static CardData Lantern() => N(new CardData
            { title = "Lantern", rarity = CardRarity.Uncommon, cost = 0, type = CardType.Skill, target = TargetMode.None, sanityTop = 15, retain = true });
        public static CardData Brace() => N(new CardData
            { title = "Brace", rarity = CardRarity.Common, cost = 1, type = CardType.Skill, target = TargetMode.None, block = 7, retain = true });

        /// <summary>Lá rác quái Sludge Leech nhét vào chồng bỏ bài; chỉ tồn tại trong trận, không vào bộ bài của run.</summary>
        public static CardData Brine() => N(new CardData
            { title = "Brine", cost = 1, type = CardType.Curse, target = TargetMode.None, exhaust = true });

        // ── Lá thưởng của từng hero (không có trong bộ khởi đầu) ──
        const CardRarity C = CardRarity.Common, U = CardRarity.Uncommon, R = CardRarity.Rare;
        static CardData K(CardRarity r, CardData c) { c.owner = Hero.Kael; c.rarity = r; return c; }
        static CardData B(CardRarity r, CardData c) { c.owner = Hero.Brann; c.rarity = r; return c; }
        static CardData L(CardRarity r, CardData c) { c.owner = Hero.Lyra; c.rarity = r; return c; }
        const CardType Atk = CardType.Attack, Skl = CardType.Skill, Pow = CardType.Power;
        const TargetMode One = TargetMode.SingleEnemy, NoT = TargetMode.None;

        public static readonly System.Func<CardData>[] HeroRewards =
        {
            // Kael: Combo / Strength / Bleed
            () => K(C, new CardData { title = "Lunge", cost = 1, type = Atk, target = One, damage = 7, vulnerable = 1 }),
            () => K(C, new CardData { title = "Gash", cost = 1, type = Atk, target = One, damage = 5, bleed = 4 }),
            () => K(C, new CardData { title = "Flurry Step", cost = 0, type = Atk, target = One, damage = 2, hits = 2 }),
            () => K(C, new CardData { title = "Parry", cost = 1, type = Skl, target = NoT, block = 6, addCombo = 1 }),
            () => K(U, new CardData { title = "Open Wounds", cost = 1, type = Atk, target = One, damage = 2, hits = 2, bleed = 3 }),
            () => K(U, new CardData { title = "Blade Dance", cost = 2, type = Atk, target = One, damage = 4, hits = 2, perComboHits = 1, maxHits = 6 }),
            () => K(U, new CardData { title = "Expose", cost = 1, type = Skl, target = One, vulnerable = 2, draw = 1 }),
            () => K(R, new CardData { title = "Hemorrhage", cost = 1, type = Skl, target = One, doubleBleed = true }),
            () => K(R, new CardData { title = "Sword Saint", cost = 2, type = Pow, target = NoT, strength = 3 }),
            // Brann: Block / Weak / Thorns
            () => B(C, new CardData { title = "Spiked Guard", cost = 1, type = Skl, target = NoT, block = 5, thorns = 2 }),
            () => B(C, new CardData { title = "Hold the Line", cost = 1, type = Skl, target = NoT, block = 7 }),
            () => B(C, new CardData { title = "Pin Down", cost = 1, type = Atk, target = One, damage = 6, weak = 1 }),
            () => B(C, new CardData { title = "Shoulder Check", cost = 0, type = Atk, target = One, damage = 3, block = 2 }),
            () => B(U, new CardData { title = "Bristle", cost = 1, type = Skl, target = NoT, thorns = 4, retain = true }),
            () => B(U, new CardData { title = "Shield Crash", cost = 2, type = Atk, target = One, blockDamage = true, vulnerable = 1 }),
            () => B(U, new CardData { title = "Taunt", cost = 1, type = Skl, target = NoT, block = 6, taunt = true }),
            () => B(R, new CardData { title = "Iron Skin", cost = 1, type = Pow, target = NoT, blockPerTurn = 3 }),
            () => B(R, new CardData { title = "Retribution", cost = 2, type = Skl, target = NoT, block = 12, thorns = 6 }),
            // Lyra: Sanity / Energy / Ward
            () => L(C, new CardData { title = "Hush", cost = 1, type = Skl, target = NoT, ward = 6 }),
            () => L(C, new CardData { title = "Arcane Lance", cost = 1, type = Atk, target = One, damage = 9 }),
            () => L(C, new CardData { title = "Insight", cost = 0, type = Skl, target = NoT, draw = 1, ward = 3 }),
            () => L(C, new CardData { title = "Frost Bolt", cost = 1, type = Atk, target = One, damage = 6, weak = 1 }),
            () => L(U, new CardData { title = "Clear Mind", cost = 1, type = Skl, target = NoT, sanityAll = 10, ward = 4 }),
            () => L(U, new CardData { title = "Arcane Storm", cost = 2, type = Atk, target = NoT, damage = 5, hits = 2, hitAll = true }),
            () => L(U, new CardData { title = "Overcharge", cost = 0, type = Skl, target = NoT, energy = 2, sanitySelf = 8 }),
            () => L(R, new CardData { title = "Sanctuary Sigil", cost = 1, type = Pow, target = NoT, wardPerTurn = 5 }),
            () => L(R, new CardData { title = "Mind over Matter", cost = 2, type = Skl, target = NoT, sanityAll = 25, draw = 2 }),
        };

        /// <summary>Kho thưởng (sau trận, Rương, Shop): lá hero mới + Neutral. Lá khởi đầu không có ở đây.</summary>
        public static readonly System.Func<CardData>[] RewardPool = BuildRewardPool();

        static System.Func<CardData>[] BuildRewardPool()
        {
            var pool = new List<System.Func<CardData>>(HeroRewards);
            pool.AddRange(new System.Func<CardData>[] { TeamStrike, SmokeBomb, Adrenaline, SecondBreath, Lantern, Brace });
            return pool.ToArray();
        }

        /// <summary>Tỉ trọng Common / Uncommon / Rare khi bốc lá thưởng.</summary>
        public static readonly int[] RarityWeight = { 60, 30, 10 };

        /// <summary>Bốc count lá thưởng khác nhau: chọn độ hiếm theo RarityWeight (chỉ độ hiếm còn lá), rồi chọn đều trong độ hiếm.</summary>
        public static List<CardData> PickRewards(int count)
        {
            var pool = new List<CardData>(System.Array.ConvertAll(RewardPool, m => m()));
            var result = new List<CardData>();
            while (result.Count < count && pool.Count > 0)
            {
                int total = 0;
                for (int r = 1; r <= 3; r++) if (pool.Exists(c => (int)c.rarity == r)) total += RarityWeight[r - 1];
                if (total <= 0) break;
                int roll = RunMap.GameRng.Range(0, total), rarity = 1;
                for (; rarity <= 3; rarity++)
                {
                    if (!pool.Exists(c => (int)c.rarity == rarity)) continue;
                    roll -= RarityWeight[rarity - 1];
                    if (roll < 0) break;
                }
                var tier = pool.FindAll(c => (int)c.rarity == rarity);
                var pick = tier[RunMap.GameRng.Range(0, tier.Count)];
                result.Add(pick);
                pool.Remove(pick);
            }
            return result;
        }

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

    /// <summary>Giải thích keyword cho tooltip khi rê chuột lên lá bài (trong trận và ở Shop/Rương/Rest).</summary>
    public static class Glossary
    {
        /// <summary>Giải thích từ khoá, dùng chung cho tooltip lá bài và tooltip trạng thái (quái, đội).</summary>
        public static readonly Dictionary<string, string> Keyword = new Dictionary<string, string>
        {
            ["Divine"] = "A rare, stronger Epiphany form.",
            ["Neutral"] = "Belongs to no hero: never turns into Dread, gets no gear bonus.",
            ["Exhaust"] = "Removed from this fight once played.",
            ["Vulnerable"] = "Takes 50% more damage from attacks. Wears off after it acts.",
            ["Bleed"] = "Loses HP equal to Bleed when it acts, then Bleed drops by 1.",
            ["Thorns"] = "Enemies that hit a hero take this much damage per hit. Resets at your next turn.",
            ["Ward"] = "Absorbs Sanity the heroes would gain. Resets at your next turn.",
            ["Taunt"] = "Every enemy attack this turn targets Brann.",
            ["Retain"] = "Stays in hand at end of turn.",
            ["Combo"] = "Attack cards the team has played this turn.",
            ["Block"] = "Absorbs damage until your next turn. Blocked damage adds no Sanity.",
            ["Strength"] = "Adds damage to every hit from all heroes for the rest of the fight.",
            ["Weak"] = "Weakened enemies deal 25% less damage. Wears off after they act.",
            ["Sanity"] = "Rises when a hero is hit. At 100 the hero goes INSANE and their cards become Dread.",
            ["Dread"] = "Play it to calm its owner. At 0 Sanity they recover with a free Ultimate. Holding it at end of turn costs HP.",
            ["Power"] = "Can be played once per fight.",
        };

        public static List<string> For(CardData c)
        {
            var l = new List<string>();
            void Add(bool on, string key) { if (on) l.Add($"<b>{key}</b>: {Keyword[key]}"); }
            Add(c.divine, "Divine");
            Add(c.neutral && !c.exhaust, "Neutral");
            Add(c.exhaust, "Exhaust");
            Add(c.vulnerable > 0, "Vulnerable");
            Add(c.bleed > 0 || c.doubleBleed, "Bleed");
            Add(c.thorns > 0, "Thorns");
            Add(c.ward > 0 || c.wardPerTurn > 0, "Ward");
            Add(c.taunt, "Taunt");
            Add(c.retain, "Retain");
            Add(c.comboMin > 0 || c.perComboDamage > 0 || c.perComboHits > 0 || c.addCombo > 0, "Combo");
            Add(c.block > 0 || c.blockDamage, "Block");
            Add(c.strength > 0, "Strength");
            Add(c.weak > 0, "Weak");
            Add(c.sanityAll > 0 || c.sanityTop > 0 || c.sanitySelf > 0 || c.isDebuff, "Sanity");
            Add(c.isDebuff, "Dread");
            Add(c.type == CardType.Power && !c.isDebuff, "Power");
            return l;
        }
    }
}
