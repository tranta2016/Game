using Combat;
using GameUI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class DungeonThemeTests
{
    GameObject root;

    [TearDown]
    public void Cleanup() => Object.DestroyImmediate(root);

    Image Make(string name, Color color, Transform parent = null, bool button = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent != null ? parent : root.transform, false);
        if (button) go.AddComponent<Button>();
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    [Test]
    public void Skin_DefaultPanelsButtonsSliders_UseSkinArt_TintedAndFullScreen_KeepPlate()
    {
        root = new GameObject("Root", typeof(RectTransform));
        var slate = new Color(0.22f, 0.24f, 0.32f);   // màu mặc định của prefab
        var panel = Make("Column", slate);
        var inner = Make("Inner", new Color(0.13f, 0.13f, 0.16f));
        var button = Make("Quit", slate, button: true);
        var border = Make("Border", new Color(0.5f, 0.5f, 0.5f));
        var hero = Make("Kael", new Color(0.8f, 0.28f, 0.25f), button: true);
        var page = Make("Chooser", new Color(0.05f, 0.05f, 0.07f));
        page.rectTransform.anchorMin = Vector2.zero;
        page.rectTransform.anchorMax = Vector2.one;
        var slider = new GameObject("Slider", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
        slider.transform.SetParent(root.transform, false);
        var track = Make("Background", Color.white, slider.transform);
        slider.handleRect = Make("Handle", Color.white, slider.transform).rectTransform;

        DungeonTheme.Skin(root.transform);

        Assert.AreEqual("ui_panel", panel.sprite.name);
        Assert.AreEqual("ui_panel_inner", inner.sprite.name);
        Assert.AreEqual("ui_button", button.sprite.name);
        Assert.AreEqual(Color.white, button.color);
        Assert.AreEqual("ui_slider_track", track.sprite.name);
        Assert.AreEqual("ui_slider_handle", slider.handleRect.GetComponent<Image>().sprite.name);
        Assert.AreSame(ShapeFactory.Plate, border.sprite);   // viền đổi màu tier lúc chạy
        Assert.AreSame(ShapeFactory.Plate, hero.sprite);     // nút màu hero
        Assert.AreSame(ShapeFactory.Plate, page.sprite);     // nền phủ kín màn
    }

    [Test]
    public void ArtLibrary_EveryCardAndGearHasOwnArt_CombatUiArtLoads()
    {
        var cards = CardLibrary.TeamDeck();
        cards.AddRange(System.Array.ConvertAll(CardLibrary.RewardPool, m => m()));
        cards.Add(CardLibrary.Dread(Hero.Kael, 0f, 0));
        cards.Add(CardLibrary.Brine());
        var missing = new System.Collections.Generic.List<string>();
        foreach (var c in cards) if (GameArt.ArtLibrary.Card(c) == null) missing.Add("card " + c.title);
        foreach (EquipSlot s in System.Enum.GetValues(typeof(EquipSlot)))
            if (GameArt.ArtLibrary.EquipmentSlot(s) == null) missing.Add("slot " + s);
        foreach (var e in EquipmentLibrary.All)
            if (GameArt.ArtLibrary.Equipment(e) == GameArt.ArtLibrary.EquipmentSlot(e.slot)) missing.Add("gear " + e.name);
        foreach (var n in new[] { "card_frame", "card_cost_orb", "end_turn", "hp_bar_frame", "tooltip_box" })
            if (CombatArt.Get(n) == null) missing.Add("combat " + n);
        foreach (var d in EnemyRoster.Defs.Values)
            if (EnemyRoster.LoadSprite(d) == null) missing.Add("enemy " + d.name);
        CollectionAssert.IsEmpty(missing, string.Join(", ", missing));
        Assert.Greater(CombatArt.Get("hp_bar_frame").border.x, 0f, "hp_bar_frame cần viền 9-slice");
    }

    [Test]
    public void GearSlot_IconAndTextInsideFrame_TextColumnAligned_EmptyShowsDimSlotIcon()
    {
        root = new GameObject("Slot0", typeof(RectTransform));
        ((RectTransform)root.transform).sizeDelta = new Vector2(900, 140);   // ô ở màn Equipment, thấp nhất trong 3 kiểu
        var v = root.AddComponent<GearSlotView>();
        v.icon = Make("Icon", Color.white);
        TMPro.TMP_Text T(string n)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            return UiKit.Text((RectTransform)go.transform, "", 30);
        }
        v.slotText = T("Slot"); v.nameText = T("Name"); v.statsText = T("Stats");

        v.Show(null, EquipSlot.Weapon);

        // mép trong thanh đồng: Inner lùi 5px, viền skin ở GearFrameScale ~17px
        float edgeX = 450 - 5 - 17, edgeY = 70 - 5 - 17;
        foreach (var g in new Graphic[] { v.icon, v.slotText, v.nameText, v.statsText })
        {
            Vector2 p = g.rectTransform.anchoredPosition, half = g.rectTransform.sizeDelta / 2;
            Assert.LessOrEqual(Mathf.Abs(p.y) + half.y, edgeY, g.name + " chạm viền trên/dưới");
            Assert.LessOrEqual(Mathf.Abs(p.x) + half.x, edgeX, g.name + " chạm viền trái/phải");
        }
        Assert.AreEqual(v.slotText.rectTransform.anchoredPosition.x, v.statsText.rectTransform.anchoredPosition.x);
        Assert.AreEqual(v.nameText.rectTransform.sizeDelta.x, v.statsText.rectTransform.sizeDelta.x);
        Assert.Greater(v.slotText.rectTransform.anchoredPosition.x - v.slotText.rectTransform.sizeDelta.x / 2,
            v.icon.rectTransform.anchoredPosition.x + v.icon.rectTransform.sizeDelta.x / 2, "cột chữ nằm bên phải icon");
        Assert.IsTrue(v.icon.enabled);
        Assert.AreSame(GameArt.ArtLibrary.EquipmentSlot(EquipSlot.Weapon), v.icon.sprite);
        Assert.Less(v.icon.color.a, 1f);
    }

    [Test]
    public void GearSlot_FixedLayout_KeepsPrefabPositions_StillAutoSizesText()
    {
        root = new GameObject("Slot0", typeof(RectTransform));
        ((RectTransform)root.transform).sizeDelta = new Vector2(1020, 140);   // hàng ở màn Equipment: ô icon riêng + ô mô tả
        var v = root.AddComponent<GearSlotView>();
        v.fixedLayout = true;
        v.icon = Make("Icon", Color.white);
        v.icon.rectTransform.anchoredPosition = new Vector2(-440, 0);
        v.icon.rectTransform.sizeDelta = new Vector2(100, 100);
        var go = new GameObject("Name", typeof(RectTransform));
        go.transform.SetParent(root.transform, false);
        v.nameText = UiKit.Text((RectTransform)go.transform, "", 30);
        v.nameText.rectTransform.anchoredPosition = new Vector2(80, 6);
        v.nameText.rectTransform.sizeDelta = new Vector2(796, 30);
        v.statsText = UiKit.Text((RectTransform)new GameObject("Stats", typeof(RectTransform)).transform, "", 24);
        v.statsText.transform.SetParent(root.transform, false);

        v.Show(null, EquipSlot.Weapon);

        Assert.AreEqual(new Vector2(-440, 0), v.icon.rectTransform.anchoredPosition);
        Assert.AreEqual(new Vector2(100, 100), v.icon.rectTransform.sizeDelta);
        Assert.AreEqual(new Vector2(80, 6), v.nameText.rectTransform.anchoredPosition);
        Assert.AreEqual(new Vector2(796, 30), v.nameText.rectTransform.sizeDelta);
        Assert.IsTrue(v.nameText.enableAutoSizing, "chữ vẫn tự co cho vừa ô");
    }

    [Test]
    public void UiKitText_UsesWhiteFace_NotProjectDefaultBlack()
    {
        root = new GameObject("Root", typeof(RectTransform));
        var t = UiKit.Text((RectTransform)root.transform, "x", 20);
        Assert.AreEqual(Color.white, t.fontSharedMaterial.GetColor(TMPro.ShaderUtilities.ID_FaceColor));
    }

    [Test]
    public void Background_SirenFightUsesOwn_OtherElitesShareElite()
    {
        Assert.AreEqual("underdocks_siren", EnemyRoster.Background(Biome.Underdocks, RunMap.NodeType.Elite, new[] { "Sluice Siren" }).name);
        Assert.AreEqual("underdocks_elite", EnemyRoster.Background(Biome.Underdocks, RunMap.NodeType.Elite, new[] { "Drowned Bosun" }).name);
        Assert.AreEqual("underdocks_boss", EnemyRoster.Background(Biome.Underdocks, RunMap.NodeType.Boss, new[] { "Bilgemaw" }).name);
    }
}
