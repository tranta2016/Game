# Epiphany cho Brann và Lyra — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Thêm 3 hiệu ứng lá bài mới (Weak, sát thương theo Block, giảm Sanity người căng nhất) và 27 biến thể Epiphany cho Brann + Lyra.

**Architecture:** Hiệu ứng mới là field trên `CardData`, xử lý trong `CombatManager.PlayCard`, mô tả trong `CardData.Describe`. Biến thể là dữ liệu thêm vào `CardLibrary.Variants`; Rest/Smith/hồi phục INSANE tự dùng.

**Tech Stack:** Unity 6000.5.8f1, C#, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-11-27-brann-lyra-epiphany-design.md` (bảng biến thể và số liệu nằm ở đó — chép đúng).

## Global Constraints
- Không commit: repo đang có nhiều thay đổi chưa commit của người dùng; người dùng tự commit.
- Mọi đòn từ `blockDamage` vẫn cộng `party.strength + RunState.GearOf(owner).Damage` như đòn thường.
- Text trên lá bằng tiếng Anh, cùng giọng với các dòng hiện có trong `Describe`.
- Chạy test (Editor phải đang tắt project): `"D:/Unity/6000.5.8f1/Editor/Unity.exe" -batchmode -projectPath "D:/Unity/Game" -runTests -testPlatform EditMode -testFilter CardEpiphanyTests -testResults <scratch>/results.xml -logFile <scratch>/test.log` rồi đọc `results.xml`.

## Review Focus
- Body Slam lúc 0 Block → chỉ gây Strength + vũ khí, không âm, không lỗi.
- Lá có Weak đánh chết mục tiêu → không gây Weak lên quái đã chết.
- Soothe khi người căng nhất đang INSANE và Sanity ≤ 30 → hồi phục như thường (Free Ult + Epiphany).
- Guard trên tay bừng tỉnh thành Deterrent (đổi sang chọn mục tiêu) → kéo thả phải chuyển sang kiểu nhắm quái.
- Body Slam ở Shop/Rest (`Describe(0, 0)`) → ghi luật, không ghi "Deal 0 damage". Test ở Task 1.

---

### Task 1: Ba hiệu ứng mới

**Files:**
- Modify: `Assets/Scrips/Combat/CardData.cs` (field, `DamageAt`, `Describe`)
- Modify: `Assets/Scrips/Combat/CardObject.cs:97-101` (`RefreshText`)
- Modify: `Assets/Scrips/Combat/CombatManager.cs` (`PlayCard` ~680-756, `RefreshUi` ~1322)
- Test: `Assets/Scrips/Editor/CardEpiphanyTests.cs`

**Interfaces:**
- Produces trên `CardData`: `public int weak;` `public bool blockDamage;` `public int sanityTop;`
- `public int DamageAt(int combo, int partyBlock = 0)` — `blockDamage` thì trả `partyBlock`, không thì như cũ.
- `public string Describe(int teamStrength, int bonusBlock = 0, int combo = -1, int partyBlock = -1)` — `partyBlock < 0` = ngoài trận.
- `CardObject.RefreshText(int teamStrength, int bonusBlock = 0, int combo = -1, int partyBlock = -1)`.

- [ ] **Step 1: Viết test fail**

```csharp
[Test]
public void BlockDamage_UsesPartyBlock_AndDescribesRuleOutsideCombat()
{
    var slam = new CardData { title = "Body Slam", type = CardType.Attack, blockDamage = true };
    Assert.AreEqual(0, slam.DamageAt(0, 0));
    Assert.AreEqual(17, slam.DamageAt(3, 17));        // Combo không ảnh hưởng
    StringAssert.Contains("equal to your Block", slam.Describe(0, 0));
    StringAssert.Contains("19", slam.Describe(2, 0, 0, 17)); // 17 Block + 2 Strength (số có thẻ <color>)
}

[Test]
public void WeakAndSanityTop_AreDescribed()
{
    StringAssert.Contains("Apply 1 Weak to ALL enemies", new CardData { weak = 1, hitAll = true }.Describe(0));
    StringAssert.Contains("Apply 2 Weak.", new CardData { weak = 2 }.Describe(0));
    StringAssert.Contains("most stressed hero's Sanity by 30", new CardData { sanityTop = 30 }.Describe(0));
}
```

- [ ] **Step 2: Chạy test → FAIL** (lỗi biên dịch: chưa có `blockDamage`, `weak`, `sanityTop`).

- [ ] **Step 3: Thêm field, `DamageAt`, `Describe`**
  `Describe`: dòng sát thương hiện khi `damage > 0 || blockDamage`; `blockDamage` ngoài trận ghi `"Deal damage equal to your Block"` (+ " to ALL enemies" nếu hitAll), trong trận ghi số như đòn thường dùng `DamageAt(c, partyBlock) + teamStrength`. Weak: `"Apply {weak} Weak"` + `" to ALL enemies"` nếu hitAll + `"."`. sanityTop: `"Reduce the most stressed hero's Sanity by {sanityTop}."`.

- [ ] **Step 4: Nối vào trận**
  - `RefreshText` thêm `partyBlock`, chuyển tiếp vào `Describe`; `RefreshUi` truyền `party.block`.
  - `PlayCard`: `dmg = d.DamageAt(combo, party.block)`; vòng đánh chạy khi `d.damage > 0 || d.blockDamage`. Sau phần sát thương: nếu `d.weak > 0` gọi `ApplyWeak(d.weak)` lên mọi quái còn sống (hitAll) hoặc `target` nếu còn sống. Nếu `d.sanityTop > 0`: chọn hero có `sanity` lớn nhất (hoà → index nhỏ hơn) rồi `ReduceSanity(h, d.sanityTop)`.

- [ ] **Step 5: Chạy test → PASS** (cả test cũ).

### Task 2: 27 biến thể

**Files:**
- Modify: `Assets/Scrips/Combat/CardData.cs` (`Variants`, ~188-214)
- Test: `Assets/Scrips/Editor/CardEpiphanyTests.cs`

**Interfaces:**
- Consumes: field `weak`, `blockDamage`, `sanityTop` từ Task 1; helper `Ep(from, card)` có sẵn.

- [ ] **Step 1: Sửa test cũ thành cho mọi nhân vật**
  Đổi `EveryKaelStarterCardHasThreeVariants_AndVariantsCannotAwakenAgain` → `EveryStarterCardHasThreeVariants_AndVariantsCannotAwakenAgain`: lặp `Hero.Kael, Hero.Brann, Hero.Lyra`, giữ các assert hiện có, thêm `Assert.AreEqual(c.owner, x.owner, x.title)`. Bỏ `Assert.IsNull(CardLibrary.Epiphanies(CardLibrary.Guard()))`, thay bằng `Assert.IsNull(CardLibrary.Epiphanies(CardLibrary.Dread(Hero.Brann, 30, 2)))`.

```csharp
[Test]
public void SpecVariants_HaveNewEffects()
{
    var bash = CardLibrary.Epiphanies(CardLibrary.ShieldBash());
    Assert.IsTrue(bash.Exists(v => v.title == "Body Slam" && v.blockDamage));
    var deterrent = CardLibrary.Epiphanies(CardLibrary.Guard()).Find(v => v.title == "Deterrent");
    Assert.AreEqual(TargetMode.SingleEnemy, deterrent.target);
    Assert.AreEqual(1, deterrent.weak);
    var soothe = CardLibrary.Epiphanies(CardLibrary.FocusMind()).Find(v => v.title == "Soothe");
    Assert.AreEqual(30, soothe.sanityTop);
    var burst = CardLibrary.Epiphanies(CardLibrary.ManaSurge()).Find(v => v.title == "Mana Burst");
    Assert.AreEqual(CardType.Power, burst.type);
    Assert.AreEqual(2, burst.energy);
}
```

- [ ] **Step 2: Chạy test → FAIL** (Brann/Lyra trả `null`).

- [ ] **Step 3: Thêm 9 mục vào `Variants`** theo đúng bảng trong spec (tên, cost, số). Loại lá: giữ loại của lá gốc, trừ Mana Burst = Power. Target: lá có sát thương đơn mục tiêu hoặc Weak đơn mục tiêu = `SingleEnemy`, còn lại `None`. "+1 Combo" = `addCombo = 1`; "Combo N+: …" = `comboMin` + `comboDraw`/`comboEnergy`; "cả đội −X Sanity" = `sanityAll`.

- [ ] **Step 4: Chạy test → PASS** (toàn bộ `CardEpiphanyTests`).
