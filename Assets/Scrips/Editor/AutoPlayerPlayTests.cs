using System.Collections;
using System.IO;
using Combat;
using GameBot;
using NUnit.Framework;
using RunMap;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Bot demo (Game.exe -autoplay): từ Menu tự vào run, đánh xong trận đầu rồi về bản đồ, không lỗi, không đụng save thật.</summary>
public class AutoPlayerPlayTests
{
    [UnityTest, Timeout(300000)]
    public IEnumerator AutoPlayer_FromMenu_FightsFirstCombat_BackToMap_KeepsRealSave()
    {
        yield return new EnterPlayMode();
        string realSave = RunState.SavePath;
        bool hadSave = File.Exists(realSave);
        var saveTime = hadSave ? File.GetLastWriteTimeUtc(realSave) : default;
        int hintSeen = PlayerPrefs.GetInt(GameUI.Hints.Key("play"), 0);
        float pause = AutoPlayer.Pause;
        AutoPlayer.Pause = 0.05f;   // demo thật nghỉ 0.8 s, test cho nhanh

        AutoPlayer.Begin();
        string botSave = RunState.SavePath;
        SceneManager.LoadScene("MainMenu");
        bool sawCombat = false, backOnMap = false;
        for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 240f;)
        {
            if (Object.FindAnyObjectByType<CombatManager>() != null) sawCombat = true;
            else if (sawCombat && Object.FindAnyObjectByType<MapManager>() != null) { backOnMap = true; break; }
            yield return null;
        }

        AutoPlayer.Stop();
        AutoPlayer.Pause = pause;
        RunState.Clear();
        if (File.Exists(botSave)) File.Delete(botSave);
        RunState.SavePath = realSave;
        Time.timeScale = 1f;
        yield return new ExitPlayMode();

        Assert.IsTrue(sawCombat, "bot không vào trận");
        Assert.IsTrue(backOnMap, "bot không đánh xong trận đầu để về bản đồ");
        Assert.AreNotEqual(realSave, botSave, "bot phải lưu vào file riêng");
        Assert.AreEqual(hadSave, File.Exists(realSave));
        if (hadSave) Assert.AreEqual(saveTime, File.GetLastWriteTimeUtc(realSave), "bot ghi đè save thật");
        Assert.AreEqual(hintSeen, PlayerPrefs.GetInt(GameUI.Hints.Key("play"), 0), "bot đánh dấu gợi ý là đã xem");
    }
}
