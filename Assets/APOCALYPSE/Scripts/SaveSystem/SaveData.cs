using System;
using System.Collections.Generic;
using Apocalypse.Core;

namespace Apocalypse.SaveSystem
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Coins;
        public List<string> UnlockedWeapons = new() { "pistol_basic" };
        public List<string> UnlockedMaps = new() { "City" };
        public List<string> UnlockedCharacters = new() { "default" };
        public List<string> UnlockedOutfits = new() { "default" };
        public DictionarySurrogate WeaponUpgrades = new();

        public int HighestWaveOverall;
        public int TotalKills;
        public int TotalBossKills;
        public float TotalSurviveTime;
        public int TotalShotsFired;
        public int TotalShotsHit;
        public int TotalCoinsEarned;

        public List<MapRecord> MapRecords = new();
        public SettingsSave Settings = new();
    }

    [Serializable]
    public class MapRecord
    {
        public MapId Map;
        public DifficultyId Difficulty;
        public int BestWave;
        public int BestKills;
        public float BestSurviveTime;
    }

    [Serializable]
    public class SettingsSave
    {
        public float MasterVolume = 1f;
        public float MusicVolume = 0.7f;
        public float SfxVolume = 1f;
        public int QualityProfile = 1; // 0 low, 1 mid, 2 high
        public bool ReduceCameraShake = false;
        public bool ReduceVibration = false;
        public bool ReduceGore = false;
        public float MouseSensitivity = 0.12f;
    }

    /// <summary>
    /// Unity JsonUtility cannot serialize Dictionary; use parallel lists.
    /// </summary>
    [Serializable]
    public class DictionarySurrogate
    {
        public List<string> Keys = new();
        public List<int> Values = new();

        public int Get(string key, int fallback = 0)
        {
            int i = Keys.IndexOf(key);
            return i >= 0 ? Values[i] : fallback;
        }

        public void Set(string key, int value)
        {
            int i = Keys.IndexOf(key);
            if (i >= 0) Values[i] = value;
            else
            {
                Keys.Add(key);
                Values.Add(value);
            }
        }
    }
}
