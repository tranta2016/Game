using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Slider âm lượng ở Settings (Main Menu) và Pause Menu: bấm vào slider phải tới được slider và đổi giá trị.</summary>
public class VolumeSliderPlayTests
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    float vol, sfx, ui, music;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        vol = GameUI.GameSettings.Volume; sfx = GameUI.GameSettings.SfxVolume; ui = GameUI.GameSettings.UiVolume; music = GameUI.GameSettings.MusicVolume;
        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        GameUI.GameSettings.Volume = vol; GameUI.GameSettings.SfxVolume = sfx; GameUI.GameSettings.UiVolume = ui; GameUI.GameSettings.MusicVolume = music;
        Time.timeScale = 1f;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MenuVolumeSliders_ClickReachesSlider_AndChangesValue()
    {
        var menu = Object.FindAnyObjectByType<GameUI.MainMenu>();
        ((Button)typeof(GameUI.MainMenu).GetField("settingsButton", Private).GetValue(menu)).onClick.Invoke();
        yield return null;
        AssertClicksWork(menu.GetComponentsInChildren<Slider>());
    }

    [UnityTest]
    public IEnumerator Menu_PlaysMenuMusic_MusicSliderSetsVolume()
    {
        yield return null;
        var src = GameObject.Find("Music")?.GetComponent<AudioSource>();
        Assert.IsNotNull(src, "Main Menu phải bật nhạc");
        Assert.IsTrue(src.isPlaying && src.loop);
        Assert.AreEqual(GameAudio.Music.Menu, src.clip.name);
        GameUI.GameSettings.MusicVolume = 0f;
        Assert.AreEqual(0f, src.volume, "slider Music về 0 thì tắt nhạc ngay");
    }

    [UnityTest]
    public IEnumerator PauseVolumeSliders_ClickReachesSlider_AndChangesValue()
    {
        var pause = Object.FindAnyObjectByType<GameUI.PauseMenu>();
        typeof(GameUI.PauseMenu).GetMethod("Open", Private).Invoke(pause, null);
        yield return null;
        AssertClicksWork(pause.GetComponentsInChildren<Slider>());
        typeof(GameUI.PauseMenu).GetMethod("Close", Private).Invoke(pause, null);
    }

    /// <summary>Bấm ở 80% chiều dài mỗi slider như chuột thật (raycast của EventSystem → pointerDown): phải trúng slider và giá trị lên ~0.8.</summary>
    static void AssertClicksWork(Slider[] sliders)
    {
        Assert.AreEqual(4, sliders.Length, "4 slider âm lượng đang hiện");
        var report = new List<string>();
        bool allOk = true;
        foreach (var s in sliders)
        {
            var c = new Vector3[4];
            ((RectTransform)s.transform).GetWorldCorners(c);   // Canvas Overlay: toạ độ world = pixel màn hình
            var p = new Vector2(Mathf.Lerp(c[0].x, c[2].x, 0.8f), (c[0].y + c[2].y) / 2f);
            var ped = new PointerEventData(EventSystem.current) { position = p, pressPosition = p, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, hits);
            var top = hits.Count > 0 ? hits[0].gameObject : null;
            s.value = 0.2f;
            if (top != null)
            {
                ped.pointerPressRaycast = ped.pointerCurrentRaycast = hits[0];
                ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerDownHandler);
            }
            bool ok = top != null && top.GetComponentInParent<Slider>() == s && s.value > 0.5f;
            allOk &= ok;
            report.Add($"{s.name}: top={(top ? top.name : "none")} in={(top ? top.transform.parent?.name : "-")} value={s.value:0.00} screen=({p.x:0},{p.y:0})/{Screen.width}x{Screen.height}");
        }
        Debug.Log("VolumeSliders:\n" + string.Join("\n", report));
        Assert.IsTrue(allOk, string.Join("\n", report));
    }
}
