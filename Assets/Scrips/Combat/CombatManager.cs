using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using RunMap;

namespace Combat
{
    /// <summary>
    /// Điều khiển cả trận đấu bài: tổ đội 3 người (máu chung, sanity riêng), bộ bài chung,
    /// lượt chơi, năng lượng, kéo thả bài, Ultimate riêng từng người và giao diện.
    /// Chỉ cần gắn script này vào một GameObject trống trong scene là chạy.
    /// </summary>
    public class CombatManager : MonoBehaviour
    {
        enum State { PlayerTurn, Busy, EnemyTurn, Over }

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
        [SerializeField] float sanityPerUnblocked = 3f;     // mỗi điểm sát thương lọt qua Block
        [SerializeField] float sanityPerBlocked = 1.75f;    // mỗi điểm sát thương bị Block chặn
        [SerializeField] float dreadRelief = 30f;           // lá Dread giảm 30% của sanity tối đa
        [SerializeField] int dreadHoldPenalty = 2;          // mất máu cho mỗi lá Dread giữ cuối lượt

        [Header("Quái")]
        [SerializeField] Sprite enemySpriteA;
        [SerializeField] Sprite enemySpriteB;
        [Tooltip("Để trống = dùng enemySpriteA")]
        [SerializeField] Sprite bossSprite;
        [SerializeField] float weakMultiplier = 0.75f;
        [SerializeField] float floorScaling = 0.15f;   // +15% HP/sát thương mỗi tầng
        [SerializeField] float bossMultiplier = 1.5f;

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

        [Header("Run")]
        [SerializeField] string mapScene = "Map";
        [SerializeField] int goldMin = 15;
        [SerializeField] int goldMax = 25;
        [SerializeField] float playLineY = -1.6f;  // kéo bài không cần mục tiêu lên trên vạch này để đánh

        State state = State.Busy;
        Camera cam;

        Party party;
        HeroUnit[] heroes;
        readonly List<Enemy> enemies = new List<Enemy>();
        CardData[] dreadCards;

        readonly List<CardData> drawPile = new List<CardData>();
        readonly List<CardData> discardPile = new List<CardData>();
        readonly List<CardObject> hand = new List<CardObject>();
        int energy;
        int turn;
        float ultPoints;

        // Kéo thả
        CardObject hovered, dragging;
        Enemy aimedEnemy;
        readonly List<SpriteRenderer> arrowDots = new List<SpriteRenderer>();
        SpriteRenderer arrowHead;

        // Giao diện
        TextMeshPro energyText, drawText, discardText, bannerText, endTurnText;
        // Sprite UI (Resources/UI/Combat). null = dùng hình khối cũ
        SpriteRenderer bannerBg;
        static readonly Vector2 BannerBox = new Vector2(9f, 1.7f);
        static readonly Vector2 PileBox = new Vector2(1.25f, 1.25f);
        SpriteRenderer endTurnBg;
        Collider2D endTurnHitbox;
        GameObject overlay;
        TextMeshPro overlayText;
        // Nhân vật và quái đứng trên mép trước sàn đá của ảnh nền
        const float FloorY = -2.5f, UnitScale = 1.5f;
        static readonly Vector2 HeroSize = new Vector2(1.4f, 1.9f) * UnitScale;
        Vector3 energyPos = new Vector3(0f, -5.2f, 0);          // số năng lượng sát mép đáy, dưới dòng mô tả của lá bài
        Vector3 drawPilePos = new Vector3(-8.75f, -0.3f, 0);    // mép trái, ngang giữa (lùi vào để không bị cắt mép)
        Vector3 discardPilePos = new Vector3(8.75f, -0.3f, 0);  // mép phải, ngang giữa

        // Thanh Ultimate + 3 nút
        readonly List<SpriteRenderer> ultFills = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> ultSlots = new List<SpriteRenderer>();
        const float UltSegH = 0.55f, UltSegW = 0.42f, UltGap = 0.08f;
        readonly SpriteRenderer[] ultButtons = new SpriteRenderer[HeroInfo.Count];
        readonly BoxCollider2D[] ultHitboxes = new BoxCollider2D[HeroInfo.Count];
        readonly TextMeshPro[] ultTexts = new TextMeshPro[HeroInfo.Count];

        void Start()
        {
            cam = Camera.main;
            ShapeFactory.MakeBackground(cam, GameArt.ArtLibrary.CombatBackground);
            if (RunState.Active) RunState.ResumeScene = SceneManager.GetActiveScene().name; // Continue giữa trận = đánh lại trận này
            GameUI.EquipmentScreen.Spawn();
            dreadCards = new CardData[HeroInfo.Count];
            for (int i = 0; i < HeroInfo.Count; i++)
                dreadCards[i] = CardLibrary.Dread((Hero)i, dreadRelief, dreadHoldPenalty);

            BuildBoard();
            BuildHud();
            BuildArrow();

            drawPile.AddRange(RunState.Deck != null ? RunState.Deck.ConvertAll(c => c.Clone()) : CardLibrary.TeamDeck());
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
                heroes[i] = h;
                party.heroes[i] = h;
            }

            var type = RunState.Current?.type ?? NodeType.Combat;
            // +15% HP & sát thương mỗi tầng, tính trên thang 9 tầng của map cũ (boss ×2.35).
            // Map Act 1 giờ dài 17 tầng nên quy đổi theo tiến độ trong Act để boss vẫn mạnh như cũ.
            int floor = RunState.Current?.floor ?? 0;
            int bossFloor = RunState.Map != null ? RunState.Map.floors.Count - 1 : 9;
            float m = 1f + floorScaling * 9f * floor / Mathf.Max(1, bossFloor);
            if (type == NodeType.Boss)
            {
                var boss = SpawnEnemy("Slime King", Mathf.RoundToInt(120 * m * bossMultiplier), new Color(0.9f, 0.7f, 0.2f),
                    bossSprite != null ? bossSprite : enemySpriteA, new Vector3(4.7f, 0, 0),
                    Scaled(m, Intent.Attack(10), Intent.Defend(15), Intent.Attack(4, 3)), new Vector2(4f, 3.4f));
                boss.phase2 = Scaled(m, Intent.Buff(3), Intent.Attack(16), Intent.Attack(6, 3), Intent.Defend(10));
                enemies.Add(boss);
                return;
            }
            if (type == NodeType.Elite)
            {
                enemies.Add(SpawnEnemy("Elder Slime", Mathf.RoundToInt(75 * m), new Color(0.55f, 0.28f, 0.7f), enemySpriteA,
                    new Vector3(4.7f, 0, 0), Scaled(m, Intent.Buff(3), Intent.Attack(14), Intent.Defend(12), Intent.Attack(6, 3)),
                    new Vector2(3.4f, 2.9f)));
                return;
            }
            enemies.Add(SpawnEnemy("Moss Slime", Mathf.RoundToInt(30 * m), new Color(0.45f, 0.75f, 0.3f), enemySpriteA,
                new Vector3(2.0f, 0, 0), Scaled(m, Intent.Attack(6), Intent.Defend(6), Intent.Attack(3, 2))));
            enemies.Add(SpawnEnemy("Ember Slime", Mathf.RoundToInt(24 * m), new Color(0.85f, 0.35f, 0.25f), enemySpriteB,
                new Vector3(6.5f, 0, 0), Scaled(m, Intent.Buff(2), Intent.Attack(7), Intent.Attack(5))));
        }

        /// <summary>Nhân sát thương/Block theo tầng; Buff giữ nguyên vì Strength đã cộng dồn mỗi lần.</summary>
        static List<Intent> Scaled(float m, params Intent[] intents)
        {
            var list = new List<Intent>(intents);
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                if (it.type != IntentType.Buff) it.value = Mathf.RoundToInt(it.value * m);
                list[i] = it;
            }
            return list;
        }

        /// <summary>Block/Heal là chỉ số chung của đội nên hiệu ứng hiện trên cả 3 người.</summary>
        void PartyFx(System.Action<Vector3> fx)
        {
            foreach (var h in heroes) fx(h.transform.position);
        }

        Enemy SpawnEnemy(string name, int hp, Color color, Sprite sprite, Vector3 pos, List<Intent> pattern, Vector2? size = null)
        {
            var s = (size ?? new Vector2(2f, 1.7f)) * UnitScale;
            var go = new GameObject(name);
            go.transform.position = new Vector3(pos.x, FloorY + s.y / 2f, 0); // đáy thân chạm sàn
            var e = go.AddComponent<Enemy>();
            e.weakMultiplier = weakMultiplier;
            e.Setup(name, hp, color, sprite, s, pattern);
            return e;
        }

        void BuildHud()
        {
            var hud = new GameObject("HUD").transform;

            // Năng lượng
            // Số lớn giữa đáy, nằm trên các lá bài thường nhưng dưới lá đang được chọn/kéo
            energyText = ShapeFactory.MakeText(hud, "EnergyText", "", 5f, GameUI.DungeonTheme.Torch,
                energyPos, 90, new Vector2(3f, 1.2f), FontStyles.Bold);
            // Không còn nền: viền đen để số vẫn đọc được khi đè lên lá bài
            energyText.outlineWidth = 0.25f;
            energyText.outlineColor = Color.black;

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

            // Nút kết thúc lượt
            // Nút tròn lớn góc dưới phải
            var btnPos = new Vector3(8.35f, -4.25f, 0);
            ShapeFactory.MakeSprite(hud, "EndTurnRing", ShapeFactory.Circle, GameUI.DungeonTheme.Bronze,
                new Vector2(1.75f, 1.75f), btnPos, 49);
            endTurnBg = ShapeFactory.MakeSprite(hud, "EndTurnButton", ShapeFactory.Circle, GameUI.DungeonTheme.Ember,
                new Vector2(1.6f, 1.6f), btnPos, 50);
            endTurnHitbox = endTurnBg.gameObject.AddComponent<CircleCollider2D>();
            endTurnText = ShapeFactory.MakeText(hud, "EndTurnText", "END", 4f, Color.white,
                btnPos, 51, new Vector2(1.6f, 0.8f), FontStyles.Bold);

            BuildUltimateBar(hud);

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

            for (int i = 0; i < segments; i++)
            {
                float cy = bottom + UltSegH / 2f + i * (UltSegH + UltGap);
                ultSlots.Add(ShapeFactory.MakeSprite(root, $"Slot{i}", ShapeFactory.Square, new Color(0.14f, 0.12f, 0.11f),
                    new Vector2(UltSegW, UltSegH), new Vector3(x, cy, 0), 51));
                ultFills.Add(ShapeFactory.MakeSprite(root, $"Fill{i}", ShapeFactory.Square, GameUI.DungeonTheme.Ember,
                    new Vector2(UltSegW, UltSegH), new Vector3(x, cy, 0), 52));
            }

            // 3 nút: Kael trên cùng, Brann giữa, Lyra dưới
            float btnH = (totalH - 2 * 0.12f) / 3f;
            float btnX = -8.2f;
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                float cy = bottom + totalH - btnH / 2f - i * (btnH + 0.12f);
                var pos = new Vector3(btnX, cy, 0);
                ultButtons[i] = ShapeFactory.MakeSprite(root, $"Ult_{(Hero)i}", ShapeFactory.Plate, Color.gray,
                    new Vector2(1.3f, btnH), pos, 50);
                ultHitboxes[i] = ultButtons[i].gameObject.AddComponent<BoxCollider2D>();
                ultHitboxes[i].size = ultButtons[i].size;
                ultTexts[i] = ShapeFactory.MakeText(root, $"UltText_{(Hero)i}", "", 2.1f, Color.white,
                    pos, 51, new Vector2(1.3f, btnH), FontStyles.Bold);
            }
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
            party.ClearBlock();
            energy = maxEnergy;
            yield return ShowBanner(turn == 1 ? "Battle Start" : "Your Turn");
            AddUlt(ultPerTurn); // +1 mỗi lượt, kể cả lượt đầu
            yield return DrawTurnHand();
            state = State.PlayerTurn;
            RefreshUi();
        }

        void EndPlayerTurn()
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

            // Bỏ hết bài trên tay
            foreach (var c in hand.ToArray())
            {
                yield return DiscardCard(c, false);
                yield return new WaitForSeconds(0.05f);
            }

            yield return ShowBanner("Enemy Turn");

            foreach (var e in enemies)
            {
                if (e.IsDead) continue;
                e.ClearBlock();
                yield return EnemyAct(e);
                e.TickWeak();
                yield return new WaitForSeconds(0.25f);
                if (party.IsDead)
                {
                    yield return GameOver(false);
                    yield break;
                }
            }

            foreach (var e in enemies)
                if (!e.IsDead) e.RollIntent();

            yield return StartPlayerTurn();
        }

        IEnumerator EnemyAct(Enemy e)
        {
            var intent = e.current;
            switch (intent.type)
            {
                case IntentType.Attack:
                    for (int i = 0; i < Mathf.Max(1, intent.times); i++)
                    {
                        if (party.IsDead) break;
                        // Đánh ngẫu nhiên 1 người (kể cả người đang điên), không báo trước
                        var target = heroes[Random.Range(0, heroes.Length)];
                        yield return e.Lunge(target.transform.position);
                        CombatFx.Slash(target.transform.position);
                        var r = party.TakeHit(target, e.AttackDamage());
                        if (r.lost > 0) CombatFx.Shake(0.12f);
                        AddSanity(target, r.lost * sanityPerUnblocked + r.blocked * sanityPerBlocked);
                        yield return new WaitForSeconds(0.3f);
                    }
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

        void AddSanity(HeroUnit h, float amount)
        {
            amount *= 1f - RunState.GearOf(h.id).SanityResist; // kháng sanity từ áo + quần
            if (h.insane || amount <= 0) return; // đang điên thì không tăng thêm
            h.sanity = Mathf.Min(h.maxSanity, h.sanity + amount);
            FloatingText.Spawn(h.transform.position + Vector3.up * 1.4f, $"+{amount:0.#} Sanity",
                new Color(0.8f, 0.55f, 1f), 3f);
            if (h.sanity >= h.maxSanity - 0.001f)
            {
                h.insane = true;
                h.sanity = h.maxSanity;
                FloatingText.Spawn(h.transform.position + Vector3.up * 2f, "BREAKDOWN!", new Color(0.9f, 0.3f, 1f), 5f);
                RefreshHandCards();
            }
            h.Refresh();
            RefreshUi();
        }

        /// <summary>Giảm sanity. Người đang điên về 0 thì hồi phục và được Ultimate miễn phí.</summary>
        void ReduceSanity(HeroUnit h, float amount)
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
                RefreshHandCards();
            }
            h.Refresh();
            RefreshUi();
        }

        /// <summary>Lá của người đang điên hiển thị thành Dread; hồi phục thì trở lại lá gốc.</summary>
        CardData ShownFor(CardData baseCard) =>
            heroes[(int)baseCard.owner].insane ? dreadCards[(int)baseCard.owner] : baseCard;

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
                if (hand.Exists(c => (int)c.Base.owner == heroIdx)) continue;

                var candidates = new List<int>();
                for (int i = 0; i < drawPile.Count; i++)
                    if ((int)drawPile[i].owner == heroIdx) candidates.Add(i);
                if (candidates.Count == 0) continue; // không còn lá của người này trong chồng rút: bỏ qua

                int pick = candidates[Random.Range(0, candidates.Count)];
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
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ───────────────────────── Đánh bài ─────────────────────────

        bool CanAfford(CardData c) => c.cost <= energy;

        IEnumerator PlayCard(CardObject card, Enemy target)
        {
            state = State.Busy;
            var d = card.Shown;
            var hero = heroes[(int)d.owner];

            energy -= d.cost;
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
                if (d.damage > 0)
                {
                    for (int h = 0; h < Mathf.Max(1, d.hits); h++)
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
                            t.TakeDamage(d.damage + party.strength + RunState.GearOf(d.owner).Damage);
                        }
                        yield return new WaitForSeconds(0.15f);
                    }
                }
                if (d.damage == 0) CombatFx.Cast(hero.Visual);
                if (d.block > 0) { party.GainBlock(d.block + RunState.GearOf(d.owner).Block); PartyFx(CombatFx.Shield); }
                if (d.strength > 0) { party.GainStrength(d.strength); foreach (var h in heroes) CombatFx.Buff(h.transform.position, h.Visual); }
                if (d.heal > 0) { party.Heal(d.heal); PartyFx(CombatFx.Heal); }
                if (d.sanityAll > 0)
                    foreach (var h in heroes) ReduceSanity(h, d.sanityAll);
                if (d.energy > 0) energy += d.energy;
            }

            // Lá Power dùng một lần rồi mất (trừ khi đang là Dread)
            yield return DiscardCard(card, !d.isDebuff && d.type == CardType.Power);
            if (!d.isDebuff && d.draw > 0) yield return DrawCards(d.draw);

            HandleDeaths(true); // quái chết vì bài: +1 điểm Ultimate mỗi con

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
                    e.HideIntent();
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

        // ───────────────────────── Ultimate ─────────────────────────

        float UltCost(int i) => ultCosts != null && i < ultCosts.Length ? ultCosts[i] : ultMax;

        bool CanUseUlt(int i)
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

        void RefreshUltBar()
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
                ultButtons[i].color = usable ? HeroInfo.Color((Hero)i) : GameUI.DungeonTheme.Stone;
                string sub = h.insane ? "<color=#E080FF>LOCKED</color>"
                           : h.freeUlt ? "<color=#FFD24A>FREE</color>"
                           : $"{UltCost(i):0.##}";
                ultTexts[i].text = $"{HeroInfo.Name((Hero)i)}\n<size=80%>{sub}</size>";
            }
        }

        IEnumerator UseUltimate(int i)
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
                            t.TakeDamage(kaelDamagePerHit + party.strength + RunState.GearOf(Hero.Kael).Damage);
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

            h.SetCasting(false);
            HandleDeaths(false); // quái chết vì Ultimate không cho điểm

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
                    ultButtons[i].transform.localScale = Vector3.one * pulse;
                    ultTexts[i].transform.localScale = Vector3.one * pulse;
                }
            }

            if (GameUI.PauseMenu.IsOpen || GameUI.EquipmentScreen.IsOpen)
            {
                if (dragging != null) ClearHover(); // hủy kéo bài, tránh lần thả sau khi Resume đánh bài ra
                return;
            }
            var mouse = Mouse.current;
            if (mouse == null || cam == null) return;

            Vector3 mp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            mp.z = 0;

            if (state == State.Over)
            {
                // click vào nút uGUI (Equipment) không tính là "click để về map"
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (mouse.leftButton.wasPressedThisFrame && (es == null || !es.IsPointerOverGameObject()))
                {
                    SceneManager.LoadScene(mapScene);
                }
                return;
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
                    System.Linq.Enumerable.OrderBy(sorted, c => HeroSortOrder(c.Base.owner)),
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
            energyText.text = energy.ToString("00");
            drawText.text = drawPile.Count.ToString();
            discardText.text = discardPile.Count.ToString();

            bool myTurn = state == State.PlayerTurn;
            endTurnBg.color = myTurn ? GameUI.DungeonTheme.Ember : GameUI.DungeonTheme.Stone;
            endTurnText.text = myTurn ? "END" : "...";

            foreach (var c in hand)
            {
                var gear = RunState.GearOf(c.Shown.owner);
                c.RefreshText(party.strength + gear.Damage, gear.Block);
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

        IEnumerator GameOver(bool won)
        {
            state = State.Busy;
            ClearHover();
            yield return new WaitForSeconds(0.4f);
            bool runWon = won && RunState.Current != null && RunState.Current.type == NodeType.Boss;
            int goldGain = 0;
            if (won && !runWon)
            {
                RunState.PartyHp = party.hp;
                RunState.PartyMaxHp = party.maxHp;
                RunState.ResumeScene = mapScene; // đã thắng, Continue không đánh lại
                goldGain = Random.Range(goldMin, goldMax + 1);
                bool elite = RunState.Current?.type == NodeType.Elite;
                if (elite) { goldGain *= 2; RunState.PendingChest = true; }
                RunState.Gold += goldGain;
            }
            else RunState.Clear(); // thua hoặc hạ Boss → lần về map sau sinh run mới

            overlay.SetActive(true);
            overlayText.text = runWon ? "RUN COMPLETE\n<size=40%>Click to start a new run</size>"
                : won ? $"VICTORY\n<size=50%><color=#FFD24D>+{goldGain} Gold</color></size>\n<size=40%>Click to return to the map</size>"
                : "DEFEAT\n<size=40%>Click to start a new run</size>";
            overlayText.color = won ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.35f);
            yield return new WaitForSeconds(0.5f);
            state = State.Over;
        }
    }
}
