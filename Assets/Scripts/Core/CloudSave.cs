using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DungeonSaveRecord
{
    public string id;
    public int bestRoom;
    public int bestKills;
    public int clears;
}

[Serializable]
public class SaveSnapshot
{
    public int version = 2;
    public int bestScore;
    public string village;
    public long savedAt;
    public int selectedClass;
    public string selectedDungeon;
    public string owned;
    public string weapon;
    public string armor;
    public string charm;
    public int bestRoom;
    public int bestKills;
    public int endlessBestRoom;
    public int endlessBestKills;
    public int endlessBestCoins;
    public int endlessRuns;
    public List<DungeonSaveRecord> dungeons = new List<DungeonSaveRecord>();
}

/// <summary>
/// Облачные сохранения Яндекс Игр. Снимок PlayerPrefs отправляется в player.setData,
/// при старте более новый снимок применяется поверх локальных данных.
/// </summary>
public static class CloudSave
{
    private const string TimestampKey = "cloud_saved_at";
    private static bool dirty;
    private static float dirtySince;

    public static void RequestSave()
    {
        dirty = true;
        dirtySince = Time.unscaledTime;
    }

    public static void Tick()
    {
        if (!dirty) return;
        if (!YandexSDK.Supported)
        {
            dirty = false;
            return;
        }
        if (!YandexSDK.Ready || !YandexSDK.PlayerReady) return;
        if (Time.unscaledTime - dirtySince < 0.75f) return;
        Flush();
    }

    public static void Flush()
    {
        if (!dirty) return;
        if (!YandexSDK.Supported)
        {
            dirty = false;
            return;
        }
        if (!YandexSDK.Ready || !YandexSDK.PlayerReady) return;
        dirty = false;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        PlayerPrefs.SetString(TimestampKey, now.ToString());
        PlayerPrefs.Save();
        var snapshot = Capture(now);
        YandexSDK.SaveData(JsonUtility.ToJson(snapshot));
    }

    public static void Load()
    {
        YandexSDK.LoadCloud();
    }

    public static bool Upgrade(SaveSnapshot snapshot)
    {
        if(snapshot==null || snapshot.version<1 || snapshot.version>2) return false;
        if(snapshot.version==1) { snapshot.bestScore=0; snapshot.version=2; }
        return true;
    }

    public static void ApplyCloud(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            CloudUnavailable();
            return;
        }

        SaveSnapshot cloud = null;
        try
        {
            cloud = JsonUtility.FromJson<SaveSnapshot>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudSave] parse: " + e.Message);
        }
        if(cloud!=null && cloud.version>2) return;
        if (!Upgrade(cloud))
        {
            CloudUnavailable();
            return;
        }

        long localAt = 0;
        long.TryParse(PlayerPrefs.GetString(TimestampKey, "0"), out localAt);
        if (cloud.savedAt <= localAt)
        {
            // Локальный снимок не старше облака — отправляем его наверх.
            RequestSave();
            return;
        }

        ApplySnapshot(cloud);
        PlayerPrefs.SetString(TimestampKey, cloud.savedAt.ToString());
        PlayerPrefs.Save();
        MetaProgress.Reload();
        if (Game.I != null && Game.I.UI != null) Game.I.UI.RefreshProgressUI();
        Debug.Log("[CloudSave] applied cloud save " + cloud.savedAt);
    }

    public static void CloudUnavailable()
    {
        // Облака нет или игрок ещё не авторизован — сохраняем локально.
        RequestSave();
    }

    private static SaveSnapshot Capture(long savedAt)
    {
        var snapshot = new SaveSnapshot
        {
            savedAt = savedAt,
            village=JsonUtility.ToJson(Village.I),
            bestScore=PlayerPrefs.GetInt("paper_best_score",0),
            selectedClass = PlayerPrefs.GetInt(MetaProgress.ClassKey, (int)HeroClass.Mage),
            selectedDungeon = PlayerPrefs.GetString(MetaProgress.DungeonKey, "crypt"),
            owned = PlayerPrefs.GetString(MetaProgress.OwnedKey, ""),
            weapon = PlayerPrefs.GetString(MetaProgress.WeaponKey, ""),
            armor = PlayerPrefs.GetString(MetaProgress.ArmorKey, ""),
            charm = PlayerPrefs.GetString(MetaProgress.CharmKey, ""),
            bestRoom = PlayerPrefs.GetInt("best_room", 0),
            bestKills = PlayerPrefs.GetInt("best_kills", 0),
            endlessBestRoom = PlayerPrefs.GetInt("endless_best_room", 0),
            endlessBestKills = PlayerPrefs.GetInt("endless_best_kills", 0),
            endlessBestCoins = PlayerPrefs.GetInt("endless_best_coins", 0),
            endlessRuns = PlayerPrefs.GetInt("endless_runs", 0)
        };
        foreach (var dungeon in Data.Dungeons)
        {
            snapshot.dungeons.Add(new DungeonSaveRecord
            {
                id = dungeon.Id,
                bestRoom = PlayerPrefs.GetInt("best_room_" + dungeon.Id, 0),
                bestKills = PlayerPrefs.GetInt("best_kills_" + dungeon.Id, 0),
                clears = PlayerPrefs.GetInt("clears_" + dungeon.Id, 0)
            });
        }
        return snapshot;
    }

    private static void ApplySnapshot(SaveSnapshot snapshot)
    {
        PlayerPrefs.SetInt(MetaProgress.ClassKey, Mathf.Clamp(snapshot.selectedClass, 0, Data.HeroClasses.Count-1));
        string dungeon = Data.FindDungeon(snapshot.selectedDungeon) != null
            ? snapshot.selectedDungeon
            : "crypt";
        PlayerPrefs.SetString(MetaProgress.DungeonKey, dungeon);
        PlayerPrefs.SetString(MetaProgress.OwnedKey, snapshot.owned ?? "");
        PlayerPrefs.SetString(MetaProgress.WeaponKey, snapshot.weapon ?? "");
        PlayerPrefs.SetString(MetaProgress.ArmorKey, snapshot.armor ?? "");
        PlayerPrefs.SetString(MetaProgress.CharmKey, snapshot.charm ?? "");
        PlayerPrefs.SetInt("best_room", snapshot.bestRoom);
        PlayerPrefs.SetInt("best_kills", snapshot.bestKills);
        PlayerPrefs.SetInt("endless_best_room", snapshot.endlessBestRoom);
        PlayerPrefs.SetInt("endless_best_kills", snapshot.endlessBestKills);
        PlayerPrefs.SetInt("endless_best_coins", snapshot.endlessBestCoins);
        PlayerPrefs.SetInt("endless_runs", snapshot.endlessRuns);
        if (snapshot.dungeons != null)
        {
            foreach (var record in snapshot.dungeons)
            {
                if (record == null || Data.FindDungeon(record.id) == null) continue;
                PlayerPrefs.SetInt("best_room_" + record.id, record.bestRoom);
                PlayerPrefs.SetInt("best_kills_" + record.id, record.bestKills);
                PlayerPrefs.SetInt("clears_" + record.id, record.clears);
            }
        }
        Village.Restore(snapshot.village);
        PlayerPrefs.SetInt(MetaProgress.SaveVersionKey, 2);
        PlayerPrefs.SetInt("paper_best_score",Mathf.Max(snapshot.bestScore,PlayerPrefs.GetInt("paper_best_score",0)));
    }
}
