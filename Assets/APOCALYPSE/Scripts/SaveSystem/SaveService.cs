using System;
using System.IO;
using Apocalypse.Core;
using UnityEngine;

namespace Apocalypse.SaveSystem
{
    /// <summary>
    /// Local JSON persistence with backup + basic corruption recovery.
    /// Path: Application.persistentDataPath (works offline on all platforms).
    /// </summary>
    public class SaveService : MonoBehaviour
    {
        public static SaveService Instance { get; private set; }

        private const string FileName = "apocalypse_save.json";
        private const string BackupName = "apocalypse_save.bak.json";

        public SaveData Data { get; private set; } = new();

        private string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        private string BackupPath => Path.Combine(Application.persistentDataPath, BackupName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("SaveService");
            go.AddComponent<SaveService>();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    Data = Deserialize(File.ReadAllText(FilePath));
                    Validate(Data);
                    GameEvents.RaiseCoinsChanged(Data.Coins);
                    return;
                }

                if (File.Exists(BackupPath))
                {
                    Data = Deserialize(File.ReadAllText(BackupPath));
                    Validate(Data);
                    Save();
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveService] Load failed: {e.Message}. Trying backup.");
                try
                {
                    if (File.Exists(BackupPath))
                    {
                        Data = Deserialize(File.ReadAllText(BackupPath));
                        Validate(Data);
                        Save();
                        return;
                    }
                }
                catch (Exception e2)
                {
                    Debug.LogError($"[SaveService] Backup load failed: {e2.Message}");
                }
            }

            Data = new SaveData();
            Save();
        }

        public void Save()
        {
            try
            {
                Data.Version = SaveData.CurrentVersion;
                string json = JsonUtility.ToJson(Data, true);

                if (File.Exists(FilePath))
                    File.Copy(FilePath, BackupPath, true);

                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveService] Save failed: {e.Message}");
            }
        }

        public void ApplyRunResults(
            MapId map,
            DifficultyId difficulty,
            int wave,
            int kills,
            int bossKills,
            float surviveTime,
            int shotsFired,
            int shotsHit,
            int coinsEarned)
        {
            Data.Coins += coinsEarned;
            Data.TotalCoinsEarned += coinsEarned;
            Data.TotalKills += kills;
            Data.TotalBossKills += bossKills;
            Data.TotalSurviveTime += surviveTime;
            Data.TotalShotsFired += shotsFired;
            Data.TotalShotsHit += shotsHit;
            if (wave > Data.HighestWaveOverall) Data.HighestWaveOverall = wave;

            var record = Data.MapRecords.Find(r => r.Map == map && r.Difficulty == difficulty);
            if (record == null)
            {
                record = new MapRecord { Map = map, Difficulty = difficulty };
                Data.MapRecords.Add(record);
            }

            if (wave > record.BestWave) record.BestWave = wave;
            if (kills > record.BestKills) record.BestKills = kills;
            if (surviveTime > record.BestSurviveTime) record.BestSurviveTime = surviveTime;

            GameEvents.RaiseCoinsChanged(Data.Coins);
        }

        public bool TrySpend(int amount)
        {
            if (Data.Coins < amount) return false;
            Data.Coins -= amount;
            GameEvents.RaiseCoinsChanged(Data.Coins);
            Save();
            return true;
        }

        public void UnlockWeapon(string weaponId)
        {
            if (Data.UnlockedWeapons.Contains(weaponId)) return;
            Data.UnlockedWeapons.Add(weaponId);
            Save();
        }

        private static SaveData Deserialize(string json)
        {
            var data = JsonUtility.FromJson<SaveData>(json);
            return data ?? new SaveData();
        }

        private static void Validate(SaveData data)
        {
            if (data.Version < 1) data.Version = 1;
            data.UnlockedWeapons ??= new();
            data.UnlockedMaps ??= new();
            data.UnlockedCharacters ??= new();
            data.UnlockedOutfits ??= new();
            data.MapRecords ??= new();
            data.Settings ??= new SettingsSave();
            data.WeaponUpgrades ??= new DictionarySurrogate();
            if (data.UnlockedWeapons.Count == 0) data.UnlockedWeapons.Add("pistol_basic");
            if (data.Coins < 0) data.Coins = 0;
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) Save();
        }

        private void OnApplicationQuit() => Save();
    }
}
