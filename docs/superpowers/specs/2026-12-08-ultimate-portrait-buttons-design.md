# Ultimate buttons as hero portraits — design (small change)

**Intent:** The user wants each of the 3 Ultimate buttons in combat to show that hero's portrait instead of a plain coloured plate with the hero's name.

**Today:** `CombatManager.BuildUltimateBar` draws 3 stone plates (1.3×0.94 world units, x −8.2) beside the Ultimate bar. A plate turns the hero colour and pulses when usable, and shows stone colour otherwise. Its text is the name plus cost, `LOCKED` (insane) or `FREE` (free Ultimate). Nothing outside `CombatManager.cs` uses these objects.

**Goals (decided with the user)**
- Square frame of 0.94×0.94 in the same spot. The frame is hero-coloured when usable and stone otherwise, and the hit box matches it.
- Portrait (`ArtLibrary.Portrait`) fills the frame. Usable: bright, and pulses as now. Not usable: darker. **Update 2026-12-08:** the user had the grey veil removed; the frame colour change (stone → hero colour) is the signal.
- The name is dropped. A small badge strip on the bottom edge shows the cost, `FREE` (gold) or `LOCKED` (purple).
- The hint copy says "glowing hero portrait" instead of "glowing hero button".

**Non-goals:** no rule changes (cost, FREE, LOCKED, clicking all stay the same). No new art, shader or import-setting changes.

**Approaches**
- *Grey veil* (chosen by the user): darken the portrait and lay a semi-transparent grey square over it when the Ultimate isn't usable. It's the least code. Shortcut: the original colours still show faintly, so it looks muted rather than truly greyscale.
- *Runtime greyscale copy*: true grey and no new asset, about 15 lines. Not chosen.
- *Greyscale shader*: true grey, but a new shader that the build can strip (pink portrait). Not chosen.

**Left to the builder:** exact veil colour and alpha, badge size and font size, and the fallback when a portrait is missing (use the hero colour, as `HeroUnit` does).
