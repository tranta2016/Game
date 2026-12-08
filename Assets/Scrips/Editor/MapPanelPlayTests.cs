using System.Collections;
using System.Linq;
using NUnit.Framework;
using RunMap;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Panel phòng trên bản đồ, dựng thật trong Play Mode.</summary>
public class MapPanelPlayTests
{
    string realSave;
    MapPanel panel;

    // Vào Play Mode ở SetUp: domain reload làm mất closure của lambda nếu yield EnterPlayMode ngay trong thân test
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        realSave = RunState.SavePath;
        RunState.SavePath = System.IO.Path.Combine(Application.temporaryCachePath, "panel_test_run.json");
        GameUI.ConceptPopup.Suppressed = true;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (panel != null) Object.Destroy(panel.gameObject);
        RunState.Clear();
        RunState.SavePath = realSave;
        GameUI.ConceptPopup.Suppressed = false;
        yield return new ExitPlayMode();
    }

    static string Label(MapPanel.Item i) => i.go.GetComponentInChildren<TMPro.TMP_Text>().text;
    static MapPanel.Item Back(MapPanel p) => p.items.Find(i => i.card == null && Label(i).StartsWith("<b>Back</b>"));

    [UnityTest]
    public IEnumerator RestEpiphany_FiveCardGrid_PickShowsForms_BackKeepsSameForms()
    {
        RunState.NewRun(1234);   // bộ bài đầu run: 13 lá khác tên đều bừng tỉnh được
        var p = panel = MapPanel.Spawn();
        yield return null;
        p.OpenRest(() => { });
        p.items.First(i => Label(i).StartsWith("<b>Epiphany</b>")).button.onClick.Invoke();
        yield return null;

        var cards = p.items.Where(i => i.card != null).ToList();
        Assert.Greater(cards.Count, 5, "bộ bài đầu run phải đủ dài để thấy nhiều hàng");
        var grids = cards.Select(i => i.go.transform.parent).Distinct().ToList();
        Assert.AreEqual(1, grids.Count, "mọi lá nằm chung một lưới");
        Assert.AreEqual(5, grids[0].GetComponent<GridLayoutGroup>().constraintCount, "5 lá một hàng");
        Assert.IsNotNull(Back(p), "danh sách lá có nút Back");

        // Chọn một lá → biến thể + Back; Back → lại danh sách; chọn lại đúng lá đó → y các biến thể cũ
        int listCount = cards.Count;
        string picked = cards[0].card.title;
        cards[0].button.onClick.Invoke();
        yield return null;
        var forms = p.items.Where(i => i.card != null).Select(i => i.card.title).ToList();
        Assert.That(forms.Count, Is.InRange(1, 3));
        Assert.IsNotNull(Back(p), "màn biến thể có nút Back để chọn lá khác");

        Back(p).button.onClick.Invoke();
        yield return null;
        Assert.AreEqual(listCount, p.items.Count(i => i.card != null), "Back quay lại đủ danh sách lá");

        p.items.First(i => i.card != null && i.card.title == picked).button.onClick.Invoke();
        yield return null;
        CollectionAssert.AreEqual(forms, p.items.Where(i => i.card != null).Select(i => i.card.title).ToList(),
            "chọn lại cùng lá không được tung lại biến thể");
    }
}
