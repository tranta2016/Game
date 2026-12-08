using System.Collections;
using Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Tooltip khi rê chuột vào icon ý định / trạng thái của quái và icon trạng thái chung của đội (trận thật).</summary>
public class StatusTooltipPlayTests : CombatTestBase
{
    static Vector3 Center(Transform t) => t.GetComponent<SpriteRenderer>().bounds.center;

    [UnityTest]
    public IEnumerator EnemyIntentAndStatus_PartyStatusIcons_ExplainOnHover()
    {
        yield return StartFight(CardLibrary.Slash);
        var foe = Foe;

        // Ý định: trỏ vào icon thì giải thích đúng loại, trỏ ra chỗ trống thì không
        var intent = foe.transform.Find("IntentIcon") ?? foe.transform.Find("IntentBg");
        string tip = foe.IntentTipAt(Center(intent), "Kael");
        Assert.IsNotNull(tip, "trỏ vào icon ý định phải có tooltip");
        StringAssert.Contains($"<b>{foe.current.type}</b>", tip);
        Assert.IsNull(foe.IntentTipAt(new Vector3(-9f, -5f, 0), "Kael"));

        // Trạng thái quái
        foe.vulnerable = 2;
        foe.Refresh();
        var status = foe.transform.Find("Statuses/Status0");
        StringAssert.Contains("Vulnerable 2", foe.StatusTipAt(Center(status)));

        // Trạng thái chung của đội: icon thay cho chữ, có tooltip
        cm.party.thorns = 3;
        cm.party.ward = 5;
        cm.party.Refresh();
        var thorns = cm.party.transform.Find("Statuses/Status0");
        Assert.AreEqual("status_thorns", thorns.GetComponent<SpriteRenderer>().sprite.name);
        StringAssert.Contains("Thorns 3", cm.party.StatusTipAt(Center(thorns)));
        StringAssert.Contains("Ward 5", cm.party.StatusTipAt(Center(cm.party.transform.Find("Statuses/Status1"))));
        Assert.AreEqual("", cm.party.transform.Find("Status").GetComponent<TMPro.TMP_Text>().text, "đã có icon thì không ghi chữ nữa");
    }
}
