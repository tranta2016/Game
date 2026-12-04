# Prompt gen UI: theme Deep Dungeon (ChatGPT / GPT-image)

Theme giữ đúng màu đang có trong code (`Assets/Scrips/UI/DungeonTheme.cs`): đá xám, viền đồng, ánh đuốc cam.
Mọi prompt viết bằng tiếng Anh vì model gen ảnh hiểu tiếng Anh tốt nhất.

## Cách dùng

1. Mở **một chat mới** trong ChatGPT. Đính kèm 4 ảnh làm mẫu phong cách:
   `Assets/Art/Characters/Kael_Body.png`, `Brann_Body.png`, `Lyra_Body.png`, `Assets/Resources/Backgrounds/underdocks_1.png`.
2. Dán **Prompt gốc** (mục 0). Gen thử 1 món (vd nút ở mục 1.3), sửa tới khi ưng. Các ảnh sau gen **trong cùng chat** để giữ đồng bộ.
3. Mỗi ảnh = dán **template** của nhóm + **một dòng mô tả** trong bảng. Một ảnh một món (gen cả sheet thì AI hay lệch lưới).
4. ChatGPT chỉ ra 3 khổ: vuông 1024×1024, ngang 1536×1024, dọc 1024×1536. Khổ khác (16:9, banner) thì gen khổ ngang rồi cắt.
5. Ảnh hơi mờ: thu nhỏ bằng **Nearest Neighbor** về kích thước lưới ghi trong template (Aseprite / Photoshop), rồi phóng lại nếu cần.
6. Import vào Unity: Texture Type = Sprite (2D and UI), **Filter Mode = Point**, **Compression = None**.
7. Đặt file đúng chỗ ở cột "Gắn vào". Hầu hết **không cần sửa code**. Riêng mục 6 cần nối code.

**Sprite bị code tô màu** (khung lá bài theo màu hero, nút Ultimate, màu bậc trang bị): gen bản **xám sáng trung tính**,
Unity sẽ nhân màu lên. Prompt ở các mục đó đã ghi sẵn.

**Panel / nút uGUI** gán sprite vào `Image` trong prefab thì `DungeonTheme.Skin` bỏ qua Image đó.
Với nút, như vậy là mất luôn viền đồng, màu khi rê chuột và hiệu ứng `DungeonButtonFx`, nên kiểm tra lại cảm giác bấm.
Panel và nút phải đặt **Border** trong Sprite Editor (9-slice) và chọn `Image Type = Sliced`.

---

## 0. Prompt gốc (dán đầu chat)

```
You will generate UI assets for a 2D pixel-art roguelike deckbuilder. The attached images show the existing art style: match it.
Rules for EVERY image I ask for:
- Style: crisp hand-placed pixel art, 1-pixel dark outline (#191714), limited palette, hard pixel edges, no anti-aliasing, no blur, no smooth gradients (use dithering), no text unless I ask, no watermark, no signature.
- Setting: a classic deep dungeon. Old grey stone blocks, bronze fittings and rivets, warm torchlight. Mood: dark, warm, slightly ominous. Three heroes slowly losing their sanity.
- Palette (stay inside it): stone #332E2B, dark stone #191714, warm stone #544538, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, shadow #080505. Accent colors only when I name them: sanity purple #CC8CFF, gold #FFD14D, rare blue #59A6FF, epic purple #BF66FF.
- Light comes from the top-left: warm highlight on bronze edges, soft torch glow.
- Output: PNG with a transparent background, subject centered, nothing cut off, small even margin.
The heroes:
- Kael (swordsman): spiky black hair, long red scarf, brown leather armor, one steel shoulder plate, longsword.
- Brann (guardian): bearded, bronze plate armor, navy-blue tabard, blue kite shield with a gold cross, spiked mace.
- Lyra (mage): hood, silver-white hair, teal-green cloak, white robe, wooden staff with a glowing blue crystal.
Reply only "OK" and wait for my requests.
```

---

## 1. Khung giao diện (prefab uGUI, không cần code)

**Template T-UI** (khổ vuông):
```
Pixel-art UI element, drawn on a {GRID} pixel grid with hard pixels. Subject: {SUBJECT}.
It must work as a 9-slice sprite: decorated corners, plain straight edges that can stretch, flat simple center.
Perfectly symmetric, straight front view, no perspective, no text. Transparent outside the shape.
```

| # | File | GRID | SUBJECT | Gắn vào |
|---|------|------|---------|---------|
| 1.1 | `ui_panel.png` | 96×96 | large panel of dark grey stone blocks (#332E2B), bronze riveted corner brackets, thin bronze border line, flat calm center | Image nền của các trang trong prefab MainMenu, PauseMenu, MapPanel, EquipmentScreen |
| 1.2 | `ui_panel_inner.png` | 64×64 | recessed inset of dark stone (#191714) with an inner bevel shadow and a thin bronze hairline | Các Image tên `Inner` trong prefab |
| 1.3 | `ui_button.png` | 64×32 | rectangular button of warm stone (#544538), bronze rim with one rivet in each corner, subtle top highlight | Mọi `Button` trong prefab |
| 1.4 | `ui_slider_track.png` | 64×16 | long thin carved stone groove, dark inside, bronze end caps | Slider âm lượng: Background |
| 1.5 | `ui_slider_fill.png` | 64×16 | thin glowing ember line, torch orange (#FF942E) core fading to ember (#C74D1F) edges | Slider: Fill |
| 1.6 | `ui_slider_handle.png` | 24×24 | round bronze knob with a center rivet (no 9-slice needed) | Slider: Handle |

**Rương** (phòng Treasure, thưởng Elite, quà ở cửa đầu run; prefab MapPanel). Không cần 9-slice. Gen từng phần riêng, cùng góc nhìn chính diện:

| # | File | Prompt (dán sau Prompt gốc) | Gắn vào |
|---|------|------------------------------|---------|
| 1.7 | `chest_body.png` | `Pixel-art treasure chest BODY only (no lid), front view, dark wood planks, bronze bands and corner caps, a bronze lock plate in the middle, 48x32 pixel grid, transparent background.` | Image `Body` |
| 1.8 | `chest_lid.png` | `Pixel-art treasure chest LID only, matching a front-view chest body of dark wood with bronze bands, curved top, 48x20 pixel grid, transparent background.` | Image `Lid` |
| 1.9 | `chest_glow.png` | `Soft pixel-art light burst, warm gold (#FFD14D) rays spreading upward from the bottom center, dithered fade to transparent, 64x64 pixel grid.` | Image `Glow` |

**Đồng xu** (sự kiện The Coin Tosser). Đặt đúng đường dẫn là code tự dùng:

| # | File | Prompt |
|---|------|--------|
| 1.10 | `Assets/Resources/UI/Coin/coin_heads.png` | `Pixel-art bronze coin, front face, embossed radiant SUN with a calm face, worn rim, 32x32 pixel grid, transparent background.` |
| 1.11 | `Assets/Resources/UI/Coin/coin_tails.png` | `Pixel-art bronze coin, back face, embossed crescent MOON with stars, worn rim, same coin as before, 32x32 pixel grid, transparent background.` |

**Màn chính**:

| # | File | Prompt |
|---|------|--------|
| 1.12 | `logo.png` | `Pixel-art game logo with the text "[TÊN GAME]", heavy carved stone letters with bronze edging, warm torch glow behind, small cracks, transparent background, wide landscape.` |
| 1.13 | `menu_background.png` | `Pixel-art 16:9 background: the entrance of a deep stone dungeon, a big arched doorway into darkness, two wall torches casting warm orange light, stone stairs going down. Keep the center-left area darker and calm so menu buttons stay readable. No text.` (gen khổ ngang, cắt 16:9) |

> 1.12 và 1.13: prefab MainMenu có thể chưa có ô `Image` cho logo và nền, khi đó tự thêm một Image vào prefab rồi gán.
> Thay `[TÊN GAME]` bằng tên game. Hiện `productName` trong Project Settings vẫn là "Game".

---

## 2. Bản đồ (ArtLibrary, không cần code)

Mở `Assets/Resources/ArtLibrary.asset` rồi kéo sprite vào đúng ô.

| # | Ô ArtLibrary | Prompt |
|---|--------------|--------|
| 2.1 | `mapBackground` | `Pixel-art 16:9 background for a dungeon map screen: an old dark stone wall with faint carved lines and cracks, a little moss, very low contrast and dark (#191714 to #332E2B) so small icons on top stay readable, warm torchlight only at the edges. No text, no icons.` |

**Template T-NODE** (icon node, hình huy chương tròn vì node trên map là hình tròn):
```
Pixel-art round medallion icon, 48x48 pixel grid, hard pixels. A bronze rim (#A8783D) around a dark stone center, and inside it: {SUBJECT}.
Bold silhouette that reads at small size. Transparent background outside the circle, no text.
```

| Ô `nodes` | SUBJECT |
|-----------|---------|
| Combat | a crossed sword and spiked mace |
| Elite | a horned skull with glowing ember (#C74D1F) eyes, rim slightly jagged |
| Rest | a small campfire with a bedroll |
| Shop | a bulging leather coin purse with gold (#FFD14D) coins spilling out |
| Event | a carved stone rune shaped like a question mark, faint sanity-purple (#CC8CFF) glow |
| Treasure | a small bronze-bound treasure chest |
| Boss | a huge gaping monster maw with rows of teeth, dark red tint, thicker heavier rim |
| Ancient | an arched wooden dungeon door in a stone frame |

> Ô **Ancient**: gán ảnh vào ô này thì mất animation mở cửa (hiện cánh cửa vẽ bằng code). Để trống nếu muốn giữ animation.

---

## 3. UI trận đấu (`Assets/Resources/UI/Combat/`, ghi đè đúng tên file, không cần code)

Các file này đã có sẵn bản pixel art. Chỉ gen lại nếu muốn đồng bộ hoàn toàn với theme.

**Template T-ICON**:
```
Pixel-art game icon, 32x32 pixel grid, hard pixels, 1-pixel dark outline. Subject: {SUBJECT}.
Bold readable silhouette at 24 pixels on screen. Transparent background, centered, no text, no frame.
```

| File | SUBJECT |
|------|---------|
| `intent_attack.png` | a single steel sword pointing diagonally up, bronze hilt |
| `intent_multi.png` | three small swords fanned out together |
| `intent_defend.png` | a round blue-grey shield |
| `intent_buff.png` | a clenched fist with an upward torch-orange flame |
| `intent_debuff.png` | a staring eye inside a swirl of sanity purple (#CC8CFF) |
| `intent_unknown.png` | a stone question mark |
| `status_strength.png` | a red flexed arm |
| `status_weak.png` | a broken sword, pale blue tint |
| `status_vulnerable.png` | a cracked shield, orange tint |
| `status_poison.png` | a single crimson blood drop (this file is shown for **Bleed**) |
| `block_shield.png` | a round steel-blue shield badge with an EMPTY flat center (a number is drawn on top) |
| `arrow_dot.png` | a small glowing ember orb, 16x16 grid |
| `arrow_head.png` | a bronze arrowhead pointing straight UP (code rotates it), 24x24 grid |

| File | Prompt |
|------|--------|
| `pile_draw.png` | `Pixel-art stack of face-down playing cards, card backs dark stone with a bronze emblem, slight offset between cards, 40x40 pixel grid, transparent background.` |
| `pile_discard.png` | `Pixel-art messy pile of face-up used playing cards, edges singed with ember orange, 40x40 pixel grid, transparent background.` |
| `banner_player.png` | `Pixel-art wide horizontal banner ribbon, warm stone center with bronze trim, torch-orange glowing edges, ribbon tails on both ends, EMPTY center (text added by code). Very wide: about 5:1.` (gen khổ ngang, cắt) |
| `banner_enemy.png` | `Same banner as before but menacing: dark stone center, ember red (#C74D1F) glow, jagged ribbon tails, EMPTY center.` |

---

## 4. Hình minh họa lá bài (ArtLibrary → `cards`, không cần code)

Ô hình trên lá bài có tỉ lệ **16:9** (1.6 × 0.9 unit). Ảnh khác tỉ lệ sẽ bị kéo méo: gen khổ ngang 1536×1024 rồi cắt về 1536×864.
Biến thể Epiphany và bản Divine **dùng chung ảnh với lá gốc**, nên không cần gen riêng.

**Template T-CARD**:
```
Pixel-art card illustration, wide 16:9 landscape, for a dark fantasy deckbuilder. Scene: {SUBJECT}.
One strong focal action, dungeon background in the stone/bronze/torch palette, readable when shown at 320x180.
No text, no border, no card frame.
```

**Kael** (lá khởi đầu + lá thưởng)

| Ô (tên lá) | SUBJECT |
|------------|---------|
| Slash | Kael slashing diagonally, a bright steel arc trail |
| Heavy Blow | Kael bringing his longsword down two-handed, the stone floor cracking on impact |
| Double Cut | two slash trails crossing in an X, Kael mid-spin |
| Battle Cry | Kael raising his sword and shouting, an orange war aura around him |
| Lunge | Kael in a deep forward lunge, the sword point glinting |
| Gash | a deep red gash torn across a monster's scaly hide, stylized blood drops |
| Flurry Step | Kael dashing with afterimages, two quick cuts |
| Parry | Kael deflecting a monster claw with his blade, sparks flying |
| Open Wounds | a shadowy monster with several stylized bleeding cuts |
| Blade Dance | Kael spinning inside a whirl of many sword trails |
| Expose | Kael pointing his sword at a glowing weak spot on an armored monster |
| Hemorrhage | a monster silhouette bursting with a crimson spray, stylized, not gory |
| Sword Saint | Kael kneeling in meditation with his sword planted, golden light above |

**Brann**

| Ô | SUBJECT |
|---|---------|
| Guard | Brann raising his kite shield, blue light across the shield face |
| Shield Bash | Brann slamming his shield into a monster |
| Sweep | Brann swinging his mace in a wide arc through several foes |
| Fortify | Brann planting his shield as a stone wall rises behind him |
| Spiked Guard | Brann's shield bristling with iron spikes |
| Hold the Line | Brann standing firm, shield forward, monsters crashing against it |
| Pin Down | Brann pressing a monster to the ground with the edge of his shield |
| Shoulder Check | Brann ramming shoulder-first into a monster |
| Bristle | thorn-like spikes sprouting from Brann's armor, faint green glint |
| Shield Crash | Brann leaping and crashing his shield down, a shockwave ring |
| Taunt | Brann banging his mace on his shield, glowing monster eyes all turning toward him |
| Iron Skin | Brann's skin and armor turning to dark iron, rivets glowing |
| Retribution | monster claws shattering against Brann's spiked shield, shards flying back |

**Lyra**

| Ô | SUBJECT |
|---|---------|
| Spark | a small crackling spark leaping from Lyra's crystal staff |
| Quick Study | Lyra flipping through a floating spellbook, pages glowing |
| Focus Mind | Lyra with eyes closed, a calm sanity-purple aura around her head |
| Mana Surge | blue mana swirling up from the floor into her staff crystal |
| Mend | Lyra's hands glowing soft green over a bandaged wound |
| Hush | Lyra raising a finger to her lips, a violet ward circle around the party |
| Arcane Lance | a bright blue lance of energy shooting from the staff |
| Insight | a glowing eye rune floating above Lyra's open book |
| Frost Bolt | an icy shard bolt with a frost trail |
| Clear Mind | dark mist lifting off three hero silhouettes, light breaking through |
| Arcane Storm | blue lightning raining from the ceiling onto several monsters |
| Overcharge | Lyra's staff overflowing with unstable crackling energy, cracks in the crystal, strain on her face |
| Sanctuary Sigil | a large glowing protective sigil circle carved into the floor |
| Mind over Matter | Lyra floating, rocks levitating around her, serene violet glow |

**Neutral và lá đặc biệt**

| Ô | SUBJECT |
|---|---------|
| Team Strike | a sword, a mace and a crystal staff striking one target together |
| Smoke Bomb | a clay bomb bursting into thick grey smoke |
| Adrenaline | a pulsing red heart with orange energy lines |
| Second Breath | a hero kneeling and taking a deep breath, warm light on the face |
| Lantern | an old bronze lantern glowing warm amber in total darkness |
| Brace | a gauntlet gripping a shield strap, bracing for impact |
| Dread | deep purple darkness, one huge staring eye, shadow hands reaching from the edges (madness) |
| Brine | murky green sludge and seawater dripping, a slimy leech trail |

---

## 5. Icon trang bị (ArtLibrary → `equipment` và `equipmentSlots`, không cần code)

**Template T-GEAR**:
```
Pixel-art inventory icon, 32x32 pixel grid, hard pixels, 1-pixel dark outline, item only, slight 3/4 view. Subject: {SUBJECT}.
Tier look: Common = dull iron and plain leather; Rare = polished steel plus a small rare-blue (#59A6FF) gem; Epic = dark metal with an epic-purple (#BF66FF) glow.
Transparent background, centered, no text.
```

| Ô | Bậc | SUBJECT |
|---|-----|---------|
| `equipmentSlots` Weapon | — | a plain iron sword silhouette (generic) |
| `equipmentSlots` Chest | — | a plain chest armor silhouette (generic) |
| `equipmentSlots` Legs | — | a plain pair of greaves silhouette (generic) |
| Iron Blade | Common | a plain iron short sword |
| Steel Saber | Rare | a curved polished steel saber |
| Runed Edge | Epic | a dark longsword with glowing runes |
| Leather Vest | Common | a stitched brown leather vest |
| Chain Mail | Rare | a steel chainmail shirt |
| Warded Plate | Epic | an ornate breastplate engraved with glowing protective sigils |
| Leather Pants | Common | brown leather trousers with knee pads |
| Chain Greaves | Rare | chainmail leg armor with steel knee caps |
| Warded Legs | Epic | plated greaves with glowing runes |
| Watch Pike | Rare | a barnacle-crusted pike with a tarnished brass watchtower emblem |
| Watch Coat | Rare | a waterlogged guard coat with brass buttons and barnacles |
| Watch Boots | Rare | soggy tall boots with brass buckles and barnacles |
| Dancer's Blade | Rare | a slim elegant rapier with a red silk ribbon |
| Dancer's Vest | Rare | a light fitted vest with red silk accents |
| Dancer's Sash | Rare | a flowing red silk sash with small bells |
| Keeper's Rod | Rare | a wooden rod topped with a small glowing lantern |
| Keeper's Shawl | Rare | a hooded wool shawl with a lantern-shaped brooch, warm amber glow |
| Keeper's Sandals | Rare | worn sandals with small lantern charms |
| Duelist's Sabre | Epic | a dueling sabre with a red guard and red tassel |
| Berserker Greaves | Epic | jagged dark greaves with red glowing cracks like rage |
| Tower Shield | Epic | a tall rectangular tower shield, blue with a gold cross |
| Warden's Plate | Epic | a heavy bronze breastplate with a blue tabard and a calm violet gem |
| Moonlit Staff | Epic | a staff with a crescent-moon crystal glowing silver-blue |
| Sage's Robe | Epic | a white-and-teal mage robe embroidered with glowing book runes |
| Commander's Blade | Rare | an officer's sword with a gold hilt and a small banner tied on |
| Guardian's Vow | Epic | a breastplate engraved with two clasped hands, faint protective aura |
| Avenger's Greaves | Epic | dark red greaves with skull-shaped knee guards |
| Executioner's Axe | Epic | a heavy executioner's axe with a black blade |
| Champion's Plate | Epic | a gleaming gold-trimmed breastplate with a laurel engraving |
| Hourglass Greaves | Rare | greaves with a small glowing hourglass set into each knee |

---

## 6. Cần nối code (hiện code đang vẽ bằng hình khối `ShapeFactory`)

Các ảnh này gen được ngay, nhưng muốn game dùng thì phải sửa vài dòng code. Bảo Claude nếu muốn nối.

| # | File | Prompt | Code đang vẽ ở |
|---|------|--------|----------------|
| 6.1 | `card_frame.png` | `Pixel-art playing card frame, portrait 5:7, LIGHT NEUTRAL GREY only (it will be tinted by hero color in code): stone border with bronze-style corner caps drawn in grey, a title ribbon at the top, a 16:9 window in the upper middle, a text area below. Window and text area are EMPTY and transparent. 9-slice friendly.` | `CardObject.cs` (Frame / Inner) |
| 6.2 | `card_cost_orb.png` | `Pixel-art round energy orb, torch-orange glowing core with a bronze rim, EMPTY flat center for a number, 24x24 pixel grid, transparent background.` | `CardObject.cs` (CostOrb) |
| 6.3 | `end_turn.png` | `Pixel-art big round button, ember-red (#C74D1F) face, thick bronze rim with rivets, EMPTY center (text drawn by code), 48x48 pixel grid, transparent background.` | `CombatManager.BuildHud` |
| 6.4 | `hp_bar_frame.png` | `Pixel-art long thin health bar frame, bronze border with rivets at both ends, HOLLOW transparent inside, very wide (about 12:1), 9-slice friendly.` | `Party.cs`, `Combatant.cs` |
| 6.5 | `tooltip_box.png` | `Pixel-art small tooltip panel, very dark stone (#191714) with a thin bronze border and tiny corner rivets, flat center, 32x32 pixel grid, 9-slice friendly.` | `CombatManager` (TipBg, HintBg) |

`ult_button.png` và `ult_gauge_frame.png` đã có trong `Resources/UI/Combat/`, nhưng code chưa dùng tới.
