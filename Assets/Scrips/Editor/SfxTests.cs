using GameAudio;
using GameUI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SfxTests
{
    [Test]
    public void EverySoundEventHasAtLeastOneShortClip()
    {
        foreach (var key in Sfx.All)
        {
            var clips = Sfx.Clips(key);
            Assert.IsNotEmpty(clips, $"Resources/Sfx/{key}/ trống hoặc sai tên");
            foreach (var c in clips)
                Assert.Less(c.length, 3.5f, $"{key}/{c.name} quá dài cho một hiệu ứng");
        }
    }

    [Test]
    public void VolumeSliders_ShowAndSaveEachCategory()
    {
        float master = GameSettings.Volume, sfx = GameSettings.SfxVolume, ui = GameSettings.UiVolume; // trả lại sau test
        var root = new GameObject("VolumeTestRoot", typeof(RectTransform));
        try
        {
            GameSettings.SfxVolume = 0.3f;
            var settings = Resources.Load<GameObject>("UI/MainMenu").transform.Find("Canvas/SettingsPage");
            var label = settings.Find("VolumeLabel").GetComponent<TMP_Text>();
            var template = settings.Find("VolumeSlider").GetComponent<Slider>();

            float bottom = VolumeSliders.Build(root.transform, label, template, 100f);
            var sliders = root.GetComponentsInChildren<Slider>();
            var labels = root.GetComponentsInChildren<TMP_Text>();
            Assert.AreEqual(3, sliders.Length);
            Assert.AreEqual(0.3f, sliders[1].value, 1e-4f, "Effects hiện đúng giá trị đang lưu");
            StringAssert.Contains("30%", labels[1].text);
            Assert.Less(bottom, 100f);

            sliders[2].value = 0.5f;
            Assert.AreEqual(0.5f, GameSettings.UiVolume, 1e-4f, "kéo slider Interface thì lưu");
            StringAssert.Contains("50%", labels[2].text);
        }
        finally
        {
            Object.DestroyImmediate(root);
            GameSettings.Volume = master;
            GameSettings.SfxVolume = sfx;
            GameSettings.UiVolume = ui;
        }
    }
}
