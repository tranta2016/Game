using System.Linq;
using Combat;
using GameUI;
using NUnit.Framework;
using UnityEngine;

public class DeckScreenPopupTests
{
    [Test]
    public void DeckGroups_HeroOrderThenNeutralThenStatus_SortedByCost()
    {
        var groups = DeckScreen.Groups(new[]
        {
            CardLibrary.Brine(), CardLibrary.Spark(), CardLibrary.HeavyBlow(),
            CardLibrary.TeamStrike(), CardLibrary.Slash(), CardLibrary.Guard(),
        });
        CollectionAssert.AreEqual(new[] { "Kael", "Brann", "Lyra", "Neutral", "Status" },
            groups.Select(g => g.label.Split(' ')[0]).ToArray());
        CollectionAssert.AreEqual(new[] { "Slash", "Heavy Blow" }, groups[0].cards.Select(c => c.title).ToArray());
    }

    [Test]
    public void DeckScreen_Show_OpensWithEveryCard()
    {
        var go = UiKit.Canvas("DeckScreenTest", 600).gameObject;
        var ds = go.AddComponent<DeckScreen>();
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        try
        {
            typeof(DeckScreen).GetMethod("Awake", flags).Invoke(ds, null);   // EditMode không tự gọi Awake
            DeckScreen.Show("Deck", new[] { CardLibrary.Slash(), CardLibrary.Guard() });
            Assert.IsTrue(DeckScreen.IsOpen);
            Assert.AreEqual(2, go.GetComponentsInChildren<CardUiView>().Length);   // template tắt nên không tính
        }
        finally
        {
            typeof(DeckScreen).GetMethod("Close", flags).Invoke(ds, null);
            typeof(DeckScreen).GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
            Object.DestroyImmediate(go);
        }
    }

    const string A = "test_concept_a", B = "test_concept_b";

    [SetUp, TearDown]
    public void ResetPopups()
    {
        PlayerPrefs.DeleteKey(ConceptPopup.Key(A));
        PlayerPrefs.DeleteKey(ConceptPopup.Key(B));
        ConceptPopup.ClearQueue();
        ConceptPopup.Suppressed = false;
    }

    [Test]
    public void ConceptPopup_ShowsOneAtATime_AndOnlyOnceEver()
    {
        ConceptPopup.Request(A);
        ConceptPopup.Request(A);   // trùng → bỏ
        ConceptPopup.Request(B);
        Assert.AreEqual(A, ConceptPopup.Current);

        ConceptPopup.Dismiss();
        Assert.AreEqual(B, ConceptPopup.Current);
        ConceptPopup.Dismiss();
        Assert.IsFalse(ConceptPopup.IsOpen);

        ConceptPopup.Request(A);
        Assert.IsFalse(ConceptPopup.IsOpen, "đã xem thì không hiện lại");
    }

    [Test]
    public void ConceptPopup_Suppressed_ShowsNothingAndKeepsUnseen()
    {
        ConceptPopup.Suppressed = true;
        ConceptPopup.Request(A);
        Assert.IsFalse(ConceptPopup.IsOpen);
        Assert.AreEqual(0, PlayerPrefs.GetInt(ConceptPopup.Key(A), 0));
    }
}
