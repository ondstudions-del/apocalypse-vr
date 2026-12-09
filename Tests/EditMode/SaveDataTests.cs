using Apocalypse.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Apocalypse.Tests.EditMode
{
    public class SaveDataTests
    {
        [Test]
        public void DictionarySurrogate_SetAndGet()
        {
            var d = new DictionarySurrogate();
            d.Set("rifle", 2);
            Assert.AreEqual(2, d.Get("rifle"));
            Assert.AreEqual(0, d.Get("missing"));
        }

        [Test]
        public void SaveData_JsonRoundTrip_PreservesCoins()
        {
            var original = new SaveData { Coins = 150, HighestWaveOverall = 7 };
            original.UnlockedWeapons.Add("shotgun_pump");
            string json = JsonUtility.ToJson(original);
            var loaded = JsonUtility.FromJson<SaveData>(json);
            Assert.AreEqual(150, loaded.Coins);
            Assert.AreEqual(7, loaded.HighestWaveOverall);
            Assert.Contains("shotgun_pump", loaded.UnlockedWeapons);
        }
    }
}
