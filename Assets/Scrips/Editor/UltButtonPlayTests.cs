using System.Collections;
using Combat;
using NUnit.Framework;
using RunMap;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Nút Ultimate là chân dung nhân vật: tối + viền đá khi chưa dùng được, huy hiệu ghi chi phí / FREE / LOCKED (trận thật).</summary>
public class UltButtonPlayTests : CombatTestBase
{
    [UnityTest]
    public IEnumerator UltButton_PortraitDimmedUntilUsable_BadgeShowsCostFreeLocked()
    {
        yield return StartFight(CardLibrary.Slash);
        var frame = GameObject.Find("Ult_Kael").GetComponent<SpriteRenderer>();
        var face = frame.transform.Find("Face").GetComponent<SpriteRenderer>();
        Assert.IsNull(frame.transform.Find("Veil"), "không phủ xám, chỉ đổi màu");
        var badge = frame.GetComponentInChildren<TMPro.TMP_Text>();

        cm.ultPoints = 0;
        cm.RefreshUltBar();
        Assert.AreSame(GameArt.ArtLibrary.Portrait(Hero.Kael), face.sprite);
        Assert.Less(face.color.r, 1f, "chưa đủ điểm: chân dung tối");
        Assert.IsNotEmpty(badge.text);
        StringAssert.DoesNotContain("Kael", badge.text, "chân dung đã cho biết là ai, bỏ tên");

        cm.ultPoints = 5;
        cm.RefreshUltBar();
        Assert.AreEqual(Color.white, face.color);
        Assert.AreEqual(HeroInfo.Color(Hero.Kael), frame.color, "dùng được: viền màu nhân vật");

        cm.heroes[0].insane = true;
        cm.RefreshUltBar();
        StringAssert.Contains("LOCKED", badge.text);

        cm.heroes[0].insane = false;
        cm.heroes[0].freeUlt = true;
        cm.ultPoints = 0;
        cm.RefreshUltBar();
        StringAssert.Contains("FREE", badge.text);
        Assert.AreEqual(Color.white, face.color, "Ultimate miễn phí: dùng được dù không có điểm");
    }

    [UnityTest]
    public IEnumerator UltButton_ShowsCostAndDimmed_DuringBattleStartBanner()
    {
        RunState.NewRun(123);
        Time.timeScale = 1f;   // banner "Battle Start" ~0.9s: vài frame đầu vẫn đang hiện banner
        SceneManager.LoadScene("SampleScene");
        yield return null;
        yield return null;
        var frame = GameObject.Find("Ult_Kael").transform;
        Assert.IsNotEmpty(frame.GetComponentInChildren<TMPro.TMP_Text>().text, "huy hiệu không được trống lúc vào trận");
        Assert.Less(frame.Find("Face").GetComponent<SpriteRenderer>().color.r, 1f, "chưa tới lượt: chân dung tối ngay từ đầu");
    }

    [UnityTest]
    public IEnumerator UltHint_PointsBottomLeft_NotTheTopPartyPanels()
    {
        yield return StartFight(CardLibrary.Slash);
        PlayerPrefs.DeleteKey(GameUI.Hints.Key("ultimate"));
        while (GameUI.Hints.Current != null) GameUI.Hints.Dismiss();
        cm.ultPoints = 5;
        cm.RefreshUltBar();
        StringAssert.Contains("bottom-left", GameUI.Hints.Current, "góc trên trái cũng có chân dung (ô máu/sanity)");
    }
}
