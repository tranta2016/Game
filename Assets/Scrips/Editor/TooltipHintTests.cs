using System.Linq;
using Combat;
using GameUI;
using NUnit.Framework;
using UnityEngine;

public class TooltipHintTests
{
    static bool Has(CardData c, string keyword) => Glossary.For(c).Any(l => l.Contains(keyword));

    [Test]
    public void Glossary_ListsOnlyKeywordsTheCardUses()
    {
        Assert.IsEmpty(Glossary.For(CardLibrary.Slash()));                 // chỉ gây sát thương
        Assert.IsTrue(Has(CardLibrary.Guard(), "Block"));
        Assert.IsTrue(Has(CardLibrary.BattleCry(), "Strength"));
        Assert.IsTrue(Has(CardLibrary.BattleCry(), "Power"));
        Assert.IsTrue(Has(CardLibrary.FocusMind(), "Sanity"));

        var dread = CardLibrary.Dread(Hero.Kael, 30, 2);
        Assert.IsTrue(Has(dread, "Dread"));
        Assert.IsTrue(Has(dread, "Sanity"));

        foreach (var v in CardLibrary.AllVariants("Heavy Blow"))  // Finisher / Patient Strike: Retain + Combo
            if (v.retain) Assert.IsTrue(Has(v, "Retain"), v.title);
        var finisher = CardLibrary.AllVariants("Heavy Blow").Find(v => v.title == "Finisher");
        Assert.IsTrue(Has(finisher, "Combo"));
        var crippling = CardLibrary.AllVariants("Sweep").Find(v => v.title == "Crippling Sweep");
        Assert.IsTrue(Has(crippling, "Weak"));
        var slam = CardLibrary.AllVariants("Shield Bash").Find(v => v.title == "Body Slam");
        Assert.IsTrue(Has(slam, "Block"));
    }

    const string A = "test_hint_a", B = "test_hint_b";

    [SetUp, TearDown]
    public void ResetHints()
    {
        PlayerPrefs.DeleteKey(Hints.Key(A));
        PlayerPrefs.DeleteKey(Hints.Key(B));
        Hints.ClearQueue();
    }

    [Test]
    public void Hints_ShowOneAtATime_AndOnlyOnceEver()
    {
        Hints.Request(A, "first");
        Hints.Request(A, "first again");   // trùng → bỏ
        Hints.Request(B, "second");
        Assert.AreEqual("first", Hints.Current);

        Hints.Dismiss();
        Assert.AreEqual("second", Hints.Current);
        Hints.Dismiss();
        Assert.IsNull(Hints.Current);

        Hints.ClearQueue();                // trận mới
        Hints.Request(A, "first");
        Assert.IsNull(Hints.Current, "đã xem thì không hiện lại");
    }
}
