# Equipment screen layout — design (small change)

**Intent:** The user sketched the Equipment screen as three aligned rows: hero box | icon box | item description box. Today's rows don't line up: hero buttons sit at y 200/30/−140 (170px step) and gear slots at y 120/−40/−200 (160px step), and the icon shares one frame with the text.

**Goals**
- Three rows, 140px tall, 160px step. Each hero button sits on the same y as one gear row, and the whole block is centered.
- Each gear row splits into a square 140×140 icon frame (border tinted by tier, faded slot icon when empty) and a description frame to its right holding Slot / Name / Stats, left-aligned, using the full width.
- Hero name + role stay above the gear column. The totals + set bonus line stays under it, and Close stays at the bottom.

**Non-goals:** no behaviour change (left column selects the hero, right column shows that hero's Weapon/Chest/Legs; view only). Hero buttons keep their current look (portrait + name).

**Anti-goals:** must not change Shop, Chest or wearer-chooser slots, which also use `GearSlotView`.

**Approaches**
- *Edit the prefab, plus a small opt-out flag in `GearSlotView` so its auto-layout skips this screen* (chosen). The prefab stays a true picture of what the game shows.
- *Reposition at runtime from `EquipmentScreen.Start`*: rejected, because the prefab would no longer match the game.

**Left to the builder:** exact x positions, gaps and font sizes, and how the prefab gets edited (editor script or Editor).
