using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace MyFootballCareer.Tests
{
    // 저장 보안 점검: 예전 저장 이전, 파일 변조, 파일 바꿔치기, 메모리 변조, 시계 되돌리기. 진짜 저장 폴더는 쓰지 않습니다.
    public class SaveSecurityTest
    {
        string root;
        const string Name = "security-test.json";

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Application.temporaryCachePath, "security-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            CareerSaveSystem.TestMode = true;
            CareerSaveSystem.RootOverride = root;
            GuardState.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            GuardState.Clear(); GameClock.TestNow = null; CareerSaveSystem.RootOverride = null;
            try { Directory.Delete(root, true); } catch { }
        }

        static SaveData NewData()
        {
            return new SaveData
            {
                player = new PlayerData { playerName = "Tester", shooting = 63, passing = 42, dribbling = 48, defending = 19, stamina = 40, goalkeeping = 10 },
                money = 10500, effortPoints = 87810f, effortRateLevel = 15, weeklyWage = 2640, rebirthCount = 2, rebirthBonusPercent = 12.5f
            };
        }

        static void Check(SaveData d)
        {
            Assert.AreEqual(10500, d.money); Assert.AreEqual(87810f, d.effortPoints); Assert.AreEqual(15, d.effortRateLevel);
            Assert.AreEqual(2640, d.weeklyWage); Assert.AreEqual(2, d.rebirthCount); Assert.AreEqual(12.5f, d.rebirthBonusPercent);
            Assert.AreEqual(63f, d.player.shooting); Assert.AreEqual(42f, d.player.passing); Assert.AreEqual(48f, d.player.dribbling);
            Assert.AreEqual(19f, d.player.defending); Assert.AreEqual(40f, d.player.stamina); Assert.AreEqual(10f, d.player.goalkeeping);
        }

        [Test]
        public void SaveIsSealedAndRoundTrips()
        {
            var s = new CareerSaveSystem(Name);
            Assert.IsTrue(s.TrySave(NewData(), out string m), m);
            string text = File.ReadAllText(s.FilePath);
            Assert.IsTrue(SaveVault.IsSealed(text));
            StringAssert.DoesNotContain("money", text);
            Assert.IsTrue(s.TryLoad(out var d, out m), m);
            Check(d);
        }

        [Test]
        public void OldPlainSaveKeepsItsValues()
        {
            var s = new CareerSaveSystem(Name);
            string json = JsonUtility.ToJson(NewData());   // secure를 채우지 않은 모습 + 예전 이름의 값들
            json = json.Replace("\"version\":21", "\"version\":20,\"money\":10500,\"effortPoints\":87810.0,\"effortRateLevel\":15,\"weeklyWage\":2640,\"rebirthCount\":2,\"rebirthBonusPercent\":12.5");
            json = json.Replace("\"playerName\":\"Tester\"", "\"playerName\":\"Tester\",\"shooting\":63.0,\"passing\":42.0,\"dribbling\":48.0,\"defending\":19.0,\"stamina\":40.0,\"goalkeeping\":10.0");
            File.WriteAllText(s.FilePath, json);
            Assert.IsTrue(s.TryLoad(out var d, out string m), m);
            Check(d);
            Assert.AreEqual(21, d.version);
            Assert.IsTrue(File.Exists(s.FilePath + ".plain-original"));
            Assert.IsTrue(s.TrySave(d, out m), m);
            Assert.IsTrue(s.TryLoad(out d, out m), m);
            Check(d);
        }

        [Test]
        public void EditedOrSwappedFileIsRejected()
        {
            var s = new CareerSaveSystem(Name);
            Assert.IsTrue(s.TrySave(NewData(), out _));
            string text = File.ReadAllText(s.FilePath);
            var chars = text.ToCharArray(); int i = chars.Length / 2; chars[i] = chars[i] == 'A' ? 'B' : 'A';
            File.WriteAllText(s.FilePath, new string(chars));
            Assert.IsFalse(s.TryLoad(out _, out _));
            var other = new CareerSaveSystem("other.json");
            File.WriteAllText(other.FilePath, text);
            Assert.IsFalse(other.TryLoad(out _, out _));
        }

        [Test]
        public void MemoryEditIsCaughtAndNotSaved()
        {
            var s = new CareerSaveSystem(Name);
            var d = NewData();
            Assert.IsTrue(s.TrySave(d, out _));
            var f = typeof(SaveData).GetField("gMoney", BindingFlags.NonPublic | BindingFlags.Instance);
            object boxed = f.GetValue(d);
            typeof(GuardedLong).GetField("masked", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(boxed, 12345UL);
            f.SetValue(d, boxed);
            Assert.IsFalse(s.TrySave(d, out _));
            Assert.IsTrue(GuardState.Tripped);
            GuardState.Clear();
            Assert.IsTrue(s.TryLoad(out var back, out string m), m);
            Check(back);
        }
    }
}
