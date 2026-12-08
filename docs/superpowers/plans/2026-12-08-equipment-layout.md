# Equipment Screen Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Lay out the Equipment screen as three aligned rows (hero button | square icon frame | description frame).

**Architecture:** `GearSlotView` gets a `fixedLayout` flag that skips its auto-layout. A one-off editor script rebuilds the three slot rows inside `Resources/UI/EquipmentScreen.prefab` and realigns the other elements. The script is deleted once the prefab is saved. `EquipmentScreen.cs` does not change.

**Tech Stack:** Unity 6000.5.8f1, uGUI, TextMeshPro, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-08-equipment-layout-design.md`

## Global Constraints

- Shop, Chest and wearer-chooser slots must not change: `fixedLayout` defaults to `false`.
- No behaviour change in `EquipmentScreen.cs`.
- Coordinates use the 1920×1080 reference. Every element sits under `Canvas/Page`, with centre anchors and pivots.
- Batch Unity is `D:/Unity/6000.5.8f1/Editor/Unity.exe` and the Editor must be closed. After every batch run, `git checkout ProjectSettings/` (it was clean before).
- No commits: the user hasn't asked for any.

## Layout values (decided)

| Element (under Page) | pos (x, y) | size |
|---|---|---|
| Kael / Brann / Lyra buttons | (−550, 150 / −10 / −170) | 300×140 (unchanged) |
| Slot0 / Slot1 / Slot2 (GearSlotView, no Image) | (190, 150 / −10 / −170) | 1020×140 |
| ↳ Socket (Image, = `border`) / SocketInner / Icon | (−440, 0) | 140 / 130 / 100 square |
| ↳ Border / Inner (description frame) | (80, 0) | 860×140 / 850×130 |
| ↳ Slot / Name / Stats text | x 80, w 796 (PadX 32). Rows from the content height 88 (PadY 26) split 0.26 / 0.34 / rest, as in `GearSlotView.Layout` | |
| HeroName / HeroRole | (190, 300) / (190, 245) | 1020 wide |
| Total | (190, −325) | 1020×140 |
| Title, Close | unchanged | |

Name the icon frame `Socket`, never anything containing `Icon`: `DungeonTheme.Keep` skips skinning for any name that contains "Icon".

## Review Focus

- A long name, or stats with a set line, could overflow the description frame. Texts must auto-size (Task 1 test asserts `enableAutoSizing`).
- An empty slot must show the faded slot icon in a grey socket (screenshot in Task 2).
- Shop/Chest slots must keep auto-layout (the existing `GearSlot_IconAndTextInsideFrame…` test must stay green).
- The socket must get the bronze skin, not stay a plain rectangle (Task 2 test skins the prefab and checks `Socket` has a sprite).
- With several sets active, the Total text must not run into Close (screenshot in Task 2 with 2 sets equipped).

---

### Task 1: `GearSlotView.fixedLayout`

**Files:**
- Modify: `Assets/Scrips/UI/GearSlotView.cs` (field + start of `Layout()`)
- Test: `Assets/Scrips/Editor/DungeonThemeTests.cs` (next to `GearSlot_IconAndTextInsideFrame…`)

**Interfaces:**
- Produces: `public bool fixedLayout;` on `GearSlotView`. When it is true, `Layout()` leaves every child RectTransform where the prefab put it and only calls `FitText` on the non-null texts.

- [ ] **Step 1: Write the failing test** `GearSlot_FixedLayout_KeepsPrefabPositions_StillAutoSizesText`. Use the same setup as the existing gear test (root 1020×140). Set `v.fixedLayout = true`, icon at (−440,0) size 100×100, `nameText` at (80,6) size 796×30. Call `Show(null, EquipSlot.Weapon)`. Assert the icon and name positions and sizes are unchanged, and that `v.nameText.enableAutoSizing` is true.
- [ ] **Step 2: Run** `Unity.exe -batchmode -projectPath D:/Unity/Game -runTests -testPlatform EditMode -testFilter DungeonThemeTests -testResults <scratch>/t1.xml`. Expected: it fails to compile (`fixedLayout` does not exist yet).
- [ ] **Step 3: Implement** the field (with a one-line Vietnamese comment, like the rest of the file) and the early return in `Layout()`, after `laidOut = true`.
- [ ] **Step 4: Run** the same command. Expected: every `DungeonThemeTests` test passes, including the old gear-slot test.

### Task 2: Rebuild the Equipment prefab

**Files:**
- Create, then delete: `Assets/Scrips/Editor/EquipmentLayoutBuilder.cs` (static `Build()` and `Capture()`)
- Modify: `Assets/Resources/UI/EquipmentScreen.prefab`
- Test: `Assets/Scrips/Editor/EquipmentTests.cs`

**Interfaces:**
- Consumes: `GearSlotView.fixedLayout` (Task 1).

- [ ] **Step 1: Write the failing test** `EquipmentPrefab_RowsAlignWithHeroes_SocketLeftOfDescription`. Instantiate `Resources.Load<GameObject>("UI/EquipmentScreen")` and call `DungeonTheme.Skin` on it. For i = 0..2, assert:
  - `Page/{Kael,Brann,Lyra}[i]`.y == `Page/Slot{i}`.y, and the y step between rows is 160.
  - The view has `fixedLayout` set and `v.border == Socket.Image`.
  - `Socket` is square, and its right edge is less than the left edge of `Border`.
  - `v.icon` sits inside the Socket bounds.
  - The Slot/Name/Stats texts sit inside the Border bounds, shrunk by PadX/PadY.
  - `Socket.Image.sprite != null` (the skin was applied).
  - The block is centred: the left edge of the hero buttons is −700 and the right edge of `Border` is 700.

  Destroy the instance in teardown.
- [ ] **Step 2: Run** with `-testFilter EquipmentTests`. Expected: FAIL (there is no `Socket` yet).
- [ ] **Step 3: Write `Build()`.** Use `PrefabUtility.LoadPrefabContents`. Per slot: keep the existing `Border` and `Inner` as the description frame, add `Socket` and `SocketInner` Images (default grey, no sprite) before `Icon` in sibling order, and set every value in the table above. Set `v.fixedLayout = true` and `v.border = Socket`. Move HeroName, HeroRole, Total and the hero buttons. Then `SaveAsPrefabAsset` and `UnloadPrefabContents`. Run it with `-batchmode -quit -executeMethod EquipmentLayoutBuilder.Build -logFile <scratch>/build.log`.
- [ ] **Step 4: Run** the `EquipmentTests` and `DungeonThemeTests` filters. Expected: all pass.
- [ ] **Step 5: Screenshot with `Capture()`.** Instantiate the prefab and switch the Canvas to ScreenSpaceCamera with a new camera. Equip Kael with Dancer's Blade + Watch Coat (Legs left empty, so 2 sets show). Invoke the private `Start` and then `Open` via reflection. Render to a 1920×1080 RenderTexture and save `<scratch>/equipment.png`. Open the image and check four things:
  - the rows line up;
  - the socket is tinted by tier;
  - the empty Legs socket shows a faded icon;
  - the Total text does not touch Close.
- [ ] **Step 6: Delete** `EquipmentLayoutBuilder.cs` and its `.meta`. Run `git checkout ProjectSettings/`, then `git status` and confirm that only the prefab, the two test files, `GearSlotView.cs` and the docs changed.
