# Ultimate Portrait Buttons Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the 3 combat Ultimate buttons into hero portraits, with a grey veil when not usable and a status badge.

**Architecture:** Only `CombatManager.cs` changes. `BuildUltimateBar` builds, per hero, a frame (`Ult_<Hero>`, the existing `ultButtons[i]` plate and hit box). Under it go `Face` (portrait), `Veil` (grey square) and `Badge` (dark plate). The existing `ultTexts[i]` becomes the badge text. `RefreshUltBar` toggles the veil, the face tint and the frame colour, and writes the badge text. The pulse in `Update` scales the frame, so its children follow.

**Tech Stack:** Unity 6000.5.8f1, SpriteRenderer + TextMeshPro world-space HUD, NUnit play tests via `CombatTestBase`.

**Spec:** `docs/superpowers/specs/2026-12-08-ultimate-portrait-buttons-design.md`

## Global Constraints

- No rule changes: `CanUseUlt`, `UltCost`, FREE/LOCKED and the click handling stay as they are.
- No new assets, shaders or import-setting changes.
- Batch Unity is `D:/Unity/6000.5.8f1/Editor/Unity.exe` with the Editor closed. Run `git checkout ProjectSettings/` after every batch run.
- No commits: the user hasn't asked for any.

## Decided values

- Frame: `ShapeFactory.Plate`, 0.94×0.94 at the old position (x −8.2, same y). Colour `HeroInfo.Color` when usable, `DungeonTheme.Stone` otherwise. Order 50.
- Face: child of the frame, portrait fitted uniformly into 0.84×0.84, as `HeroUnit.BuildPortrait` does. Order 51. Tint white when usable, `(0.55, 0.55, 0.55)` otherwise. With no portrait, use `ShapeFactory.Circle` in the hero colour.
- Veil: child of the frame, `ShapeFactory.Square` 0.84×0.84, colour `(0.32, 0.32, 0.35, 0.55)`, order 52. Enabled only when not usable.
- Badge: child of the frame, Plate 0.84×0.24 at y −0.30, colour `(0.06, 0.05, 0.05, 0.9)`, order 53. Badge text (`ultTexts[i]`, reparented under the frame) is 0.84×0.24 at the same spot, font 1.6, bold, order 54.
- Badge copy: `<color=#E080FF>LOCKED</color>` / `<color=#FFD24A>FREE</color>` / `{UltCost(i):0.##}`. No name.
- Hint copy: "Click a glowing hero portrait on the left to unleash their Ultimate."
- `RefreshUltBar` becomes `internal` so the test can call it (`InternalsVisibleTo` already covers the Editor assembly).

## Review Focus

- A missing portrait must not throw (fallback circle). Covered by the null check, not by a test, because every hero has a portrait.
- The pulse must not scale the badge text twice: the text is now a child of the frame, so `Update` must stop scaling `ultTexts[i]` separately.
- After a free Ultimate is used, or when a hero goes insane mid-turn, the veil, tint and badge must update on the next refresh. Test the LOCKED and FREE states.
- The hit box must match the new 0.94 square: the collider is sized from `ultButtons[i].size` after it is created.
- The badge must not hide most of the face: it sits on the bottom 0.24 of 0.84.

---

### Task 1: Portrait Ultimate buttons

**Files:**
- Modify: `Assets/Scrips/Combat/CombatManager.cs` (`BuildUltimateBar` ~412-448, `RefreshUltBar` ~1309-1336, pulse in `Update` ~1424-1432, field block ~155-157)
- Create test: `Assets/Scrips/Editor/UltButtonPlayTests.cs` (`: CombatTestBase`)

**Interfaces:**
- Produces: GameObjects `UltimateBar/Ult_<Hero>/{Face,Veil,Badge}` and `internal void RefreshUltBar()`.

- [ ] **Step 1: Write the failing test** `UltButton_PortraitDimmedUntilUsable_BadgeShowsCostFreeLocked` (`[UnityTest]`). `StartFight(() => CardLibrary.TeamDeck()[0])`, then for Kael (`Ult_Kael`):
  - With `cm.ultPoints = 0` and a refresh: the `Face` sprite is `ArtLibrary.Portrait(Hero.Kael)`, `Veil.enabled`, `Face.color.r < 1`, the badge text is not empty and doesn't contain "Kael".
  - With `cm.ultPoints = 5` and a refresh: `!Veil.enabled`, `Face.color == Color.white`, and the frame colour is `HeroInfo.Color(Hero.Kael)`.
  - With `heroes[0].insane = true` and a refresh: the badge contains "LOCKED". Then `insane = false; freeUlt = true; ultPoints = 0` and a refresh: the badge contains "FREE" and `!Veil.enabled`.
- [ ] **Step 2: Run** `Unity.exe -batchmode -projectPath D:/Unity/Game -runTests -testPlatform EditMode -testFilter UltButtonPlayTests -testResults <ws>/t1.xml -logFile <ws>/t1.log`. Expected: it fails to compile (`RefreshUltBar` is inaccessible) or FAILs (no `Face`).
- [ ] **Step 3: Implement** the values above. Add fields `SpriteRenderer[] ultFaces, ultVeils`. Drop the separate `ultTexts` scale in `Update`.
- [ ] **Step 4: Run** the same command. Expected: PASS. Then run the full EditMode suite. Expected: the only failure is the known `MapGeneratorTests.Act1HasSts2Structure`.
- [ ] **Step 5: Screenshot check.** Use a throwaway editor or play-test capture of combat. Check that the faces are visible, the dimmed ones look grey, the badge is readable and nothing overlaps the Ultimate bar. Delete the helper afterwards.
