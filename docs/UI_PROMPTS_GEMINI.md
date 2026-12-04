# Prompt gen UI cho Gemini: theme Deep Dungeon

Bản ChatGPT vẫn ở `docs/UI_PROMPTS.md`. Danh sách món giống hệt, chỉ khác cách viết prompt.

## Khác ChatGPT ở đâu

- **Gemini không xuất được nền trong suốt.** Ghi "transparent" thì nó vẽ ô caro giả. Mọi icon/khung gen trên **nền xanh lá thuần #00FF00**,
  sau đó tách nền: GIMP `Colors → Color to Alpha`, Photoshop `Select → Color Range`, hoặc Aseprite Magic Wand (tắt Contiguous).
  Riêng ánh sáng (`chest_glow`, `arrow_dot`) gen trên **nền đen** rồi dùng GIMP `Color to Alpha` với màu đen.
- **Gemini nhớ phong cách kém hơn qua nhiều tin nhắn**, nên mỗi prompt dưới đây đã kèm sẵn đoạn style, dán là đủ.
  Mỗi chat mới thì đính kèm lại 4 ảnh mẫu: `Kael_Body.png`, `Brann_Body.png`, `Lyra_Body.png`, `underdocks_1.png`.
  Có ảnh đầu tiên ưng ý trong một nhóm thì đính kèm nó làm mẫu cho các món sau cùng nhóm.
- **Gemini gen đúng tỉ lệ khung**, kể cả 16:9 và 21:9, nên lá bài và banner không cần cắt nữa.
- Gemini hiểu **câu mô tả liền mạch** tốt hơn danh sách từ khóa, nên các prompt được viết thành câu.
- App Gemini có thể đóng dấu logo nhỏ ở góc ảnh. Cắt bỏ, hoặc gen trong Google AI Studio.
- Sau khi tách nền: thu nhỏ bằng Nearest Neighbor nếu pixel không đều. Import vào Unity với Filter Mode = Point, Compression = None.

Mỗi khối code bên dưới là **một prompt hoàn chỉnh cho một món**: copy nguyên khối, dán vào Gemini, gửi. Một ảnh một món. Dòng in đậm phía trên khối là tên file cần lưu.

---

## 1. Khung giao diện (gán vào Image trong prefab)

**ui_panel**
```
Create an image. Aspect ratio 1:1.
A pixel-art large panel built from dark grey stone blocks (#332E2B), bronze riveted brackets on the four corners, a thin bronze border line, a flat calm center, seen straight from the front with no perspective, perfectly symmetric. It will be used as a stretchable 9-slice game UI sprite: the corners carry the decoration, the four edges are plain straight bands, and the center is flat and simple.
Style: crisp pixel art in the exact style of the attached reference images, like a 96x96 sprite scaled up with nearest-neighbor. Every pixel is a perfect square of equal size on a strict grid, no anti-aliasing, no blur, dithering instead of smooth gradients, 1-pixel dark outline #191714, light from the top-left. A classic deep dungeon look: grey stone, bronze rivets, warm torchlight. Use only these colors: #332E2B, #191714, #544538, #A8783D, #FF942E, #C74D1F, #EBD6AD, #080505.
Background: completely flat solid pure green #00FF00 with no shadow, no floor and no gradient. The object itself uses no green. No text, no logo, no watermark.
```

**ui_panel_inner**
```
Create an image. Aspect ratio 1:1.
A pixel-art recessed inset of very dark stone (#191714) with an inner bevel shadow and a thin bronze hairline, seen straight from the front with no perspective, perfectly symmetric. It will be used as a stretchable 9-slice game UI sprite: the corners carry the decoration, the four edges are plain straight bands, and the center is flat and simple.
Style: crisp pixel art in the exact style of the attached reference images, like a 64x64 sprite scaled up with nearest-neighbor. Every pixel is a perfect square of equal size on a strict grid, no anti-aliasing, no blur, dithering instead of smooth gradients, 1-pixel dark outline #191714, light from the top-left. A classic deep dungeon look: grey stone, bronze rivets, warm torchlight. Use only these colors: #332E2B, #191714, #544538, #A8783D, #FF942E, #C74D1F, #EBD6AD, #080505.
Background: completely flat solid pure green #00FF00 with no shadow, no floor and no gradient. The object itself uses no green. No text, no logo, no watermark.
```

**ui_button**
```
Create an image. Aspect ratio 1:1.
A pixel-art wide rectangular button of warm stone (#544538) with a bronze rim, one rivet in each corner, a subtle highlight along the top edge, seen straight from the front with no perspective, perfectly symmetric. It will be used as a stretchable 9-slice game UI sprite: the corners carry the decoration, the four edges are plain straight bands, and the center is flat and simple.
Style: crisp pixel art in the exact style of the attached reference images, like a 64x32 sprite scaled up with nearest-neighbor. Every pixel is a perfect square of equal size on a strict grid, no anti-aliasing, no blur, dithering instead of smooth gradients, 1-pixel dark outline #191714, light from the top-left. A classic deep dungeon look: grey stone, bronze rivets, warm torchlight. Use only these colors: #332E2B, #191714, #544538, #A8783D, #FF942E, #C74D1F, #EBD6AD, #080505.
Background: completely flat solid pure green #00FF00 with no shadow, no floor and no gradient. The object itself uses no green. No text, no logo, no watermark.
```

**ui_slider_track**
```
Create an image. Aspect ratio 1:1.
A pixel-art long thin carved stone groove, dark inside, with bronze end caps, seen straight from the front with no perspective, perfectly symmetric. It will be used as a stretchable 9-slice game UI sprite: the corners carry the decoration, the four edges are plain straight bands, and the center is flat and simple.
Style: crisp pixel art in the exact style of the attached reference images, like a 64x16 sprite scaled up with nearest-neighbor. Every pixel is a perfect square of equal size on a strict grid, no anti-aliasing, no blur, dithering instead of smooth gradients, 1-pixel dark outline #191714, light from the top-left. A classic deep dungeon look: grey stone, bronze rivets, warm torchlight. Use only these colors: #332E2B, #191714, #544538, #A8783D, #FF942E, #C74D1F, #EBD6AD, #080505.
Background: completely flat solid pure green #00FF00 with no shadow, no floor and no gradient. The object itself uses no green. No text, no logo, no watermark.
```

**ui_slider_fill**
```
Create an image. Aspect ratio 1:1.
A pixel-art thin glowing ember line, torch orange (#FF942E) in the core fading to ember (#C74D1F) at the edges, seen straight from the front with no perspective, perfectly symmetric. It will be used as a stretchable 9-slice game UI sprite: the corners carry the decoration, the four edges are plain straight bands, and the center is flat and simple.
Style: crisp pixel art in the exact style of the attached reference images, like a 64x16 sprite scaled up with nearest-neighbor. Every pixel is a perfect square of equal size on a strict grid, no anti-aliasing, no blur, dithering instead of smooth gradients, 1-pixel dark outline #191714, light from the top-left. A classic deep dungeon look: grey stone, bronze rivets, warm torchlight. Use only these colors: #332E2B, #191714, #544538, #A8783D, #FF942E, #C74D1F, #EBD6AD, #080505.
Background: completely flat solid pure green #00FF00 with no shadow, no floor and no gradient. The object itself uses no green. No text, no logo, no watermark.
```

**ui_slider_handle**
```
Create an image. Aspect ratio 1:1.
A pixel-art round bronze knob with a rivet in the middle, seen straight from the front with no perspective, perfectly symmetric.
Style: crisp pixel art in the exact style of the attached reference images, like a 24x24 sprite scaled up with nearest-neighbor. Every pixel is a perfect square of equal size on a strict grid, no anti-aliasing, no blur, dithering instead of smooth gradients, 1-pixel dark outline #191714, light from the top-left. A classic deep dungeon look: grey stone, bronze rivets, warm torchlight. Use only these colors: #332E2B, #191714, #544538, #A8783D, #FF942E, #C74D1F, #EBD6AD, #080505.
Background: completely flat solid pure green #00FF00 with no shadow, no floor and no gradient. The object itself uses no green. No text, no logo, no watermark.
```



chest_body
```
Create an image. Aspect ratio 3:2.
A pixel-art treasure chest BODY only, without its lid, seen straight from the front: dark wooden planks, bronze bands and corner caps, a bronze lock plate in the middle. Crisp pixel art like a 48x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. No text, no watermark.
```

chest_lid
```
Create an image. Aspect ratio 21:9.
A pixel-art treasure chest LID only, seen straight from the front, made to sit on a chest body of dark wood with bronze bands: curved top, bronze trim along the edges. Crisp pixel art like a 48x20 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, 1-pixel dark outline #191714, colors from #332E2B #191714 #544538 #A8783D #EBD6AD.
Background: completely flat solid pure green #00FF00, no shadow. No text, no watermark.
```

chest_glow (nền đen)
```
Create an image. Aspect ratio 1:1.
A soft pixel-art burst of light: warm gold (#FFD14D) rays spreading upward and outward from the bottom center, fading out with dithering. Pixel art like a 64x64 sprite scaled up with nearest-neighbor.
Background: completely flat solid pure black #000000. Nothing else in the image. No text, no watermark.
```

coin_heads → `Assets/Resources/UI/Coin/coin_heads.png`
```
Create an image. Aspect ratio 1:1.
A pixel-art bronze coin seen face-on, the front side: an embossed radiant SUN with a calm face in the middle, a worn ridged rim. Crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, 1-pixel dark outline #191714, light from the top-left, bronze and gold tones (#A8783D, #FFD14D, #EBD6AD).
Background: completely flat solid pure green #00FF00, no shadow. No text, no watermark.
```

coin_tails → `Assets/Resources/UI/Coin/coin_tails.png`
```
Create an image. Aspect ratio 1:1.
The back side of the same pixel-art bronze coin from the previous image, seen face-on: an embossed crescent MOON with a few small stars, the same worn ridged rim, same size, same colors, same pixel scale.
Background: completely flat solid pure green #00FF00, no shadow. No text, no watermark.
```

logo (Gemini viết chữ khá chuẩn)
```
Create an image. Aspect ratio 21:9.
A pixel-art game title logo that reads exactly "[TÊN GAME]", spelled correctly. Heavy letters carved from grey stone (#332E2B) with bronze (#A8783D) edging, small cracks, a warm torch-orange (#FF942E) glow behind the letters. Crisp pixel art, every pixel an equal square, no anti-aliasing, 1-pixel dark outline #191714.
Background: completely flat solid pure green #00FF00. No other text, no watermark.
```

menu_background
```
Create an image. Aspect ratio 16:9.
A pixel-art background for a game's main menu: the entrance of a deep stone dungeon, a big arched doorway opening into darkness, two wall torches casting warm orange light, worn stone stairs going down. Keep the center-left area darker and calm so menu buttons placed there stay readable. Crisp pixel art in the exact style of the attached reference background, every pixel an equal square, no anti-aliasing, dithering instead of gradients. Colors: #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD #080505. The picture fills the whole frame. No text, no logo, no watermark.
```

> logo và menu_background: prefab MainMenu có thể chưa có ô `Image` cho chúng, khi đó tự thêm một Image vào prefab rồi gán.

---

## 2. Bản đồ (gán vào `Assets/Resources/ArtLibrary.asset`)

mapBackground
```
Create an image. Aspect ratio 16:9.
A pixel-art background for a dungeon map screen: an old dark stone wall with faint carved lines, cracks and a little moss. Very low contrast and very dark (#191714 to #332E2B) so small icons drawn on top stay readable, with warm torchlight only near the left and right edges. Crisp pixel art in the style of the attached reference background, every pixel an equal square, no anti-aliasing. Fills the whole frame. No text, no icons, no watermark.
```

**Combat**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a crossed sword and spiked mace. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Elite**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a horned skull with glowing ember-red (#C74D1F) eyes, and the rim slightly jagged. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Rest**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a small campfire next to a rolled-up bedroll. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Shop**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a bulging leather coin purse with gold (#FFD14D) coins spilling out. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Event**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a carved stone rune shaped like a question mark with a faint purple (#CC8CFF) glow. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Treasure**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a small bronze-bound treasure chest. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Boss**
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it a huge gaping monster maw with rows of teeth, dark red tint, and a thicker, heavier rim. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```

**Ancient** — gán vào ô này thì mất animation mở cửa
```
Create an image. Aspect ratio 1:1.
A single pixel-art round medallion icon: a bronze rim (#A8783D) around a dark stone center, and inside it an arched wooden dungeon door in a stone frame. Bold silhouette that stays readable when shrunk to 40 pixels.
Style: crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00 around the circle, no shadow. The icon uses no green. No text, no watermark.
```


---

## 3. UI trận đấu (ghi đè đúng tên file trong `Assets/Resources/UI/Combat/`)

Bộ này đã có bản pixel art. Chỉ gen lại nếu muốn đồng bộ hoàn toàn.

**intent_attack**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a single steel sword pointing diagonally up with a bronze hilt, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**intent_multi**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of three small swords fanned out together, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**intent_defend**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a round blue-grey shield, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**intent_buff**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a clenched fist with a torch-orange flame rising from it, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**intent_debuff**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a staring eye inside a swirl of purple (#CC8CFF), centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**intent_unknown**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a question mark carved from stone, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**status_strength**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a red flexed arm, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**status_weak**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a broken sword with a pale blue tint, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**status_vulnerable**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a cracked shield with an orange tint, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**status_poison** — game dùng icon này cho Bleed
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a single crimson blood drop, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**block_shield**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a round steel-blue shield badge whose center is completely empty and flat (a number is drawn on top), centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```

**arrow_head**
```
Create an image. Aspect ratio 1:1.
A single pixel-art game icon of a bronze arrowhead pointing straight UP, centered, with a bold silhouette that stays readable when shrunk to 24 pixels.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, 1-pixel dark outline #191714, light from the top-left. Colors from #332E2B #191714 #544538 #A8783D #FF942E #C74D1F #EBD6AD plus any color named above, matching the attached reference images.
Background: completely flat solid pure green #00FF00, no shadow, no floor. The icon uses no green. No text, no frame, no watermark.
```


arrow_dot (nền đen)
```
Create an image. Aspect ratio 1:1.
A small pixel-art glowing ember orb, orange-gold core (#FF942E, #FFD14D) with a soft dithered glow, like a 16x16 sprite scaled up with nearest-neighbor.
Background: completely flat solid pure black #000000. Nothing else. No text, no watermark.
```

pile_draw
```
Create an image. Aspect ratio 1:1.
A pixel-art stack of face-down playing cards with a slight offset between each card; the card backs are dark stone with a small bronze emblem. Crisp pixel art like a 40x40 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, 1-pixel dark outline #191714, colors from #332E2B #191714 #544538 #A8783D #EBD6AD.
Background: completely flat solid pure green #00FF00, no shadow. No text, no watermark.
```

pile_discard
```
Create an image. Aspect ratio 1:1.
A pixel-art messy pile of used face-up playing cards, their edges singed with ember orange (#C74D1F, #FF942E). Same style as the draw pile: crisp pixel art like a 40x40 sprite scaled up with nearest-neighbor, 1-pixel dark outline #191714.
Background: completely flat solid pure green #00FF00, no shadow. No text, no watermark.
```

banner_player
```
Create an image. Aspect ratio 21:9.
A pixel-art wide horizontal banner ribbon: a warm stone center (#544538) with bronze trim (#A8783D), glowing torch-orange (#FF942E) edges, and ribbon tails on both ends. The center is empty and plain because the game writes text on it. Crisp pixel art, every pixel an equal square, no anti-aliasing, 1-pixel dark outline #191714.
Background: completely flat solid pure green #00FF00. No text, no watermark.
```

banner_enemy
```
Create an image. Aspect ratio 21:9.
The same pixel-art banner ribbon as the previous image but menacing: dark stone center (#191714), ember-red (#C74D1F) glow, jagged ribbon tails. The center stays empty and plain.
Background: completely flat solid pure green #00FF00. No text, no watermark.
```

---

## 4. Hình lá bài (ArtLibrary → `cards`)

Gemini ra thẳng 16:9, khớp ô hình trên lá. Lá Epiphany và Divine dùng chung ảnh với lá gốc. Ảnh lá bài phủ kín khung, không cần tách nền.

**Slash**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael slashing diagonally, leaving a bright steel arc trail. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Heavy Blow**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael bringing his longsword down two-handed, the stone floor cracking on impact. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Double Cut**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: two slash trails crossing in an X while Kael spins. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Battle Cry**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael raising his sword and shouting, an orange war aura around him. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Lunge**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael in a deep forward lunge, his sword point glinting. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Gash**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a deep red gash torn across a monster's scaly hide, with stylized drops of blood. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Flurry Step**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael dashing forward with afterimages behind him, making two quick cuts. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Parry**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael deflecting a monster's claw with his blade, sparks flying. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Open Wounds**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a shadowy monster covered in several stylized bleeding cuts. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Blade Dance**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael spinning inside a whirl of many sword trails. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Expose**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael pointing his sword at a glowing weak spot on an armored monster. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Hemorrhage**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a monster silhouette bursting with a crimson spray, stylized, not gory. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Sword Saint**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Kael kneeling in meditation with his sword planted in the ground, golden light above him. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Guard**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann raising his kite shield, blue light spreading across its face. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Shield Bash**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann slamming his shield into a monster. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Sweep**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann swinging his mace in a wide arc through several monsters. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Fortify**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann planting his shield while a stone wall rises behind him. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Spiked Guard**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann's shield bristling with iron spikes. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Hold the Line**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann standing firm with his shield forward as monsters crash against it. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Pin Down**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann pressing a monster to the ground with the edge of his shield. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Shoulder Check**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann ramming shoulder-first into a monster. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Bristle**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: thorn-like spikes sprouting from Brann's armor with a faint green glint. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Shield Crash**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann leaping and crashing his shield down, a shockwave ring on the floor. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Taunt**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann banging his mace on his shield while glowing monster eyes all turn toward him. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Iron Skin**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Brann's skin and armor turning into dark iron, rivets glowing. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Retribution**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: monster claws shattering against Brann's spiked shield, shards flying back. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Spark**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a small crackling spark leaping from the crystal on Lyra's staff. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Quick Study**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Lyra flipping through a floating spellbook with glowing pages. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Focus Mind**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Lyra with her eyes closed and a calm purple aura around her head. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Mana Surge**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: blue mana swirling up from the floor into the crystal of Lyra's staff. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Mend**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Lyra's hands glowing soft green over a bandaged wound. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Hush**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Lyra raising a finger to her lips, a violet protective circle around the three heroes. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw them exactly like the attached reference sprites.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Arcane Lance**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a bright blue lance of energy shooting from Lyra's staff. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Insight**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a glowing eye-shaped rune floating above Lyra's open book. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Frost Bolt**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: an icy shard flying forward with a trail of frost. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Clear Mind**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: dark mist lifting off three hero silhouettes as light breaks through. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Kael is a swordsman with spiky black hair, a long red scarf, brown leather armor, one steel shoulder plate and a longsword. Brann is a bearded guardian in bronze plate armor with a navy-blue tabard, a blue kite shield with a gold cross and a spiked mace. Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw them exactly like the attached reference sprites.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Arcane Storm**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: blue lightning raining down from the ceiling onto several monsters. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Overcharge**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Lyra's staff overflowing with unstable crackling energy, cracks in the crystal, strain on her face. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Sanctuary Sigil**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a large glowing protective sigil circle carved into the floor. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Mind over Matter**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: Lyra floating in the air with rocks levitating around her, a serene violet glow. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Lyra is a hooded mage with silver-white hair, a teal-green cloak, a white robe and a wooden staff topped with a glowing blue crystal. Draw this hero exactly like the attached reference sprite.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Team Strike**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a sword, a mace and a crystal staff striking one monster together. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Smoke Bomb**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a clay bomb bursting into thick grey smoke. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Adrenaline**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a pulsing red heart with orange energy lines around it. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Second Breath**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a hero kneeling and taking a deep breath, warm light on the face. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Lantern**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: an old bronze lantern glowing warm amber in total darkness. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Brace**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: a gauntlet gripping a shield strap, bracing for impact. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Dread**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: deep purple darkness with one huge staring eye and shadow hands reaching in from the edges. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```

**Brine**
```
Create an image. Aspect ratio 16:9.
A pixel-art illustration for a dark fantasy card game showing: murky green sludge and seawater dripping down, a slimy leech trail. One strong focal action that fills the frame, set in a dark stone dungeon lit by warm torches.
Style: crisp pixel art in the exact style of the attached reference images, like a 320x180 scene scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, dithering instead of gradients, dark outlines. Base colors: grey stone #332E2B and #191714, bronze #A8783D, torch orange #FF942E, ember #C74D1F, parchment #EBD6AD, plus the hero and magic colors described. The picture fills the whole frame edge to edge. No text, no card frame, no border, no watermark.
```


---

## 5. Icon trang bị (ArtLibrary → `equipment` / `equipmentSlots`)

**Weapon** (ô slot trống, gán vào `equipmentSlots`)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a plain iron sword. Tier look: plain generic silhouette, no tier decoration.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Chest** (ô slot trống, gán vào `equipmentSlots`)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a plain chest armor. Tier look: plain generic silhouette, no tier decoration.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Legs** (ô slot trống, gán vào `equipmentSlots`)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a plain pair of greaves. Tier look: plain generic silhouette, no tier decoration.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Iron Blade** (Common)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a plain iron short sword. Tier look: dull iron and plain leather, no gems.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Steel Saber** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a curved polished steel saber. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Runed Edge** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a dark longsword with glowing runes. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Leather Vest** (Common)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a stitched brown leather vest. Tier look: dull iron and plain leather, no gems.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Chain Mail** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a steel chainmail shirt. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Warded Plate** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: an ornate breastplate engraved with glowing protective sigils. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Leather Pants** (Common)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: brown leather trousers with knee pads. Tier look: dull iron and plain leather, no gems.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Chain Greaves** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: chainmail leg armor with steel knee caps. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Warded Legs** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: plated greaves with glowing runes. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Watch Pike** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a barnacle-crusted pike with a tarnished brass watchtower emblem. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Watch Coat** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a waterlogged guard coat with brass buttons and barnacles. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Watch Boots** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: soggy tall boots with brass buckles and barnacles. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Dancer's Blade** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a slim elegant rapier with a red silk ribbon. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Dancer's Vest** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a light fitted vest with red silk accents. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Dancer's Sash** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a flowing red silk sash with small bells. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Keeper's Rod** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a wooden rod topped with a small glowing lantern. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Keeper's Shawl** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a hooded wool shawl with a lantern-shaped brooch and a warm amber glow. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Keeper's Sandals** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: worn sandals with small lantern charms. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Duelist's Sabre** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a dueling sabre with a red guard and a red tassel. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Berserker Greaves** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: jagged dark greaves with red glowing cracks like rage. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Tower Shield** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a tall rectangular tower shield, blue with a gold cross. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Warden's Plate** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a heavy bronze breastplate with a blue tabard and a calm violet gem. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Moonlit Staff** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a staff topped with a crescent-moon crystal glowing silver-blue. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Sage's Robe** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a white-and-teal mage robe embroidered with glowing book runes. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Commander's Blade** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: an officer's sword with a gold hilt and a small banner tied to it. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Guardian's Vow** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a breastplate engraved with two clasped hands and a faint protective aura. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Avenger's Greaves** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: dark red greaves with skull-shaped knee guards. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Executioner's Axe** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a heavy executioner's axe with a black blade. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Champion's Plate** (Epic)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: a gleaming gold-trimmed breastplate with a laurel engraving. Tier look: dark metal with a purple (#BF66FF) magical glow.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```

**Hourglass Greaves** (Rare)
```
Create an image. Aspect ratio 1:1.
A single pixel-art inventory icon showing only the item, in a slight 3/4 view: greaves with a small glowing hourglass set into each knee. Tier look: polished steel with one small blue (#59A6FF) gem.
Style: crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor, every pixel an equal square, no anti-aliasing, no blur, 1-pixel dark outline #191714, light from the top-left, matching the attached reference images. Base colors from #332E2B #191714 #544538 #A8783D #FF942E #EBD6AD plus the tier and item colors named.
Background: completely flat solid pure green #00FF00, no shadow. The item uses no green. No text, no watermark.
```


---

## 6. Gen được ngay, nhưng phải sửa code mới hiện trong game

card_frame (xám để code tô màu hero)
```
Create an image. Aspect ratio 5:7 (portrait, close to 4:5 if 5:7 is not available).
A pixel-art playing card frame drawn ONLY in light neutral greys, because the game tints it with a hero color: a stone border with corner caps, a title ribbon across the top, a wide 16:9 window in the upper middle, and a text area in the lower half. The window and the text area are filled with flat solid pure green #00FF00 so they can be cut out. Straight front view, symmetric, plain straight edges so it can stretch as a 9-slice sprite. Crisp pixel art, every pixel an equal square, no anti-aliasing, 1-pixel dark outline.
Background outside the card: completely flat solid pure green #00FF00. No text, no watermark.
```

card_cost_orb
```
Create an image. Aspect ratio 1:1.
A pixel-art round energy orb: a glowing torch-orange (#FF942E) core inside a bronze (#A8783D) rim; the very center is flat and plain because a number is drawn on it. Crisp pixel art like a 24x24 sprite scaled up with nearest-neighbor, 1-pixel dark outline #191714.
Background: completely flat solid pure green #00FF00. No text, no watermark.
```

end_turn
```
Create an image. Aspect ratio 1:1.
A big pixel-art round button: an ember-red (#C74D1F) face inside a thick bronze (#A8783D) rim with rivets; the center is plain because the game writes text on it. Crisp pixel art like a 48x48 sprite scaled up with nearest-neighbor, 1-pixel dark outline #191714, light from the top-left.
Background: completely flat solid pure green #00FF00. No text, no watermark.
```

hp_bar_frame
```
Create an image. Aspect ratio 21:9.
A pixel-art long thin health bar frame stretched across the whole width: a bronze (#A8783D) border with rivets at both ends, and the hollow inside filled with flat solid pure green #00FF00. Plain straight edges so it can stretch as a 9-slice sprite. Crisp pixel art, every pixel an equal square, 1-pixel dark outline #191714.
Background outside the frame: completely flat solid pure green #00FF00. No text, no watermark.
```

tooltip_box
```
Create an image. Aspect ratio 1:1.
A small pixel-art tooltip panel: very dark stone (#191714) with a thin bronze (#A8783D) border and tiny rivets in the corners, a flat plain center. Plain straight edges so it can stretch as a 9-slice sprite. Crisp pixel art like a 32x32 sprite scaled up with nearest-neighbor.
Background: completely flat solid pure green #00FF00. No text, no watermark.
```

`ult_button.png` và `ult_gauge_frame.png` đã có trong `Resources/UI/Combat/`, nhưng code chưa dùng tới.
