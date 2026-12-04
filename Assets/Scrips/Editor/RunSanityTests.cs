using NUnit.Framework;
using RunMap;

public class RunSanityTests
{
    [TearDown] public void Clean() => RunState.Clear();

    [Test]
    public void RelieveSanity_ClearsInsaneOnlyAtZero()
    {
        RunState.NewRun(1);
        RunState.Sanity[0] = 1f;  RunState.Insane[0] = true;   // Kael đầy, INSANE
        RunState.Sanity[1] = 0.3f; RunState.Insane[1] = true;

        RunState.RelieveSanity(RunState.TherapyRelief);
        Assert.AreEqual(0.6f, RunState.Sanity[0], 1e-4);
        Assert.IsTrue(RunState.Insane[0]);
        Assert.AreEqual(0f, RunState.Sanity[1]);
        Assert.IsFalse(RunState.Insane[1]);
    }

    [Test]
    public void RaiseSanity_GoesInsaneAtFull_AndCureResets()
    {
        RunState.NewRun(1);
        RunState.Sanity[2] = 0.85f;
        RunState.RaiseSanity(2, 0.20f);   // chưa có trang bị → không kháng
        Assert.AreEqual(1f, RunState.Sanity[2]);
        Assert.IsTrue(RunState.Insane[2]);

        RunState.CureInsane(2);
        Assert.AreEqual(0f, RunState.Sanity[2]);
        Assert.IsFalse(RunState.Insane[2]);

        RunState.Sanity[0] = 0.5f;
        RunState.RelieveSanity(0.25f, 0);  // chỉ Kael
        Assert.AreEqual(0.25f, RunState.Sanity[0], 1e-4);
        Assert.AreEqual(0f, RunState.Sanity[1]);
    }

    [Test]
    public void RestHeal_CapsAtMaxAndIgnoresFullHp()
    {
        RunState.NewRun(1);
        RunState.RestHeal();                 // -1 = đầy máu, không đổi
        Assert.AreEqual(-1, RunState.PartyHp);

        RunState.PartyMaxHp = 80; RunState.PartyHp = 10;
        RunState.RestHeal();
        Assert.AreEqual(34, RunState.PartyHp);
        RunState.PartyHp = 70;
        RunState.RestHeal();
        Assert.AreEqual(80, RunState.PartyHp);
    }
}
