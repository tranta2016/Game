using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using RunMap;
using GameAudio;

namespace Combat
{
    /// <summary>
    /// Điều khiển cả trận đấu bài: tổ đội 3 người (máu chung, sanity riêng), bộ bài chung,
    /// lượt chơi, năng lượng, kéo thả bài, Ultimate riêng từng người và giao diện.
    /// Chỉ cần gắn script này vào một GameObject trống trong scene là chạy.
    /// </summary>
    public class CombatManager : MonoBehaviour
    {
        internal enum State { PlayerTurn, Busy, EnemyTurn, Over }

        [Header("Đội")]
        [SerializeField] int partyMaxHp = 80;
        [SerializeField] int maxEnergy = 3;
        [SerializeField] int cardsPerTurn = 5;
        [SerializeField] int maxHandSize = 10;
        [Tooltip("Sprite cho Kael, Brann, Lyra. Để trống = hình tròn tạm.")]
        [SerializeField] Sprite[] heroSprites = new Sprite[3];
        [Tooltip("Sprite khi INSANE (hết Sanity), theo thứ tự Kael, Brann, Lyra. Để trống = giữ hình thường.")]
        [SerializeField] Sprite[] heroPanicSprites = new Sprite[3];
        [Tooltip("Sprite khi tung Ultimate, theo thứ tự Kael, Brann, Lyra. Để trống = giữ hình thường.")]
        [SerializeField] Sprite[] heroUltSprites = new Sprite[3];

        [Header("Sanity")]
        [SerializeField] float maxSanity = 100f;
        [SerializeField] float sanityPerUnblocked = 4.5f;   // mỗi điểm sát thương lọt qua Block; bị Block chặn thì không tăng
        [SerializeField] float dreadRelief = 30f;           // lá Dread giảm 30% của sanity tối đa
        [SerializeField] int dreadHoldPenalty = 2;          // mất máu cho mỗi lá Dread giữ cuối lượt

        [Header("Quái")]
        [SerializeField] Sprite enemySpriteA;
        [SerializeField] Sprite enemySpriteB;
        [Tooltip("Để trống = dùng enemySpriteA")]
        [SerializeField] Sprite bossSprite;
        [Tooltip("Biome dùng khi mở thẳng scene Combat để test (không có run). Trong run, biome do RunState chọn.")]
        [SerializeField] Biome testBiome = Biome.Underdocks;
        [SerializeField] float weakMultiplier = 0.75f;
        [SerializeField] float floorScaling = 0.15f;   // +15% HP/sát thương mỗi tầng. Bot (sau phần A): 0.16 → thắng 24%; mục tiêu ~35% cho người mới
        [SerializeField] float bossMultiplier = 1.5f;   // HP Boss. Bot: 1.4 (Elite ×1.27) → tổng thắng 42%, Boss thua 40%
        [Tooltip("HP và sát thương của Elite (bot: 1.0 → thua 6%/mất 12% máu, 1.25 → 26%/29%, 1.2 (Bosun nhẹ hơn) → 10%/18%; mục tiêu ~15% / ~25%)")]
        [SerializeField] float eliteMultiplier = 1.24f;   // 1.27 → Elite thua 19%, mất 25% máu (hơi gắt)

        [Header("Ultimate (thanh chung)")]
        [SerializeField] float ultMax = 5f;
        [SerializeField] float ultPerTurn = 1f;
        [SerializeField] float ultPerCard = 0.25f;
        [SerializeField] float ultPerKill = 1f;
        [Tooltip("Cost Ultimate của Kael, Brann, Lyra")]
        [SerializeField] float[] ultCosts = { 5f, 4f, 3f };

        [Header("Ultimate Kael")]
        [SerializeField] int kaelHits = 5;
        [SerializeField] int kaelDamagePerHit = 5;   // + Strength

        [Header("Ultimate Brann")]
        [SerializeField] int brannBlock = 20;
        [SerializeField] int brannWeakTurns = 2;

        [Header("Ultimate Lyra")]
        [SerializeField] int lyraHeal = 12;
        [SerializeField] float lyraSanityRelief = 40f;

        [Header("Bố cục")]
        [SerializeField] float handY = -4.1f;

        [Header("Epiphany")]
        [Tooltip("Tỉ lệ lá vừa đánh bừng tỉnh (chọn 1 trong 3 biến thể). Hồi phục khỏi INSANE thì chắc chắn bừng tỉnh 1 lá.")]
        [SerializeField, Range(0, 1)] internal float epiphanyChance = 0.05f;

        [Header("Đồ rơi sau trận")]
        [SerializeField, Range(0, 1)] float gearDropChance = 0.15f;
        [SerializeField, Range(0, 1)] float eliteGearDropChance = 1f;
        [Tooltip("Tỉ trọng Common / Rare / Epic")]
        [SerializeField] int[] gearDropTiers = { 50, 38, 12 };   // 70/25/5 cũ: item hiệu ứng hầu như không rơi
        [SerializeField] int[] eliteGearDropTiers = { 10, 60, 30 };

        [Header("Run")]
        [SerializeField] string mapScene = "Map";
        [SerializeField] int goldMin = 12;   // bot: 15–25 → dư ~277 Gold cuối run
        [SerializeField] int goldMax = 20;
        [SerializeField] float playLineY = -1.6f;  // kéo bài không cần mục tiêu lên trên vạch này để đánh

        internal State state = State.Busy;
        Camera cam;

        internal Party party;
        internal HeroUnit[] heroes;
        internal readonly List<Enemy> enemies = new List<Enemy>();
        CardData[] dreadCards;

        internal readonly List<CardData> drawPile = new List<CardData>();
        internal readonly List<CardData> discardPile = new List<CardData>();
        internal readonly List<CardObject> hand = new List<CardObject>();
        internal int energy;
        internal bool lootOpen;  // panel thưởng sau trận (chọn lá, đồ rơi) đang mở: chưa cho click về map
        internal int combo;  // số lá Attack đã đánh trong lượt (cả đội)
        int turn;
        readonly Dictionary<CardData, int> deckIndex = new Dictionary<CardData, int>(); // lá trong trận → vị trí trong RunState.Deck
        readonly List<CardData> pendingEpiphany = new List<CardData>();
        readonly HashSet<CardData> divineEpiphany = new HashSet<CardData>(); // lá đang chờ bừng tỉnh chắc chắn có Divine
        /// <summary>Bot tự chơi (Editor/AutoPlayBot) gán để chọn biến thể Epiphany thay cho click chuột; null = người chơi chọn.</summary>
        internal static System.Func<List<CardData>, CardData> AutoEpiphany;
        internal float ultPoints;

        // Tooltip keyword cạnh lá đang rê chuột + khung gợi ý hướng dẫn (GameUI.Hints)
        SpriteRenderer tipBg, hintBg;
        TextMeshPro tipText, hintText;
        CardObject tipFor;
        CardData tipData;
        string hintShown;
        const float TipW = 3.3f;

        // Kéo thả
        CardObject hovered, dragging;
        Enemy aimedEnemy;
        readonly List<SpriteRenderer> arrowDots = new List<SpriteRenderer>();
        SpriteRenderer arrowHead;

        // Giao diện
        TextMeshPro energyText, comboText, drawText, discardText, bannerText, endTurnText;
        // Sprite UI (Resources/UI/Combat). null = dùng hình khối cũ
        SpriteRenderer bannerBg;
        static readonly Vector2 BannerBox = new Vector2(9f, 1.7f);
        static readonly Vector2 PileBox = new Vector2(1.25f, 1.25f);
        /// <summary>Trận xong: về bản đồ (người chơi bấm, hoặc bot demo). Thua / hạ Boss thì bản đồ tự sinh run mới.</summary>
        internal void LeaveCombat() => SceneManager.LoadScene(mapScene);

        static bool OverPile(Vector3 mp, Vector3 pile) =>
            Mathf.Abs(mp.x - pile.x) <= PileBox.x / 2f && Mathf.Abs(mp.y - pile.y) <= PileBox.y / 2f;
        SpriteRenderer endTurnBg;
        Collider2D endTurnHitbox;
        GameObject overlay;
        TextMeshPro overlayText;
        // Nhân vật và quái đứng trên mép trước sàn đá của ảnh nền
        const float FloorY = -2.5f, UnitScale = 1.5f;
        const float AttackSfxVolume = 0.4f;   // tiếng đòn đánh của hero (thud) khá to, chỉnh tại đây
        static readonly Vector2 HeroSize = new Vector2(1.4f, 1.9f) * UnitScale;
        Vector3 energyPos = new Vector3(-8.75f, -1.5f, 0);      // ngay dưới chồng rút (đáy số đếm ~-0.95), trên cột Ultimate (đỉnh ~-2.05)
        Vector3 drawPilePos = new Vector3(-8.75f, -0.3f, 0);    // mép trái, ngang giữa (lùi vào để không bị cắt mép)
        Vector3 discardPilePos = new Vector3(8.75f, -0.3f, 0);  // mép phải, ngang giữa

        // Thanh Ultimate + 3 nút
        readonly List<SpriteRenderer> ultFills = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> ultSlots = new List<SpriteRenderer>();
        const float UltSegH = 0.55f, UltSegW = 0.42f, UltGap = 0.08f;
        Rect ultGauge;   // khung thanh Ultimate (toạ độ world) để hiện tooltip
        readonly SpriteRenderer[] ultButtons = new SpriteRenderer[HeroInfo.Count];
        readonly SpriteRenderer[] ultFaces = new SpriteRenderer[HeroInfo.Count];
        readonly BoxCollider2D[] ultHitboxes = new BoxCollider2D[HeroInfo.Count];
        readonly TextMeshPro[] ultTexts = new TextMeshPro[HeroInfo.Count];

        void Start()
        {
            cam = Camera.main;
            Music.Play(Music.Combat);
            GameUI.EquipmentScreen.Spawn();
            GameUI.DeckScreen.Spawn();
            GameUI.RunHud.SpawnCombat();   // nút Pause cạnh nút Deck
            GameUI.Hints.ClearQueue();
            dreadCards = new CardData[HeroInfo.Count];
            for (int i = 0; i < HeroInfo.Count; i++)
                dreadCards[i] = CardLibrary.Dread((Hero)i, dreadRelief, dreadHoldPenalty);

            BuildBoard();
            BuildHud();
            BuildArrow();

            if (RunState.Deck != null)
            {
                for (int i = 0; i < RunState.Deck.Count; i++)
                {
                    var c = RunState.Deck[i].Clone();
                    deckIndex[c] = i;
                    drawPile.Add(c);
                }
            }
            else drawPile.AddRange(CardLibrary.TeamDeck());
            Shuffle(drawPile);

            StartCoroutine(StartPlayerTurn());
        }

        // ───────────────────────── Dựng bàn ─────────────────────────

        void BuildBoard()
        {
            // Hàng ngang giữa bên trái, từ trái sang phải: Lyra – Brann – Kael (Kael gần quái nhất)
            Vector3[] heroPos =
            {
                // y = sàn - nửa chiều cao (chân đặt ở đáy khung); Brann lùi xuống chút cho có chiều sâu
                new Vector3(-2.8f, FloorY + HeroSize.y / 2f, 0),          // Kael
                new Vector3(-4.8f, FloorY + HeroSize.y / 2f - 0.15f, 0),  // Brann
                new Vector3(-6.75f, FloorY + HeroSize.y / 2f, 0),          // Lyra
            };
            // Ô chân dung dưới thanh máu chung, cùng thứ tự Lyra – Brann – Kael
            Vector3[] portraitPos =
            {
                new Vector3(-2.45f, 4.3f, 0),   // Kael
                new Vector3(-5.05f, 4.3f, 0),   // Brann
                new Vector3(-7.65f, 4.3f, 0),   // Lyra
            };

            // Thanh máu chung dài trên cùng góc trái
            var partyGo = new GameObject("Party");
            partyGo.transform.position = new Vector3(-5.2f, 5.0f, 0);
            party = partyGo.AddComponent<Party>();
            party.Build(partyMaxHp + RunState.TotalGearHp(), 7.4f);
            if (RunState.PartyHp > 0) // máu còn lại từ trận trước trong run
            {
                party.hp = Mathf.Min(RunState.PartyHp, party.maxHp);
                party.Refresh();
            }

            heroes = new HeroUnit[HeroInfo.Count];
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                var go = new GameObject(HeroInfo.Name((Hero)i));
                go.transform.position = heroPos[i];
                var h = go.AddComponent<HeroUnit>();
                Sprite sp = heroSprites != null && i < heroSprites.Length ? heroSprites[i] : null;
                h.Build((Hero)i, sp, HeroSize, maxSanity, portraitPos[i], UnitScale);
                if (heroPanicSprites != null && i < heroPanicSprites.Length) h.SetPanicSprite(heroPanicSprites[i]);
                if (heroUltSprites != null && i < heroUltSprites.Length) h.SetUltSprite(heroUltSprites[i]);
                if (RunState.Sanity != null) // Sanity / INSANE mang từ trận trước trong run
                {
                    h.sanity = RunState.Sanity[i] * maxSanity;
                    h.insane = RunState.Insane[i];
                    h.Refresh();
                }
                heroes[i] = h;
                party.heroes[i] = h;
            }

            var type = RunState.Current?.type ?? NodeType.Combat;
            // +15% HP & sát thương mỗi tầng, tính trên thang 9 tầng của map cũ (boss ×2.35).
            // Map Act 1 giờ dài 17 tầng nên quy đổi theo tiến độ trong Act để boss vẫn mạnh như cũ.
            int floor = RunState.Current?.floor ?? 0;
            int bossFloor = RunState.Map != null ? RunState.Map.floors.Count - 1 : 9;
            float m = 1f + floorScaling * 9f * floor / Mathf.Max(1, bossFloor);
            // Bốc một trận theo biome của run (EnemyRoster). 3 hàng phòng đầu Act chỉ gặp trận dễ.
            var biome = RunState.Active ? RunState.Biome : testBiome;
            bool weakFight = RunState.Current != null && RunState.Map != null &&
                             RunState.Current.floor - RunState.Map.FirstRoomFloor < EnemyRoster.WeakRows;
            string[] group = EnemyRoster.Pick(biome, type, weakFight);
            var bg = EnemyRoster.Background(biome, type, group) ?? GameArt.ArtLibrary.CombatBackground;
            // Neo vào giữa party (Brann) trên mặt sàn để chân nhân vật đứng đúng chỗ sàn vẽ trong ảnh
            ShapeFactory.MakeBackground(cam, bg, EnemyRoster.FloorAnchor(bg), new Vector2(heroPos[1].x, FloorY));
            float[] xs = EnemyRoster.Slots(group.Length);
            // Cụm HUD trên đầu mỗi quái không được rộng hơn khoảng cách tới quái bên cạnh (chừa 0.25 khe hở)
            float hudWidth = xs.Length > 1 ? xs[1] - xs[0] - 0.25f : float.MaxValue;
            for (int i = 0; i < group.Length; i++)
            {
                var d = EnemyRoster.Defs[group[i]];
                bool elite = type == NodeType.Elite;
                float hpMul = type == NodeType.Boss ? m * bossMultiplier : elite ? m * eliteMultiplier : m;
                float atkMul = elite ? m * eliteMultiplier : m;
                var e = SpawnEnemy(d.name, Mathf.RoundToInt(d.hp * hpMul), d.color, EnemySprite(d),
                    new Vector3(xs[i], 0, 0), Scaled(atkMul, d.pattern), d.size, hudWidth, d.breathe);
                if (d.phase2 != null) e.phase2 = Scaled(atkMul, d.phase2);
                e.lure = d.lure;
                if (d.sway > 0f) e.Sway(d.sway);
                enemies.Add(e);
            }
        }

        /// <summary>Ảnh riêng trong Resources/Enemies/; chưa có thì dùng ô sprite A/B/Boss gán trong Inspector.</summary>
        Sprite EnemySprite(EnemyDef d)
        {
            var s = EnemyRoster.LoadSprite(d);
            if (s != null) return s;
            return d.fallback switch
            {
                SpriteSlot.B => enemySpriteB,
                SpriteSlot.Boss => bossSprite != null ? bossSprite : enemySpriteA,
                _ => enemySpriteA,
            };
        }

        /// <summary>Nhân sát thương/Block theo tầng; Buff giữ nguyên vì Strength đã cộng dồn mỗi lần.</summary>
        static List<Intent> Scaled(float m, params Intent[] intents)
        {
            var list = new List<Intent>(intents);
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                // chỉ nhân sát thương / giáp / Sanity; Buff, số lá Brine, số lượt Weak giữ nguyên
                if (it.type == IntentType.Attack || it.type == IntentType.Defend || it.type == IntentType.Scream)
                    it.value = Mathf.RoundToInt(it.value * m);
                list[i] = it;
            }
            return list;
        }

        /// <summary>Block/Heal là chỉ số chung của đội nên hiệu ứng hiện trên cả 3 người.</summary>
        void PartyFx(System.Action<Vector3> fx)
        {
            foreach (var h in heroes) fx(h.transform.position);
        }

        Enemy SpawnEnemy(string name, int hp, Color color, Sprite sprite, Vector3 pos, List<Intent> pattern, Vector2? size = null,
            float hudWidth = float.MaxValue, float breathe = 0.05f)
        {
            var s = (size ?? new Vector2(2f, 1.7f)) * UnitScale;
            var go = new GameObject(name);
            go.transform.position = new Vector3(pos.x, FloorY + s.y / 2f, 0); // đáy thân chạm sàn
            var e = go.AddComponent<Enemy>();
            e.weakMultiplier = weakMultiplier;
            e.Setup(name, hp, color, sprite, s, pattern, hudWidth, breathe);
            return e;
        }

        void BuildHud()
        {
            var hud = new GameObject("HUD").transform;

            // Năng lượng: viên orb ngay dưới chồng rút, trên cột Ultimate
            energyText = ShapeFactory.MakeText(hud, "EnergyText", "", 4.4f, Color.white,
                energyPos, 90, new Vector2(1.6f, 0.9f), FontStyles.Bold);
            // Có ảnh energy_orb (Resources/UI/Combat): số nâu đen trên orb vàng như số Energy trên lá bài
            // (viền chữ TMP world-space không hiện nên chữ trắng chìm vào nền vàng); không có ảnh thì giữ chữ trắng
            var orb = CombatArt.Get("energy_orb");
            if (orb != null)
            {
                ShapeFactory.MakeSprite(hud, "EnergyOrb", orb, Color.white, CombatArt.Fit(orb, new Vector2(1.1f, 1.1f)), energyPos, 89);
                energyText.color = new Color(0.14f, 0.06f, 0.02f);
            }

            // Chồng bài rút / bỏ
            bool pileArt = CombatArt.Get("pile_draw") != null;
            CombatArt.Make(hud, "DrawPile", "pile_draw", ShapeFactory.Plate, GameUI.DungeonTheme.StoneWarm,
                pileArt ? PileBox : new Vector2(0.85f, 1.1f), drawPilePos, 50);
            drawText = ShapeFactory.MakeText(hud, "DrawText", "", 3.2f, Color.white,
                pileArt ? drawPilePos + new Vector3(0.45f, -0.45f, 0) : drawPilePos, 51, new Vector2(1f, 1f), FontStyles.Bold);
            drawText.outlineWidth = 0.25f;
            drawText.outlineColor = Color.black;
            ShapeFactory.MakeText(hud, "DrawLabel", "Draw", 2f, Color.white,
                drawPilePos + Vector3.up * 0.8f, 51, new Vector2(1.5f, 0.4f));

            CombatArt.Make(hud, "DiscardPile", "pile_discard", ShapeFactory.Plate, new Color(0.36f, 0.2f, 0.16f),
                pileArt ? PileBox : new Vector2(0.85f, 1.1f), discardPilePos, 50);
            discardText = ShapeFactory.MakeText(hud, "DiscardText", "", 3.2f, Color.white,
                pileArt ? discardPilePos + new Vector3(-0.45f, -0.45f, 0) : discardPilePos, 51, new Vector2(1f, 1f), FontStyles.Bold);
            discardText.outlineWidth = 0.25f;
            discardText.outlineColor = Color.black;
            ShapeFactory.MakeText(hud, "DiscardLabel", "Discard", 2f, Color.white,
                discardPilePos + Vector3.up * 0.8f, 51, new Vector2(1.5f, 0.4f));

            comboText = ShapeFactory.MakeText(hud, "ComboText", "", 3f, new Color(1f, 0.6f, 0.3f),
                discardPilePos + Vector3.down * 1.5f, 51, new Vector2(2f, 0.6f), FontStyles.Bold);
            comboText.outlineWidth = 0.25f;
            comboText.outlineColor = Color.black;

            // Nút kết thúc lượt
            // Nút tròn lớn góc dưới phải
            var btnPos = new Vector3(8.35f, -4.25f, 0);
            bool endArt = CombatArt.Get("end_turn") != null;   // ảnh đã có sẵn vành đồng
            if (!endArt)
                ShapeFactory.MakeSprite(hud, "EndTurnRing", ShapeFactory.Circle, GameUI.DungeonTheme.Bronze,
                    new Vector2(1.75f, 1.75f), btnPos, 49);
            endTurnBg = CombatArt.Make(hud, "EndTurnButton", "end_turn", ShapeFactory.Circle, GameUI.DungeonTheme.Ember,
                Vector2.one * (endArt ? 1.75f : 1.6f), btnPos, 50);
            endTurnHitbox = endTurnBg.gameObject.AddComponent<CircleCollider2D>();
            endTurnText = ShapeFactory.MakeText(hud, "EndTurnText", "END", 4f, Color.white,
                btnPos, 51, new Vector2(1.6f, 0.8f), FontStyles.Bold);

            BuildUltimateBar(hud);

            tipBg = ShapeFactory.MakeSprite(hud, "TipBg", ShapeFactory.Plate, new Color(0.08f, 0.07f, 0.07f, 0.95f),
                new Vector2(TipW, 1f), Vector3.zero, 250);
            tipText = ShapeFactory.MakeText(tipBg.transform, "TipText", "", 1.9f, Color.white, Vector3.zero, 251,
                new Vector2(TipW - 0.3f, 1f));
            tipText.alignment = TextAlignmentOptions.TopLeft;
            CombatArt.Reskin(tipBg, "tooltip_box");
            tipBg.gameObject.SetActive(false);

            // Góc trên phải: chân dung đội ở trên trái, banner lượt ở giữa (banner vẽ đè lên khi hiện)
            hintBg = ShapeFactory.MakeSprite(hud, "HintBg", ShapeFactory.Plate, new Color(0.1f, 0.08f, 0.06f, 0.96f),
                new Vector2(8.4f, 1.5f), new Vector3(4.3f, 4.1f, 0), 260);
            hintText = ShapeFactory.MakeText(hintBg.transform, "HintText", "", 2.1f, Color.white, Vector3.zero, 261,
                new Vector2(8f, 1.35f));
            hintText.enableAutoSizing = true;
            hintText.fontSizeMin = 1.3f;
            hintText.fontSizeMax = 2.1f;
            CombatArt.Reskin(hintBg, "tooltip_box");
            hintBg.gameObject.SetActive(false);

            bannerText = ShapeFactory.MakeText(hud, "Banner", "", 7f, Color.white,
                new Vector3(0, 3.6f, 0), 300, new Vector2(14, 1.5f), FontStyles.Bold);
            bannerText.outlineWidth = 0.2f;
            bannerText.outlineColor = Color.black;
            var bannerSprite = CombatArt.Get("banner_player");
            if (bannerSprite != null)
            {
                bannerBg = ShapeFactory.MakeSprite(hud, "BannerBg", bannerSprite, new Color(1, 1, 1, 0),
                    CombatArt.Fit(bannerSprite, BannerBox), new Vector3(0, 3.6f, 0), 299);
                bannerText.fontSize = 5.5f;
            }

            // Màn hình thắng / thua
            overlay = new GameObject("Overlay");
            overlay.transform.SetParent(hud, false);
            ShapeFactory.MakeSprite(overlay.transform, "Dim", ShapeFactory.Square, new Color(0.03f, 0.02f, 0.02f, 0.82f),
                new Vector2(40, 20), Vector3.zero, 400);
            overlayText = ShapeFactory.MakeText(overlay.transform, "Text", "", 9f, Color.white,
                Vector3.zero, 401, new Vector2(16, 4), FontStyles.Bold);
            overlay.SetActive(false);
        }

        /// <summary>Thanh dọc 5 ô sát mép trái, 3 nút Ultimate xếp dọc ngay bên phải thanh.</summary>
        void BuildUltimateBar(Transform hud)
        {
            var root = new GameObject("UltimateBar").transform;
            root.SetParent(hud, false);

            int segments = Mathf.Max(1, Mathf.RoundToInt(ultMax));
            float x = -9.22f;
            float bottom = -5.2f;
            float totalH = segments * UltSegH + (segments - 1) * UltGap;

            ShapeFactory.MakeSprite(root, "Frame", ShapeFactory.Plate, GameUI.DungeonTheme.StoneDark,
                new Vector2(UltSegW + 0.16f, totalH + 0.16f), new Vector3(x, bottom + totalH / 2f, 0), 50);
            ultGauge = new Rect(x - UltSegW / 2f - 0.08f, bottom - 0.08f, UltSegW + 0.16f, totalH + 0.16f);

            for (int i = 0; i < segments; i++)
            {
                float cy = bottom + UltSegH / 2f + i * (UltSegH + UltGap);
                ultSlots.Add(ShapeFactory.MakeSprite(root, $"Slot{i}", ShapeFactory.Square, new Color(0.14f, 0.12f, 0.11f),
                    new Vector2(UltSegW, UltSegH), new Vector3(x, cy, 0), 51));
                ultFills.Add(ShapeFactory.MakeSprite(root, $"Fill{i}", ShapeFactory.Square, GameUI.DungeonTheme.Ember,
                    new Vector2(UltSegW, UltSegH), new Vector3(x, cy, 0), 52));
            }

            // 3 nút chân dung: Kael trên cùng, Brann giữa, Lyra dưới
            float btnH = (totalH - 2 * 0.12f) / 3f;
            float btnX = -8.2f, inner = btnH - 0.1f;
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                var hero = (Hero)i;
                float cy = bottom + totalH - btnH / 2f - i * (btnH + 0.12f);
                ultButtons[i] = ShapeFactory.MakeSprite(root, $"Ult_{hero}", ShapeFactory.Plate, Color.gray,
                    new Vector2(btnH, btnH), new Vector3(btnX, cy, 0), 50);
                ultHitboxes[i] = ultButtons[i].gameObject.AddComponent<BoxCollider2D>();
                ultHitboxes[i].size = ultButtons[i].size;
                var frame = ultButtons[i].transform;   // con của khung để nhấp nháy cùng khung

                var portrait = GameArt.ArtLibrary.Portrait(hero);
                ultFaces[i] = ShapeFactory.MakeSprite(frame, "Face", portrait != null ? portrait : ShapeFactory.Circle,
                    portrait != null ? Color.white : HeroInfo.Color(hero), new Vector2(inner, inner), Vector3.zero, 51);
                if (portrait != null)
                {
                    Vector2 n = portrait.bounds.size;   // co đều cho vừa ô, không kéo méo
                    ultFaces[i].transform.localScale = Vector3.one * (inner / Mathf.Max(n.x, n.y));
                }

                var badgePos = new Vector3(0, -inner / 2f + 0.12f, 0);
                ShapeFactory.MakeSprite(frame, "Badge", ShapeFactory.Plate, new Color(0.06f, 0.05f, 0.05f, 0.9f),
                    new Vector2(inner, 0.24f), badgePos, 53);
                ultTexts[i] = ShapeFactory.MakeText(frame, "BadgeText", "", 1.6f, Color.white,
                    badgePos, 54, new Vector2(inner, 0.24f), FontStyles.Bold);
            }
            RefreshUltBar();   // có chi phí + phủ xám ngay trong lúc hiện banner "Battle Start"
        }

        void BuildArrow()
        {
            var root = new GameObject("TargetArrow").transform;
            for (int i = 0; i < 14; i++)
            {
                var dotSprite = CombatArt.Get("arrow_dot");
                var dot = dotSprite != null
                    ? ShapeFactory.MakeSprite(root, "Dot", dotSprite, Color.white, Vector2.one * 0.26f, Vector3.zero, 250)
                    : ShapeFactory.MakeSprite(root, "Dot", ShapeFactory.Circle, new Color(1f, 0.9f, 0.4f),
                        Vector2.one * 0.22f, Vector3.zero, 250);
                dot.enabled = false;
                arrowDots.Add(dot);
            }
            arrowHead = CombatArt.Make(root, "Head", "arrow_head", ShapeFactory.Triangle, new Color(1f, 0.85f, 0.3f),
                new Vector2(0.7f, 0.7f), Vector3.zero, 251);
            arrowHead.enabled = false;
        }

        // ───────────────────────── Lượt chơi ─────────────────────────

        IEnumerator StartPlayerTurn()
        {
            state = State.Busy;
            turn++;
            StartTurnItemFx();
            StartTurnStatuses();
            energy = maxEnergy;
            combo = 0;
            Sfx.Play(Sfx.TurnPlayer);
            yield return ShowBanner(turn == 1 ? "Battle Start" : "Your Turn");
            AddUlt(ultPerTurn); // +1 mỗi lượt, kể cả lượt đầu
            yield return DrawTurnHand();
            state = State.PlayerTurn;
            RefreshUi();
            if (turn == 1)
            {
                GameUI.Hints.Request("play", "Drag a card upward to play it. Attacks must be dropped on an enemy. " +
                    "The number in the corner is its Energy cost - you get 3 Energy each turn.");
                GameUI.Hints.Request("intent", "The icon above each enemy shows what it will do on its turn. Plan your Block around it.");
                GameUI.Hints.Request("endturn", "Press END when you're done. Cards left in hand are discarded, " +
                    "and Block resets at the start of your next turn.");
            }
        }

        internal void EndPlayerTurn()
        {
            if (state != State.PlayerTurn) return;
            StartCoroutine(EnemyTurn());
        }

        IEnumerator EnemyTurn()
        {
            state = State.EnemyTurn;
            ClearHover();
            RefreshUi();

            // Phạt lá Dread còn trên tay
            int dreadHeld = hand.FindAll(c => c.Shown.isDebuff).Count;
            if (dreadHeld > 0)
            {
                party.LoseHp(dreadHeld * dreadHoldPenalty, $"Dread x{dreadHeld}");
                yield return new WaitForSeconds(0.5f);
                if (party.IsDead)
                {
                    yield return GameOver(false);
                    yield break;
                }
            }

            EndTurnItemFx();
            if (party.weak > 0) { party.weak--; party.Refresh(); } // Weak của đội hết sau lượt người chơi bị ảnh hưởng

            // Bỏ hết bài trên tay, trừ lá Retain
            foreach (var c in hand.ToArray())
            {
                if (c.Shown.retain) continue;
                yield return DiscardCard(c, false);
                yield return new WaitForSeconds(0.05f);
            }

            Sfx.Play(Sfx.TurnEnemy);
            yield return ShowBanner("Enemy Turn");

            foreach (var e in enemies)
            {
                if (e.IsDead) continue;
                e.ClearBlock();
                if (e.bleed > 0)
                {
                    e.LoseHp(e.bleed, "Bleed");
                    e.bleed--;
                    e.Refresh();
                    yield return new WaitForSeconds(0.25f);
                }
                if (!e.IsDead)
                {
                    yield return EnemyAct(e);
                    e.TickWeak();
                }
                HandleDeaths(true);   // chết vì Bleed / Thorns
                yield return new WaitForSeconds(0.25f);
                if (party.IsDead)
                {
                    yield return GameOver(false);
                    yield break;
                }
                if (enemies.TrueForAll(x => x.IsDead))
                {
                    yield return new WaitForSeconds(0.3f);
                    yield return ResolveEpiphanies();
                    yield return GameOver(true);
                    yield break;
                }
            }

            foreach (var e in enemies)
                if (!e.IsDead) e.RollIntent();

            // Hồi phục giữa lượt quái (Lantern Keeper, Warden's Plate) cũng được chọn Epiphany ngay, không chờ lá kế tiếp
            yield return ResolveEpiphanies();
            yield return StartPlayerTurn();
        }

        internal IEnumerator EnemyAct(Enemy e)
        {
            var intent = e.current;
            switch (intent.type)
            {
                case IntentType.Attack:
                {
                    // Cả đòn (mọi hit) nhắm hero đã báo trên intent (Taunt → Brann).
                    // Sanity cộng 1 lần theo tổng máu mất; phần bị Block chặn không tính.
                    var target = TargetOf(e);
                    int lost = 0;
                    for (int i = 0; i < Mathf.Max(1, intent.times); i++)
                    {
                        if (party.IsDead || e.IsDead) break;
                        yield return e.Lunge(target.transform.position);
                        CombatFx.Slash(target.transform.position);
                        var r = party.TakeHit(target, e.AttackDamage(), intent.times > 1);
                        if (r.lost > 0) CombatFx.Shake(0.12f);
                        else if (r.blocked > 0) OnHitFullyBlocked(target);
                        lost += r.lost;
                        if (party.thorns > 0) e.TakeDamage(party.thorns);   // Thorns: phản đòn mỗi hit
                        yield return new WaitForSeconds(0.3f);
                    }
                    AddSanity(target, lost * sanityPerUnblocked);
                    if (lost > 0) OnAllyLostHp(target);
                    break;
                }
                case IntentType.Scream:
                    FloatingText.Spawn(e.transform.position + Vector3.up * 1.4f, "Scream!", new Color(0.9f, 0.5f, 1f), 4f);
                    Sfx.Play(Sfx.Scream);
                    CombatFx.Buff(e.transform.position, e.Visual);
                    foreach (var h in heroes) AddSanity(h, intent.value);
                    yield return new WaitForSeconds(0.4f);
                    break;
                case IntentType.Curse:
                    for (int i = 0; i < Mathf.Max(1, intent.value); i++) discardPile.Add(CardLibrary.Brine());
                    FloatingText.Spawn(discardPilePos + Vector3.up * 1.4f, $"+{intent.value} Brine", new Color(0.7f, 0.6f, 0.9f), 3.5f);
                    Sfx.Play(Sfx.Curse);
                    CombatFx.Buff(e.transform.position, e.Visual);
                    yield return new WaitForSeconds(0.35f);
                    break;
                case IntentType.Weaken:
                    party.weak += intent.value;
                    party.Refresh();
                    FloatingText.Spawn(party.transform.position + Vector3.up * 0.8f, $"Weak {intent.value}", new Color(0.6f, 0.85f, 1f), 3.5f);
                    Sfx.Play(Sfx.Curse);
                    CombatFx.Buff(e.transform.position, e.Visual);
                    yield return new WaitForSeconds(0.35f);
                    break;
                case IntentType.Defend:
                    e.GainBlock(intent.value);
                    CombatFx.Shield(e.transform.position);
                    yield return new WaitForSeconds(0.35f);
                    break;
                case IntentType.Buff:
                    e.GainStrength(intent.value);
                    CombatFx.Buff(e.transform.position, e.Visual);
                    yield return new WaitForSeconds(0.35f);
                    break;
            }
        }

        // ───────────────────────── Sanity ─────────────────────────

        internal void AddSanity(HeroUnit h, float amount)
        {
            amount *= 1f - RunState.GearOf(h.id).SanityResist; // kháng sanity từ áo + quần
            if (h.insane || amount <= 0) return; // đang điên thì không tăng thêm
            float before = amount;
            amount = party.AbsorbSanity(amount);   // Ward chặn trước
            if (amount < before)
                FloatingText.Spawn(h.transform.position + Vector3.up * 1.8f, $"Ward -{before - amount:0.#}", new Color(0.73f, 0.65f, 1f), 3f);
            if (amount <= 0) { RefreshUi(); return; }
            h.sanity = Mathf.Min(h.maxSanity, h.sanity + amount);
            GameUI.ConceptPopup.Request(GameUI.ConceptPopup.Sanity);
            FloatingText.Spawn(h.transform.position + Vector3.up * 1.4f, $"+{amount:0.#} Sanity",
                new Color(0.8f, 0.55f, 1f), 3f);
            if (h.sanity >= h.maxSanity - 0.001f) GoInsane(h);
            h.Refresh();
            RefreshUi();
        }

        void GoInsane(HeroUnit h)
        {
            h.insane = true;
            h.sanity = h.maxSanity;
            GameUI.ConceptPopup.Request(GameUI.ConceptPopup.Insane);
            GameUI.ConceptPopup.Request(GameUI.ConceptPopup.Scars);   // vết sẹo thêm ngay bên dưới
            FloatingText.Spawn(h.transform.position + Vector3.up * 2f, "BREAKDOWN!", new Color(0.9f, 0.3f, 1f), 5f);
            Sfx.Play(Sfx.Insane);
            RunState.AddScar((int)h.id);   // vết sẹo theo suốt run
            if (h.id == Hero.Kael && !berserkUsed && RunState.GearOf(Hero.Kael).Has(ItemFx.BerserkerGreaves))
            {
                berserkUsed = true;
                ItemProc("Berserker Greaves");
                party.GainStrength(3);
            }
            RefreshHandCards();
            h.Refresh();
            RefreshUi();
        }

        /// <summary>Giảm sanity. Người đang điên về 0 thì hồi phục và được Ultimate miễn phí.</summary>
        internal void ReduceSanity(HeroUnit h, float amount)
        {
            if (amount <= 0 || h.sanity <= 0) return;
            h.sanity = Mathf.Max(0, h.sanity - amount);
            FloatingText.Spawn(h.transform.position + Vector3.up * 1.4f, $"-{amount:0.#} Sanity",
                new Color(0.7f, 0.9f, 1f), 3f);
            if (h.insane && h.sanity <= 0.001f)
            {
                h.sanity = 0;
                h.insane = false;
                h.freeUlt = true;
                FloatingText.Spawn(h.transform.position + Vector3.up * 2f, "Recovered! Free Ultimate",
                    new Color(1f, 0.85f, 0.3f), 4f);
                CombatFx.Recover(h.Visual.GetComponent<SpriteRenderer>());
                Sfx.Play(Sfx.Recover);
                QueueRecoveryEpiphany(h.id);
                RefreshHandCards();
                if (RunState.SetCount(EquipmentSets.LanternKeeper) >= 3)
                {
                    ItemProc("Lantern Keeper");
                    AddUlt(1f);
                    foreach (var o in heroes) if (o != h) ReduceSanity(o, 20f);
                }
            }
            h.Refresh();
            RefreshUi();
        }

        /// <summary>Lá của người đang điên hiển thị thành Dread; hồi phục thì trở lại lá gốc.</summary>
        CardData ShownFor(CardData baseCard) =>
            !baseCard.neutral && heroes[(int)baseCard.owner].insane ? dreadCards[(int)baseCard.owner] : baseCard;

        /// <summary>Trang bị cộng vào lá: của chủ lá; lá Neutral không có chủ nên không được cộng.</summary>
        static HeroGear GearFor(CardData c) => c.neutral ? HeroGear.None : RunState.GearOf(c.owner);

        // ───────────────────────── Hiệu ứng trang bị ─────────────────────────
        // Số liệu ở đây phải khớp fxText trong EquipmentLibrary và EquipmentSets.Bonus.

        bool sabreUsed, danceDrawUsed, danceEnergyUsed, sageUsed, axeUsed; // 1 lần mỗi lượt người chơi
        internal Enemy vowEnemy;    // Guardian's Vow: quái đã bị đổi mục tiêu trong lượt này
        internal bool tauntActive;  // Taunt: mọi đòn trong lượt này nhắm Brann
        bool berserkUsed;  // Berserker Greaves: 1 lần mỗi trận
        readonly int[] avengePending = new int[HeroInfo.Count]; // Avenger's Greaves: dồn trong lượt quái
        readonly int[] avengeActive = new int[HeroInfo.Count];  // ... dùng trong lượt người chơi kế tiếp

        int FxCount(ItemFx fx)
        {
            int n = 0;
            foreach (var h in heroes) if (RunState.GearOf(h.id).Has(fx)) n++;
            return n;
        }

        /// <summary>Sát thương cộng thêm mỗi đòn từ trang bị: chỉ số vũ khí + Avenger's Greaves (chỉ lá Attack).</summary>
        int BonusDamage(CardData c) =>
            GearFor(c).Damage + (!c.neutral && c.type == CardType.Attack ? avengeActive[(int)c.owner] : 0);

        void ItemProc(string name) =>
            FloatingText.Spawn(party.transform.position + Vector3.down * 0.7f, name, new Color(1f, 0.82f, 0.29f), 3f);

        internal void StartTurnItemFx()
        {
            int watch = RunState.SetCount(EquipmentSets.DrownedWatch);
            if (watch >= 3 && party.block > 0) { party.block /= 2; party.Refresh(); }
            else party.ClearBlock();
            if (watch >= 2) { ItemProc("Drowned Watch"); party.GainBlock(3); }

            sabreUsed = danceDrawUsed = danceEnergyUsed = sageUsed = axeUsed = false;
            for (int i = 0; i < avengeActive.Length; i++)
            {
                avengeActive[i] = avengePending[i];
                avengePending[i] = 0;
            }
        }

        internal void EndTurnItemFx()
        {
            int n = FxCount(ItemFx.HourglassGreaves);
            int retained = hand.FindAll(c => c.Shown.retain).Count;
            if (n > 0 && retained > 0) { ItemProc("Hourglass Greaves"); party.GainBlock(2 * retained * n); }

            if (RunState.SetCount(EquipmentSets.LanternKeeper) >= 2)
            {
                var top = heroes[0];
                foreach (var h in heroes) if (h.sanity > top.sanity) top = h;
                if (top.sanity > 0) { ItemProc("Lantern Keeper"); ReduceSanity(top, 5f); }
            }
        }

        /// <summary>Hiệu ứng khi vừa đánh xong một lá (không phải Dread). Trả về số lá rút thêm.</summary>
        int CardPlayedItemFx(CardData d, int aliveBefore)
        {
            int extra = 0, n;
            if (d.cost == 0 && (n = FxCount(ItemFx.MoonlitStaff)) > 0)
            {
                ItemProc("Moonlit Staff");
                foreach (var h in heroes) ReduceSanity(h, 2f * n);
            }
            if (d.type == CardType.Power && (n = FxCount(ItemFx.ChampionPlate)) > 0)
            {
                ItemProc("Champion's Plate");
                party.GainBlock(6 * n);
            }
            if (d.draw > 0 && !sageUsed && FxCount(ItemFx.SageRobe) > 0)
            {
                sageUsed = true;
                extra++;
                ItemProc("Sage's Robe");
            }
            int dance = RunState.SetCount(EquipmentSets.Bladedancer);
            if (dance >= 2 && combo >= 3 && !danceDrawUsed)
            {
                danceDrawUsed = true;
                extra++;
                ItemProc("Bladedancer");
            }
            if (dance >= 3 && combo >= 5 && !danceEnergyUsed)
            {
                danceEnergyUsed = true;
                energy++;
                ItemProc("Bladedancer");
            }
            if (!axeUsed && !d.neutral && RunState.GearOf(d.owner).Has(ItemFx.ExecutionerAxe)
                && enemies.FindAll(e => !e.IsDead).Count < aliveBefore)
            {
                axeUsed = true;
                energy++;
                ItemProc("Executioner's Axe");
            }
            return extra;
        }

        void OnWeakApplied()
        {
            int n = FxCount(ItemFx.TowerShield);
            if (n == 0) return;
            ItemProc("Tower Shield");
            party.GainBlock(3 * n);
        }

        // ───────────────────────── Mục tiêu của quái & trạng thái đầu lượt ─────────────────────────

        /// <summary>Hero thật sự chịu đòn của quái: Taunt → Brann; không thì hero quái đã chọn lúc ra intent.</summary>
        internal HeroUnit TargetOf(Enemy e)
        {
            if (tauntActive) return heroes[(int)Hero.Brann];
            if (e.target < 0) e.target = GameRng.Range(0, heroes.Length); // intent vừa đổi (phase 2) mà chưa chọn
            return heroes[e.target];
        }

        /// <summary>Guardian's Vow: đòn tấn công đầu tiên (theo thứ tự quái hành động) nhắm vào đồng đội
        /// chuyển sang người mặc, đổi ngay lúc đầu lượt để icon hiện đúng người chịu đòn.</summary>
        internal void ResolveTargets()
        {
            // Siren's Lure: quái có lure luôn nhắm hero đang có Sanity cao nhất (chốt lúc đầu lượt)
            foreach (var e in enemies)
            {
                if (!e.lure || e.IsDead || e.current.type != IntentType.Attack) continue;
                var top = heroes[0];
                foreach (var h in heroes) if (h.sanity > top.sanity) top = h;
                e.target = (int)top.id;
            }

            HeroUnit guard = System.Array.Find(heroes, h => RunState.GearOf(h.id).Has(ItemFx.GuardianVow));
            if (guard != null && (vowEnemy == null || vowEnemy.IsDead || vowEnemy.current.type != IntentType.Attack))
            {
                vowEnemy = null;
                foreach (var e in enemies)
                {
                    if (e.IsDead || e.current.type != IntentType.Attack || e.target == (int)guard.id) continue;
                    e.target = (int)guard.id;
                    vowEnemy = e;
                    ItemProc("Guardian's Vow");
                    break;
                }
            }
            RefreshTargets();
        }

        void RefreshTargets()
        {
            foreach (var e in enemies)
                e.ShowTarget(!e.IsDead && e.current.type == IntentType.Attack ? (int)TargetOf(e).id : -1);
        }

        /// <summary>Đầu lượt người chơi: Thorns/Ward/Taunt hết hạn, Power kéo dài cộng Block/Ward, chốt mục tiêu quái.</summary>
        internal void StartTurnStatuses()
        {
            party.thorns = 0;
            party.ward = 0;
            party.Refresh();
            tauntActive = false;
            vowEnemy = null;
            if (party.blockPerTurn > 0) party.GainBlock(party.blockPerTurn);
            if (party.wardPerTurn > 0) party.GainWard(party.wardPerTurn);
            ResolveTargets();
        }

        /// <summary>Sát thương một đòn của đội lên quái: đội bị Weak −25%, quái Vulnerable +50%.</summary>
        int HitDamage(int amount, Enemy t)
        {
            float k = (party.weak > 0 ? 0.75f : 1f) * (t.vulnerable > 0 ? 1.5f : 1f);
            return Mathf.FloorToInt(Mathf.Max(0, amount) * k);
        }

        void OnHitFullyBlocked(HeroUnit target)
        {
            int n = FxCount(ItemFx.WardenPlate);
            if (n == 0 || target.sanity <= 0) return;
            ItemProc("Warden's Plate");
            ReduceSanity(target, 3f * n);
        }

        /// <summary>Avenger's Greaves: đồng đội (không phải người mặc) mất máu → lá Attack của người mặc +3 ở lượt sau, tối đa +9.</summary>
        void OnAllyLostHp(HeroUnit target)
        {
            foreach (var w in heroes)
            {
                if (w == target || !RunState.GearOf(w.id).Has(ItemFx.AvengerGreaves)) continue;
                int i = (int)w.id;
                if (avengePending[i] >= 9) continue;
                avengePending[i] = Mathf.Min(9, avengePending[i] + 3);
                FloatingText.Spawn(w.transform.position + Vector3.up * 1.8f, $"Avenger +{avengePending[i]}",
                    new Color(1f, 0.82f, 0.29f), 3f);
            }
        }

        void RefreshHandCards()
        {
            foreach (var c in hand)
            {
                var shown = ShownFor(c.Base);
                if (shown != c.Shown) c.SetShown(shown);
            }
        }

        // ───────────────────────── Bộ bài ─────────────────────────

        /// <summary>Rút bài đầu lượt: cố gắng đảm bảo mỗi nhân vật có ít nhất 1 lá.</summary>
        IEnumerator DrawTurnHand()
        {
            if (drawPile.Count == 0 && discardPile.Count > 0) ReshuffleDiscard();

            int drawn = 0;
            var order = new List<int> { 0, 1, 2 };
            Shuffle(order);
            foreach (int heroIdx in order)
            {
                if (drawn >= cardsPerTurn || hand.Count >= maxHandSize) break;
                if (hand.Exists(c => !c.Base.neutral && (int)c.Base.owner == heroIdx)) continue;

                var candidates = new List<int>();
                for (int i = 0; i < drawPile.Count; i++)
                    if (!drawPile[i].neutral && (int)drawPile[i].owner == heroIdx) candidates.Add(i);
                if (candidates.Count == 0) continue; // không còn lá của người này trong chồng rút: bỏ qua

                int pick = candidates[GameRng.Range(0, candidates.Count)];
                var data = drawPile[pick];
                drawPile.RemoveAt(pick);
                SpawnCardInHand(data);
                drawn++;
                yield return new WaitForSeconds(0.1f);
            }

            yield return DrawCards(cardsPerTurn - drawn);
        }

        IEnumerator DrawCards(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (hand.Count >= maxHandSize) break;
                if (drawPile.Count == 0)
                {
                    if (discardPile.Count == 0) break;
                    ReshuffleDiscard();
                }

                var data = drawPile[drawPile.Count - 1];
                drawPile.RemoveAt(drawPile.Count - 1);
                SpawnCardInHand(data);
                yield return new WaitForSeconds(0.1f);
            }
        }

        void ReshuffleDiscard()
        {
            drawPile.AddRange(discardPile);
            discardPile.Clear();
            Shuffle(drawPile);
            FloatingText.Spawn(drawPilePos + Vector3.up * 1.4f, "Shuffle", Color.white, 3f);
            Sfx.Play(Sfx.Shuffle);
        }

        void SpawnCardInHand(CardData data)
        {
            var go = new GameObject("Card_" + data.title);
            var card = go.AddComponent<CardObject>();
            card.Build(data, ShownFor(data));
            card.targetPos = drawPilePos;
            card.targetScale = 0.2f;
            card.SnapToTarget();
            hand.Add(card);
            Sfx.Play(Sfx.CardDraw, 0.6f);
            LayoutHand();
            RefreshUi();
        }

        IEnumerator DiscardCard(CardObject card, bool exhaust)
        {
            hand.Remove(card);
            card.SetInteractable(false);
            card.targetPos = discardPilePos;
            card.targetScale = 0.2f;
            card.targetRot = Quaternion.identity;
            LayoutHand();
            yield return new WaitForSeconds(0.15f);
            if (!exhaust) discardPile.Add(card.Base); // luôn trả về lá gốc
            Destroy(card.gameObject, 0.25f);
            RefreshUi();
        }

        static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = GameRng.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ───────────────────────── Đánh bài ─────────────────────────

        bool CanAfford(CardData c) => c.cost <= energy;

        internal IEnumerator PlayCard(CardObject card, Enemy target)
        {
            state = State.Busy;
            var d = card.Shown;
            var hero = heroes[(int)d.owner]; // lá Neutral: owner mặc định (Kael) chỉ để diễn hoạt cảnh
            int hits = d.Hits(combo), dmg = d.DamageAt(combo, party.block);
            if (!sabreUsed && d.type == CardType.Attack && !d.neutral && d.owner == Hero.Kael && combo >= 2
                && RunState.GearOf(Hero.Kael).Has(ItemFx.DuelistSabre))
            {
                sabreUsed = true;
                hits++;
                ItemProc("Duelist's Sabre");
            }
            int aliveBefore = enemies.FindAll(e => !e.IsDead).Count;
            int extraDraw = 0;
            bool comboOn = d.ComboActive(combo);

            energy -= d.cost;
            Sfx.Play(Sfx.CardPlay);
            AddUlt(ultPerCard); // mọi lá bài, kể cả lá 0 năng lượng và lá Dread
            hand.Remove(card);
            card.SetInteractable(false);
            card.targetPos = new Vector3(0, 0.3f, 0);
            card.targetRot = Quaternion.identity;
            card.targetScale = 1.1f;
            card.SortOrder = 200;
            LayoutHand();
            RefreshUi();
            yield return new WaitForSeconds(0.2f);

            if (d.isDebuff)
            {
                ReduceSanity(hero, d.sanityRelief);
                yield return new WaitForSeconds(0.2f);
            }
            else
            {
                if (d.damage > 0 || d.blockDamage)
                {
                    for (int h = 0; h < hits; h++)
                    {
                        var targets = new List<Enemy>();
                        if (d.hitAll) targets.AddRange(enemies.FindAll(e => !e.IsDead));
                        else if (target != null && !target.IsDead) targets.Add(target);
                        if (targets.Count == 0) break;

                        Vector3 aim = d.hitAll ? new Vector3(4.5f, FloorY + 1.3f, 0) : targets[0].transform.position;
                        yield return hero.Lunge(aim);
                        foreach (var t in targets)
                        {
                            CombatFx.Slash(t.transform.position);
                            Sfx.Play(Sfx.Slash, AttackSfxVolume);
                            t.TakeDamage(HitDamage(dmg + party.strength + BonusDamage(d), t));
                            if (d.bleed > 0 && !t.IsDead) t.ApplyBleed(d.bleed);
                        }
                        yield return new WaitForSeconds(0.15f);
                    }
                }
                if (d.damage == 0 && !d.blockDamage) CombatFx.Cast(hero.Visual);
                if (d.weak > 0)
                {
                    foreach (var e in enemies)
                        if (!e.IsDead && (d.hitAll || e == target)) e.ApplyWeak(d.weak);
                    OnWeakApplied();
                }
                if (d.vulnerable > 0)
                    foreach (var e in enemies)
                        if (!e.IsDead && (d.hitAll || e == target)) e.ApplyVulnerable(d.vulnerable);
                if (d.doubleBleed && target != null && !target.IsDead && target.bleed > 0) target.ApplyBleed(target.bleed);
                if (d.thorns > 0) party.GainThorns(d.thorns);
                if (d.ward > 0) party.GainWard(d.ward);
                if (d.blockPerTurn > 0) party.blockPerTurn += d.blockPerTurn;
                if (d.wardPerTurn > 0) party.wardPerTurn += d.wardPerTurn;
                if (d.taunt) { tauntActive = true; RefreshTargets(); }
                if (d.sanitySelf > 0 && !d.neutral) AddSanity(hero, d.sanitySelf);
                if (d.block > 0) { party.GainBlock(d.block + GearFor(d).Block); PartyFx(CombatFx.Shield); }
                if (d.strength > 0) { party.GainStrength(d.strength); foreach (var h in heroes) CombatFx.Buff(h.transform.position, h.Visual); }
                if (d.heal > 0) { party.Heal(d.heal); PartyFx(CombatFx.Heal); }
                if (d.sanityAll > 0)
                    foreach (var h in heroes) ReduceSanity(h, d.sanityAll);
                if (d.sanityTop > 0)
                {
                    var top = heroes[0];
                    foreach (var h in heroes) if (h.sanity > top.sanity) top = h; // hoà → người đứng trước
                    ReduceSanity(top, d.sanityTop);
                }
                if (d.energy > 0) energy += d.energy;
                if (comboOn) energy += d.comboEnergy;
                if (d.type == CardType.Attack) combo++;
                combo += d.addCombo;
                extraDraw = CardPlayedItemFx(d, aliveBefore);
                if (GameRng.Value < epiphanyChance && CardLibrary.CanAwaken(card.Base)) QueueEpiphany(card.Base);
            }

            // Lá Power dùng một lần rồi mất (trừ khi đang là Dread); lá Exhaust (Brine) cũng mất khỏi trận
            yield return DiscardCard(card, !d.isDebuff && (d.type == CardType.Power || d.exhaust));
            int draw = d.isDebuff ? 0 : d.draw + (comboOn ? d.comboDraw : 0) + extraDraw;
            if (draw > 0) yield return DrawCards(draw);

            HandleDeaths(true); // quái chết vì bài: +1 điểm Ultimate mỗi con
            yield return ResolveEpiphanies();

            if (enemies.TrueForAll(e => e.IsDead))
            {
                yield return new WaitForSeconds(0.5f);
                yield return GameOver(true);
                yield break;
            }

            state = State.PlayerTurn;
            RefreshUi();
        }

        /// <summary>Ẩn quái vừa chết; nếu awardUlt thì mỗi con cho điểm Ultimate.</summary>
        void HandleDeaths(bool awardUlt)
        {
            foreach (var e in enemies)
            {
                if (e.IsDead && e.Hitbox.enabled)
                {
                    RunState.Stats.enemiesSlain++;
                    e.HideIntent();
                    Sfx.Play(Sfx.EnemyDie);
                    StartCoroutine(e.FadeOut());
                    if (awardUlt)
                    {
                        AddUlt(ultPerKill);
                        FloatingText.Spawn(e.transform.position + Vector3.up * 1.6f, $"+{ultPerKill:0.##} ULT",
                            new Color(0.75f, 0.55f, 1f), 3f);
                    }
                }
            }
        }

        // ───────────────────────── Epiphany ─────────────────────────

        void QueueEpiphany(CardData c)
        {
            if (!pendingEpiphany.Contains(c)) pendingEpiphany.Add(c);
        }

        /// <summary>Hồi phục khỏi INSANE: chắc chắn bừng tỉnh 1 lá ngẫu nhiên của người đó (nếu còn lá chưa bừng tỉnh),
        /// và có tỉ lệ RecoveryDivineChance chắc chắn có bản Divine trong các lựa chọn (nếu lá có).</summary>
        void QueueRecoveryEpiphany(Hero owner)
        {
            var all = new List<CardData>(drawPile);
            all.AddRange(discardPile);
            foreach (var c in hand) all.Add(c.Base);
            all.RemoveAll(c => c.owner != owner || pendingEpiphany.Contains(c) || !CardLibrary.CanAwaken(c));
            if (all.Count == 0) return;
            var pick = all[GameRng.Range(0, all.Count)];
            QueueEpiphany(pick);
            if (GameRng.Value < CardLibrary.RecoveryDivineChance) divineEpiphany.Add(pick);
        }

        /// <summary>Lần lượt hiện màn chọn 1 trong 3 biến thể cho từng lá đang chờ bừng tỉnh.</summary>
        IEnumerator ResolveEpiphanies()
        {
            while (pendingEpiphany.Count > 0)
            {
                var card = pendingEpiphany[0];
                pendingEpiphany.RemoveAt(0);
                var options = CardLibrary.Epiphanies(card, divineEpiphany.Remove(card) ? 1f : CardLibrary.DivineChance);
                if (options == null) continue;

                var flash = new GameObject("EpiphanyFlash").transform;
                Sfx.Play(Sfx.Epiphany);
                yield return EpiphanyFlash(card, flash);
                var flashSr = flash.Find("Flash").GetComponent<SpriteRenderer>();
                var root = new GameObject("Epiphany").transform;
                ShapeFactory.MakeSprite(root, "Dim", ShapeFactory.Square, new Color(0.03f, 0.02f, 0.05f, 0.85f),
                    new Vector2(40, 20), Vector3.zero, 350);
                ShapeFactory.MakeText(root, "Title", $"Epiphany: {card.title}\n<size=55%>Choose one form</size>", 6f,
                    GameUI.DungeonTheme.Torch, new Vector3(0, 3.2f, 0), 351, new Vector2(14, 2), FontStyles.Bold);

                var views = new List<CardObject>();
                for (int i = 0; i < options.Count; i++)
                {
                    var v = new GameObject("EpiphanyOption").AddComponent<CardObject>();
                    v.transform.SetParent(root, false);
                    v.Build(options[i], options[i]);
                    v.RefreshText(0);
                    v.targetPos = new Vector3((i - (options.Count - 1) / 2f) * 2.9f, -0.2f, 0);
                    v.targetScale = 1.2f;
                    v.SnapToTarget();
                    v.SortOrder = 360 + i;
                    views.Add(v);
                }

                // Màn chọn đã dựng xong dưới lớp trắng: tắt dần lớp trắng để lộ ra
                foreach (Transform t in flash) if (t != flashSr.transform) Destroy(t.gameObject);
                for (float t = 0; t < 0.35f; t += Time.deltaTime)
                {
                    flashSr.color = new Color(1, 1, 1, 1f - t / 0.35f);
                    yield return null;
                }
                Destroy(flash.gameObject);

                GameUI.ConceptPopup.Request(GameUI.ConceptPopup.Epiphany);
                CardData chosen = AutoEpiphany?.Invoke(options); // bot tự chơi chọn thay chuột
                while (chosen == null)
                {
                    yield return null;
                    var mouse = Mouse.current;
                    if (mouse == null || GameUI.UiKit.Blocking) continue;
                    Vector3 mp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                    mp.z = 0;
                    foreach (var v in views)
                    {
                        bool over = v.GetComponent<Collider2D>().OverlapPoint(mp);
                        v.targetScale = over ? 1.35f : 1.2f;
                        if (over && mouse.leftButton.wasPressedThisFrame) chosen = v.Base;
                    }
                }

                ApplyEpiphany(card, chosen);
                Destroy(root.gameObject);
                FloatingText.Spawn(new Vector3(0, 1.5f, 0), $"{card.title} → {chosen.title}", GameUI.DungeonTheme.Torch, 4f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// <summary>Lá bay ra giữa màn, quầng vàng toả ra, rồi loé trắng toàn màn (kết thúc khi màn đã trắng hẳn).</summary>
        IEnumerator EpiphanyFlash(CardData card, Transform root)
        {
            var center = new Vector3(0, 0.3f, 0);
            var burst = ShapeFactory.MakeSprite(root, "Burst", ShapeFactory.Circle, new Color(1f, 0.85f, 0.35f, 0f),
                new Vector2(2f, 2f), center, 340);
            Vector3 burstBase = burst.transform.localScale;

            var src = hand.Find(c => c.Base == card);   // lá đang trên tay thì bay từ chỗ đó ra
            var v = new GameObject("EpiphanyCard").AddComponent<CardObject>();
            v.transform.SetParent(root, false);
            v.Build(card, card);
            v.RefreshText(0);
            v.targetPos = src != null ? src.transform.position : center;
            v.targetScale = src != null ? src.transform.localScale.x : 0.3f;
            v.SnapToTarget();
            v.targetPos = center;
            v.targetScale = 1.3f;
            v.SortOrder = 345;

            // Quầng vàng nở ra và rung nhẹ
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                float k = t / 0.7f;
                burst.transform.localScale = burstBase * Mathf.Lerp(0.5f, 6f, k);
                burst.color = new Color(1f, 0.85f, 0.35f, 0.85f * Mathf.Sin(k * Mathf.PI));
                v.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 3f * k);
                yield return null;
            }
            v.transform.localRotation = Quaternion.identity;
            CombatFx.Shake(0.15f);

            // Loé trắng toàn màn
            var flash = ShapeFactory.MakeSprite(root, "Flash", ShapeFactory.Square, new Color(1, 1, 1, 0),
                new Vector2(40, 20), Vector3.zero, 400);
            for (float t = 0; t < 0.15f; t += Time.deltaTime)
            {
                flash.color = new Color(1, 1, 1, t / 0.15f);
                yield return null;
            }
            flash.color = Color.white;
        }

        /// <summary>Thay lá cũ bằng biến thể đã chọn, cả trong trận lẫn trong bộ bài của run.</summary>
        void ApplyEpiphany(CardData old, CardData upgraded)
        {
            int i;
            if ((i = drawPile.IndexOf(old)) >= 0) drawPile[i] = upgraded;
            else if ((i = discardPile.IndexOf(old)) >= 0) discardPile[i] = upgraded;
            else hand.Find(c => c.Base == old)?.SetBase(upgraded, ShownFor(upgraded));
            // lá Power vừa đánh đã bị loại khỏi trận, nhưng vẫn cập nhật trong bộ bài của run

            if (RunState.Deck != null && deckIndex.TryGetValue(old, out int idx))
            {
                RunState.Deck[idx] = upgraded.Clone();
                deckIndex.Remove(old);
                deckIndex[upgraded] = idx;
            }
            RefreshUi();
        }

        // ───────────────────────── Ultimate ─────────────────────────

        float UltCost(int i) => ultCosts != null && i < ultCosts.Length ? ultCosts[i] : ultMax;

        internal bool CanUseUlt(int i)
        {
            var h = heroes[i];
            if (state != State.PlayerTurn || h.insane) return false;
            return h.freeUlt || ultPoints >= UltCost(i) - 0.001f;
        }

        void AddUlt(float amount)
        {
            ultPoints = Mathf.Min(ultMax, ultPoints + amount); // tối đa 5, phần dư bị mất
            RefreshUltBar();
        }

        internal void RefreshUltBar()
        {
            bool full = ultPoints >= ultMax - 0.001f;
            for (int i = 0; i < ultFills.Count; i++)
            {
                float k = Mathf.Clamp01(ultPoints - i);
                var f = ultFills[i];
                var slotPos = ultSlots[i].transform.localPosition;
                f.transform.localScale = new Vector3(UltSegW, UltSegH * k, 1) / ShapeFactory.Square.bounds.size.x;
                f.transform.localPosition = new Vector3(slotPos.x, slotPos.y - UltSegH / 2f + UltSegH * k / 2f, 0);
                f.enabled = k > 0;
                f.color = full ? GameUI.DungeonTheme.Torch : GameUI.DungeonTheme.Ember;
            }

            if (heroes == null) return;
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                var h = heroes[i];
                bool usable = CanUseUlt(i);
                if (usable) GameUI.Hints.Request("ultimate", "The Ultimate bar fills every turn, with every card and every kill. " +
                    "Click a glowing hero portrait at the bottom-left to unleash their Ultimate.");
                ultButtons[i].color = usable ? HeroInfo.Color((Hero)i) : GameUI.DungeonTheme.Stone;
                if (GameArt.ArtLibrary.Portrait((Hero)i) != null)
                    ultFaces[i].color = usable ? Color.white : new Color(0.55f, 0.55f, 0.55f);
                string sub = h.insane ? "<color=#E080FF>LOCKED</color>"
                           : h.freeUlt ? "<color=#FFD24A>FREE</color>"
                           : $"{UltCost(i):0.##}";
                ultTexts[i].text = sub;
            }
        }

        internal IEnumerator UseUltimate(int i)
        {
            var h = heroes[i];
            state = State.Busy;
            if (h.freeUlt) h.freeUlt = false;   // lượt miễn phí: không trừ điểm
            else ultPoints = Mathf.Max(0, ultPoints - UltCost(i));
            h.Refresh();
            ClearHover();
            RefreshUi();

            h.SetCasting(true);
            CombatFx.Ultimate(h.transform.position, HeroInfo.Color((Hero)i));
            Sfx.Play(Sfx.Ultimate);
            yield return ShowBanner($"{HeroInfo.Name((Hero)i)} - ULTIMATE");

            switch ((Hero)i)
            {
                case Hero.Kael:
                    // Phá toàn bộ giáp rồi đánh nhiều đòn lên mọi quái
                    foreach (var e in enemies)
                    {
                        if (e.IsDead || e.block <= 0) continue;
                        e.ClearBlock();
                        FloatingText.Spawn(e.transform.position + Vector3.up * 1.2f, "Block Broken!",
                            new Color(0.6f, 0.8f, 1f), 3.5f);
                    }
                    yield return new WaitForSeconds(0.35f);
                    for (int hit = 0; hit < kaelHits; hit++)
                    {
                        var targets = enemies.FindAll(e => !e.IsDead);
                        if (targets.Count == 0) break;
                        if (hit == 0) StartCoroutine(h.Lunge(new Vector3(4.5f, FloorY + 1.3f, 0)));
                        foreach (var t in targets)
                        {
                            CombatFx.Slash(t.transform.position);
                            Sfx.Play(Sfx.Slash, AttackSfxVolume);
                            t.TakeDamage(HitDamage(kaelDamagePerHit + party.strength + RunState.GearOf(Hero.Kael).Damage, t));
                        }
                        yield return new WaitForSeconds(0.14f);
                    }
                    break;

                case Hero.Brann:
                    party.GainBlock(brannBlock + RunState.GearOf(Hero.Brann).Block);
                    CombatFx.Cast(h.Visual);
                    PartyFx(CombatFx.Shield);
                    foreach (var e in enemies)
                        if (!e.IsDead) e.ApplyWeak(brannWeakTurns);
                    OnWeakApplied();
                    yield return new WaitForSeconds(0.4f);
                    break;

                case Hero.Lyra:
                    party.Heal(lyraHeal);
                    CombatFx.Cast(h.Visual);
                    PartyFx(CombatFx.Heal);
                    foreach (var hero in heroes) ReduceSanity(hero, lyraSanityRelief); // kể cả người đang điên
                    yield return new WaitForSeconds(0.4f);
                    break;
            }

            if (RunState.GearOf((Hero)i).Has(ItemFx.CommanderBlade))
            {
                ItemProc("Commander's Blade");
                party.GainStrength(1);
            }

            h.SetCasting(false);
            HandleDeaths(false); // quái chết vì Ultimate không cho điểm
            yield return ResolveEpiphanies();

            if (enemies.TrueForAll(e => e.IsDead))
            {
                yield return new WaitForSeconds(0.5f);
                yield return GameOver(true);
                yield break;
            }

            state = State.PlayerTurn;
            RefreshUi();
        }

        // ───────────────────────── Input ─────────────────────────

        void Update()
        {
            // Nút Ultimate nhấp nháy khi dùng được
            if (heroes != null)
            {
                for (int i = 0; i < HeroInfo.Count; i++)
                {
                    float pulse = CanUseUlt(i) ? 1f + 0.06f * Mathf.Sin(Time.time * 6f + i) : 1f;
                    ultButtons[i].transform.localScale = Vector3.one * pulse;   // chân dung, huy hiệu là con nên theo khung
                }
            }

            RefreshTip();
            RefreshHint();

            if (GameUI.UiKit.Blocking)
            {
                if (dragging != null) ClearHover(); // hủy kéo bài, tránh lần thả sau khi Resume đánh bài ra
                return;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) DebugSkip();
#endif
            var mouse = Mouse.current;
            if (mouse == null || cam == null) return;

            Vector3 mp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            mp.z = 0;

            // Đang hiện gợi ý: click chỉ để đóng gợi ý, không đánh bài / kết thúc lượt nhầm
            if (GameUI.Hints.Current != null && mouse.leftButton.wasPressedThisFrame)
            {
                GameUI.Hints.Dismiss();
                return;
            }

            if (state == State.Over)
            {
                if (lootOpen) return;
                // click vào nút uGUI (Equipment) không tính là "click để về map"
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (mouse.leftButton.wasPressedThisFrame && (es == null || !es.IsPointerOverGameObject()))
                {
                    LeaveCombat();
                }
                return;
            }

            // Bấm chồng rút / bỏ: xem các lá trong đó (như StS, xem được cả trong lượt quái)
            if (dragging == null && mouse.leftButton.wasPressedThisFrame)
            {
                if (OverPile(mp, drawPilePos)) { GameUI.DeckScreen.Show("Draw Pile", drawPile); return; }
                if (OverPile(mp, discardPilePos)) { GameUI.DeckScreen.Show("Discard Pile", discardPile); return; }
            }

            if (state != State.PlayerTurn)
            {
                HideArrow();
                return;
            }

            if (dragging == null)
            {
                UpdateHover(mp);

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (endTurnHitbox.OverlapPoint(mp))
                    {
                        Sfx.Play(Sfx.Click);
                        EndPlayerTurn();
                        return;
                    }
                    for (int i = 0; i < HeroInfo.Count; i++)
                    {
                        if (!ultHitboxes[i].OverlapPoint(mp)) continue;
                        if (CanUseUlt(i)) StartCoroutine(UseUltimate(i));
                        else
                        {
                            string why = heroes[i].insane ? $"{HeroInfo.Name((Hero)i)} is insane" : "Not enough points";
                            FloatingText.Spawn(ultButtons[i].transform.position + Vector3.right * 1.6f, why,
                                new Color(1f, 0.5f, 0.4f), 3f);
                        }
                        return;
                    }
                    if (hovered != null)
                    {
                        if (!CanAfford(hovered.Shown))
                        {
                            FloatingText.Spawn(hovered.transform.position + Vector3.up * 1.8f, "Not enough energy",
                                new Color(1f, 0.5f, 0.4f), 3.5f);
                        }
                        else
                        {
                            dragging = hovered;
                            dragging.SortOrder = 150;
                        }
                    }
                }
            }
            else
            {
                UpdateDrag(mp);
                if (mouse.leftButton.wasReleasedThisFrame) ReleaseDrag(mp);
            }
        }

        /// <summary>Khung keyword cạnh lá đang rê (bên phải, sát mép thì sang trái). Ẩn khi kéo bài hoặc không phải lượt mình.</summary>
        void RefreshTip()
        {
            var want = state == State.PlayerTurn && dragging == null ? hovered : null;
            var lines = want != null ? Glossary.For(want.Shown) : null;
            if (lines != null && lines.Count == 0) want = null;
            if (want == null && dragging == null && hovered == null && RefreshInfoTip()) return;   // icon trạng thái / ý định
            tipInfo = null;
            if (want == tipFor && want?.Shown == tipData && tipBg.gameObject.activeSelf == (want != null)) return;
            tipFor = want;
            tipData = want?.Shown;
            tipBg.gameObject.SetActive(want != null);
            if (want == null) return;

            float h = LayoutTip(string.Join("\n", lines));
            const float HoverScale = 1.15f;   // như LayoutHand
            float half = CardObject.Width * HoverScale / 2f + 0.15f + TipW / 2f;
            float x = want.targetPos.x + half;
            if (x + TipW / 2f > 8.6f) x = want.targetPos.x - half;
            float top = want.targetPos.y + CardObject.Height * HoverScale / 2f;
            tipBg.transform.position = new Vector3(x, top - h / 2f, 0);
        }

        string tipInfo;   // tooltip trạng thái / ý định đang hiện, null = không

        /// <summary>Đặt chữ cho khung tooltip và co khung theo chữ. Trả về chiều cao khung.</summary>
        float LayoutTip(string text)
        {
            tipText.text = text;
            float w = TipW - 0.3f;
            float h = tipText.GetPreferredValues(text, w, 0).y + 0.3f;
            tipText.rectTransform.sizeDelta = new Vector2(w, h - 0.3f);
            tipBg.size = new Vector2(TipW, h);
            return h;
        }

        /// <summary>
        /// Rê chuột vào icon ý định / trạng thái của quái, hoặc icon trạng thái chung của đội: hiện giải thích ngay cạnh con trỏ.
        /// Trả về true nếu đang hiện tooltip loại này.
        /// </summary>
        bool RefreshInfoTip()
        {
            var mouse = Mouse.current;
            if (mouse == null || cam == null || state == State.Over || GameUI.UiKit.Blocking) return false;
            Vector3 mp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            mp.z = 0;
            string info = UltTipAt(mp) ?? (party != null ? party.StatusTipAt(mp) : null);
            foreach (var e in enemies)
            {
                if (info != null) break;
                if (e.IsDead) continue;
                int t = tauntActive ? (int)Hero.Brann : e.target;   // không gọi TargetOf: nó có thể tung random của trận
                info = e.IntentTipAt(mp, t >= 0 ? HeroInfo.Name((Hero)t) : null) ?? e.StatusTipAt(mp);
            }
            if (info == null) return false;
            tipFor = null;
            tipData = null;
            if (info == tipInfo && tipBg.gameObject.activeSelf) return true;
            tipInfo = info;
            tipBg.gameObject.SetActive(true);
            float h = LayoutTip(info);
            // quái đứng bên phải màn: hộp sang trái con trỏ; tràn mép trái (thanh máu đội) thì sang phải
            float x = mp.x - 0.35f - TipW / 2f;
            if (x - TipW / 2f < -9.3f) x = mp.x + 0.35f + TipW / 2f;
            float top = Mathf.Min(mp.y + 0.2f, 5.3f);
            tipBg.transform.position = new Vector3(x, Mathf.Max(top - h / 2f, -5.3f + h / 2f), 0);
            return true;
        }

        /// <summary>Giải thích thanh Ultimate / nút chân dung khi rê chuột (trước đây không có nhãn).</summary>
        string UltTipAt(Vector3 mp)
        {
            if (heroes == null) return null;
            string bar = $"<b>Ultimate</b>  {ultPoints:0.#} / {ultMax:0} points\nFills every turn, with every card and every kill.";
            if (ultGauge.Contains(mp)) return bar;
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                if (ultHitboxes[i] == null || !ultHitboxes[i].OverlapPoint(mp)) continue;
                var h = heroes[i];
                string state = h.insane ? "<color=#E080FF>Locked while INSANE.</color>"
                    : h.freeUlt ? "<color=#FFD24A>Free: costs no points.</color>"
                    : CanUseUlt(i) ? "<color=#7CFC7C>Ready - click to use.</color>"
                    : $"Costs {UltCost(i):0.##} points.";
                return $"<b>{HeroInfo.Name((Hero)i)}'s Ultimate</b>\n{state}\n\n{bar}";
            }
            return null;
        }

        void RefreshHint()
        {
            if (GameUI.Hints.Current == hintShown) return;
            hintShown = GameUI.Hints.Current;
            hintBg.gameObject.SetActive(hintShown != null);
            if (hintShown != null)
                hintText.text = $"{hintShown}\n<size=80%><color=#FFD24A>Click to continue</color></size>";
        }

        void UpdateHover(Vector3 mp)
        {
            CardObject top = null;
            foreach (var c in hand)
            {
                var col = c.GetComponent<BoxCollider2D>();
                if (col.enabled && col.OverlapPoint(mp) && (top == null || c.SortOrder > top.SortOrder))
                    top = c;
            }
            if (top != hovered)
            {
                hovered = top;
                LayoutHand();
            }
        }

        void ClearHover()
        {
            hovered = null;
            dragging = null;
            SetAim(null);
            HideArrow();
            LayoutHand();
        }

        void UpdateDrag(Vector3 mp)
        {
            if (dragging.Shown.target == TargetMode.SingleEnemy)
            {
                dragging.targetPos = new Vector3(0, handY + 1.6f, 0);
                dragging.targetRot = Quaternion.identity;
                dragging.targetScale = 1.1f;

                Enemy over = null;
                foreach (var e in enemies)
                    if (!e.IsDead && e.Hitbox.OverlapPoint(mp)) over = e;
                SetAim(over);

                Vector3 from = dragging.targetPos + Vector3.up * CardObject.Height * 0.5f;
                Vector3 to = over != null ? over.transform.position : mp;
                DrawArrow(from, to);
            }
            else
            {
                dragging.targetPos = mp;
                dragging.targetRot = Quaternion.identity;
                dragging.targetScale = mp.y > playLineY ? 1.1f : 1f;
                dragging.SetPlayable(mp.y > playLineY);
                HideArrow();
            }
        }

        void ReleaseDrag(Vector3 mp)
        {
            var card = dragging;
            dragging = null;
            HideArrow();

            bool play;
            Enemy target = null;
            if (card.Shown.target == TargetMode.SingleEnemy)
            {
                target = aimedEnemy;
                play = target != null;
            }
            else
            {
                play = mp.y > playLineY;
            }
            SetAim(null);

            if (play && CanAfford(card.Shown))
            {
                hovered = null;
                StartCoroutine(PlayCard(card, target));
            }
            else
            {
                LayoutHand();
                RefreshUi();
            }
        }

        void SetAim(Enemy e)
        {
            if (aimedEnemy == e) return;
            if (aimedEnemy != null) aimedEnemy.SetTargeted(false);
            aimedEnemy = e;
            if (aimedEnemy != null) aimedEnemy.SetTargeted(true);
        }

        void DrawArrow(Vector3 from, Vector3 to)
        {
            Vector3 ctrl = new Vector3(from.x + (to.x - from.x) * 0.2f, Mathf.Max(from.y, to.y) + 2f, 0);
            int n = arrowDots.Count;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                arrowDots[i].transform.position = Bezier(from, ctrl, to, t);
                bool dotArt = arrowDots[i].sprite != ShapeFactory.Circle;
                arrowDots[i].transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.2f, t) *
                                                    ((dotArt ? 0.26f : 0.22f) / arrowDots[i].sprite.bounds.size.x);
                arrowDots[i].enabled = true;
            }
            Vector3 before = Bezier(from, ctrl, to, 0.95f);
            Vector2 dir = (to - before).normalized;
            arrowHead.transform.position = to;
            arrowHead.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            bool headArt = arrowHead.sprite != ShapeFactory.Triangle;
            arrowHead.color = aimedEnemy != null
                ? (headArt ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.4f, 0.3f))
                : (headArt ? Color.white : new Color(1f, 0.85f, 0.3f));
            arrowHead.enabled = true;
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1 - t;
            return u * u * a + 2 * u * t * b + t * t * c;
        }

        void HideArrow()
        {
            foreach (var d in arrowDots) d.enabled = false;
            if (arrowHead) arrowHead.enabled = false;
        }

        // ───────────────────────── Bố cục & giao diện ─────────────────────────

        // Thứ tự nhóm trên tay: Lyra → Brann → Kael
        static int HeroSortOrder(Hero h) => h == Hero.Lyra ? 0 : h == Hero.Brann ? 1 : 2;

        /// <summary>Xếp tay bài theo nhân vật (Lyra, Brann, Kael), trong nhóm theo cost tăng dần.
        /// Lá Dread vẫn nằm trong nhóm của chủ lá.</summary>
        void SortHand()
        {
            var sorted = new List<CardObject>(hand);
            // OrderBy của LINQ là sắp xếp ổn định: lá cùng cost giữ thứ tự rút
            sorted = System.Linq.Enumerable.ToList(
                System.Linq.Enumerable.ThenBy(
                    System.Linq.Enumerable.OrderBy(sorted, c => c.Base.neutral ? 3 : HeroSortOrder(c.Base.owner)), // Neutral xếp cuối
                    c => c.Shown.cost));
            hand.Clear();
            hand.AddRange(sorted);
        }

        void LayoutHand()
        {
            SortHand();
            int n = hand.Count;
            if (n == 0) return;
            float spacing = Mathf.Min(1.55f, 10.5f / n);
            float mid = (n - 1) / 2f;
            int hoverIndex = hovered != null ? hand.IndexOf(hovered) : -1;

            for (int i = 0; i < n; i++)
            {
                var c = hand[i];
                if (c == dragging) continue;

                float offset = i - mid;
                float x = offset * spacing;
                float y = handY - Mathf.Abs(offset) * Mathf.Abs(offset) * 0.04f;
                float rot = -offset * 3.5f;
                float scale = 0.85f;
                int order = 10 + i;

                if (hoverIndex >= 0 && i != hoverIndex)
                    x += Mathf.Sign(i - hoverIndex) * 0.45f / Mathf.Max(1, Mathf.Abs(i - hoverIndex));
                if (i == hoverIndex)
                {
                    y = handY + 1.1f;
                    rot = 0;
                    scale = 1.15f;
                    order = 100;
                }

                // Lá hover nhô lên và hai lá bên dạt ra 0.45: nới hitbox xuống chỗ cũ và sang hai bên,
                // nếu không chuột ở viền lá rơi vào khe hở → bỏ hover → lá hạ xuống → hover lại → nháy liên tục
                var col = c.GetComponent<BoxCollider2D>();
                bool isHover = i == hoverIndex;
                float reach = isHover ? (y - handY + Mathf.Abs(offset) * Mathf.Abs(offset) * 0.04f) / scale : 0f;
                float side = isHover ? 2f * 0.45f / scale : 0f;
                col.size = new Vector2(CardObject.Width + side, CardObject.Height + reach);
                col.offset = new Vector2(0, -reach / 2f);

                c.targetPos = new Vector3(x, y, 0);
                c.targetRot = Quaternion.Euler(0, 0, rot);
                c.targetScale = scale;
                c.SortOrder = order;
            }
        }

        void RefreshUi()
        {
            energyText.text = $"{energy}/{maxEnergy}";
            if (heroes != null) RefreshTargets();   // mục tiêu quái có thể đổi (Taunt, phase 2, quái chết)
            comboText.text = combo > 0 ? $"Combo {combo}" : "";
            drawText.text = drawPile.Count.ToString();
            discardText.text = discardPile.Count.ToString();

            bool myTurn = state == State.PlayerTurn;
            if (endTurnBg.sprite == ShapeFactory.Circle) endTurnBg.color = myTurn ? GameUI.DungeonTheme.Ember : GameUI.DungeonTheme.Stone;
            else endTurnBg.color = myTurn ? Color.white : new Color(0.45f, 0.45f, 0.45f);   // ảnh nút: tối đi khi chưa tới lượt
            endTurnText.text = myTurn ? "END" : "...";

            foreach (var c in hand)
            {
                c.RefreshText(party.strength + BonusDamage(c.Shown), GearFor(c.Shown).Block, combo, party.block);
                c.SetPlayable(myTurn && CanAfford(c.Shown));
            }
            foreach (var e in enemies)
                if (!e.IsDead) e.RefreshIntent();
            foreach (var h in heroes) h.Refresh();

            RefreshUltBar();
        }

        IEnumerator ShowBanner(string msg)
        {
            bannerText.text = msg;
            if (bannerBg != null)
                CombatArt.Swap(bannerBg, msg == "Enemy Turn" ? CombatArt.Or("banner_enemy", CombatArt.Get("banner_player"))
                                                             : CombatArt.Get("banner_player"), BannerBox);
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                float a = t < 0.2f ? t / 0.2f : t > 0.6f ? 1 - (t - 0.6f) / 0.3f : 1f;
                bannerText.alpha = a;
                if (bannerBg != null) bannerBg.color = new Color(1, 1, 1, a);
                yield return null;
            }
            bannerText.alpha = 0;
            if (bannerBg != null) bannerBg.color = new Color(1, 1, 1, 0);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Debug: thắng ngay trận hiện tại (nút giữa mép trên hoặc F9). Bản phát hành không có.
        void OnGUI()
        {
            if (state != State.PlayerTurn || GameUI.UiKit.Blocking) return;
            if (GUI.Button(new Rect(Screen.width / 2f - 70f, 8f, 140f, 30f), "Skip level (F9)")) DebugSkip();
            // Mỗi người 1 nút: đang tỉnh → làm INSANE, đang INSANE → tự giải (tính như hồi phục thật)
            for (int i = 0; i < heroes.Length; i++)
            {
                var h = heroes[i];
                var r = new Rect(Screen.width / 2f - 215f + i * 145f, 42f, 140f, 30f);
                if (GUI.Button(r, h.insane ? $"Cure {HeroInfo.Name(h.id)}" : $"{HeroInfo.Name(h.id)} INSANE"))
                {
                    if (h.insane) StartCoroutine(DebugCure(h));
                    else GoInsane(h);
                }
            }
        }

        IEnumerator DebugCure(HeroUnit h)
        {
            state = State.Busy;
            ReduceSanity(h, h.sanity); // về 0 → Recovered: Free Ult + chắc chắn Epiphany 1 lá
            yield return ResolveEpiphanies();
            state = State.PlayerTurn;
            RefreshUi();
        }

        void DebugSkip()
        {
            if (state != State.PlayerTurn) return; // chỉ trong lượt người chơi, tránh chen giữa animation
            StartCoroutine(GameOver(true));
        }
#endif

        /// <summary>
        /// Chữ màn kết thúc trận. Có băng rôn (Resources/UI/Banners/&lt;banner&gt;): tiêu đề nằm gọn trong ô giữa khung,
        /// các dòng chi tiết (Gold, rương, Loot, Click...) đặt bên dưới băng rôn chứ không đè lên khung.
        /// Không có ảnh: tiêu đề và chi tiết chung một khối chữ như cũ.
        /// </summary>
        void ShowEndText(string title, string detail, string banner)
        {
            bool hasDetail = !string.IsNullOrEmpty(detail);
            var art = GameUI.UiArt.Banner(banner);
            if (art == null)
            {
                overlayText.text = hasDetail ? title + "\n" + detail : title;
                return;
            }
            overlayText.text = title;
            overlayText.transform.localPosition = new Vector3(0, hasDetail ? 1.2f : 0f, 0);
            overlayText.ForceMeshUpdate();
            var b = overlayText.textBounds;
            float aspect = art.rect.width / art.rect.height;
            // ô chữ trong khung: ~58% bề ngang, ~50% bề cao của ảnh (lấy hẹp hơn khung thật cho dư)
            float w = Mathf.Max(b.size.x / 0.58f, b.size.y / 0.5f * aspect);
            var size = new Vector2(w, w / aspect);
            var center = overlayText.transform.localPosition + b.center;
            ShapeFactory.MakeSprite(overlay.transform, "Banner", art, Color.white, size, center, 401);
            overlayText.sortingOrder = 402;
            if (!hasDetail) return;
            var d = ShapeFactory.MakeText(overlay.transform, "Detail", detail, overlayText.fontSize, overlayText.color,
                new Vector3(0, center.y - size.y / 2f - 0.15f - 1.4f, 0), 402, new Vector2(16f, 2.8f), FontStyles.Bold);
            d.alignment = TextAlignmentOptions.Top;
        }

        IEnumerator GameOver(bool won)
        {
            state = State.Busy;
            ClearHover();
            yield return new WaitForSeconds(0.4f);
            bool runWon = won && RunState.Current != null && RunState.Current.type == NodeType.Boss;
            int goldGain = 0;
            EquipmentData loot = null;
            if (won && !runWon)
            {
                RunState.PartyHp = party.hp;
                RunState.PartyMaxHp = party.maxHp;
                if (RunState.Sanity != null)
                    for (int i = 0; i < heroes.Length; i++)
                    {
                        RunState.Sanity[i] = heroes[i].sanity / maxSanity;
                        RunState.Insane[i] = heroes[i].insane;
                    }
                goldGain = GameRng.Range(goldMin, goldMax + 1);
                bool elite = RunState.Current?.type == NodeType.Elite;
                if (elite) { goldGain *= 2; RunState.PendingChest = true; }
                RunState.EarnGold(goldGain);
                RunState.Stats.battlesWon++;
                if (elite) RunState.Stats.elitesWon++;
                if (GameRng.Value < (elite ? eliteGearDropChance : gearDropChance))
                    loot = EquipmentLibrary.Pick(1, elite ? eliteGearDropTiers : gearDropTiers)[0];
            }
            var result = default(GameUI.RunSummary.Result);
            bool runOver = !won || runWon;
            if (runOver)
            {
                if (runWon) RunState.Stats.battlesWon++;
                result = GameUI.RunSummary.Result.Capture(runWon);   // chụp số liệu trước khi Clear xoá run
                if (RunState.Active) { RunState.Clear(); RunState.DeleteSave(); } // thua hoặc hạ Boss → lần về map sau sinh run mới (mở thẳng scene test thì không đụng file lưu)
            }

            Sfx.Play(won ? Sfx.Victory : Sfx.Defeat);
            overlay.SetActive(true);
            string detail = won && !runWon
                ? $"<size=50%><color=#FFD24D>+{goldGain} Gold</color></size>" +
                  (RunState.PendingChest ? "\n<size=40%>A chest awaits on the map</size>" : "") +
                  (loot != null ? $"\n<size=40%>Loot: <color=#{ColorUtility.ToHtmlStringRGB(loot.TierColor)}>{loot.name}</color></size>" : "") +
                  "\n<size=40%>Click to return to the map</size>"
                : "";
            overlayText.color = won ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.35f);
            ShowEndText(runWon ? "RUN COMPLETE" : won ? "VICTORY" : "DEFEAT", detail, won ? (runWon ? "run_complete" : "victory") : "defeat");
            yield return new WaitForSeconds(runOver ? 1.4f : 0.5f);
            if (runOver)
            {
                state = State.Over;
                GameUI.RunSummary.Show(result, LeaveCombat, () => SceneManager.LoadScene(GameUI.PauseMenu.MenuScene));
                yield break;
            }
            if (won && !runWon)
            {
                // Thưởng sau trận: chọn 1 trong 3 lá (hoặc bỏ), rồi tới đồ rơi nếu có
                lootOpen = true;
                var panel = MapPanel.Spawn();
                void Finish()
                {
                    lootOpen = false;
                    RunState.Save(); // lưu sau khi nhận xong thưởng, thoát giữa chừng = đánh lại trận
                    Destroy(panel.gameObject);
                }
                panel.OpenCardReward(() =>
                {
                    if (loot != null) panel.OpenLoot(loot, Finish);
                    else Finish();
                });
            }
            state = State.Over;
        }
    }
}
