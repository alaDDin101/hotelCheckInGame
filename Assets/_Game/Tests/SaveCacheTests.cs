using System.IO;
using System.Reflection;
using CheckoutAtDawn.Core;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class SaveCacheTests
    {
        string backup;
        bool hadFile;

        [SetUp]
        public void SetUp()
        {
            hadFile = File.Exists(SaveStore.PathName);
            backup = hadFile ? File.ReadAllText(SaveStore.PathName) : null;
            ClearCache();
            var seed = new SaveData();
            seed.stars = 3;
            SaveStore.Write(seed);
        }

        [TearDown]
        public void TearDown()
        {
            if (hadFile)
            {
                File.WriteAllText(SaveStore.PathName, backup);
            }
            else if (File.Exists(SaveStore.PathName))
            {
                File.Delete(SaveStore.PathName);
            }

            ClearCache();
        }

        [Test]
        public void SecondLoadReturnsCachedSaveWithoutRereadingDisk()
        {
            var first = SaveStore.Load();
            Assert.AreEqual(3, first.stars);

            var overwritten = new SaveData();
            overwritten.stars = 99;
            File.WriteAllText(SaveStore.PathName, JsonUtility.ToJson(overwritten, true));

            var second = SaveStore.Load();
            Assert.AreSame(first, second);
            Assert.AreEqual(3, second.stars);
        }

        [Test]
        public void WriteIsVisibleToTheNextLoad()
        {
            SaveStore.Load();

            var next = new SaveData();
            next.stars = 11;
            next.masterVolume = 0.4f;
            SaveStore.Write(next);

            var loaded = SaveStore.Load();
            Assert.AreEqual(11, loaded.stars);
            Assert.AreEqual(0.4f, loaded.masterVolume);
        }

        static void ClearCache()
        {
            var field = typeof(SaveStore).GetField("cached", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field);
            field.SetValue(null, null);
        }
    }
}
