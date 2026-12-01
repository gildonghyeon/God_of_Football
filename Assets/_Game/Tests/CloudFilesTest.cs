using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyFootballCareer.Tests
{
    // 클라우드 저장의 파일 쪽 점검: 올릴 내용 읽기, 불러올 때 이 기기 저장을 남기기, 잘못된 저장 거부, 창 열기. 서버에는 접속하지 않고 진짜 저장 폴더도 쓰지 않습니다.
    public class CloudFilesTest
    {
        string root;
        CareerSaveSystem career, club;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Application.temporaryCachePath, "cloud-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            CareerSaveSystem.TestMode = true;
            CareerSaveSystem.RootOverride = root;
            GuardState.Clear();
            career = new CareerSaveSystem("career.json"); club = new CareerSaveSystem("club.json");
        }

        [TearDown]
        public void TearDown()
        {
            GuardState.Clear(); CareerSaveSystem.RootOverride = null;
            try { Directory.Delete(root, true); } catch { }
        }

        static SaveData Data(string name, bool team = false, long money = 100)
        {
            return new SaveData { player = new PlayerData { playerName = name, shooting = 50 }, money = money, teamMode = team };
        }

        int Archived() { return Directory.GetFiles(root, "*.archived-*").Length; }

        [Test]
        public void CloudSaveReplacesBothFilesAndKeepsOld()
        {
            var local = new CloudLocal(career, club);
            Assert.IsTrue(career.TrySave(Data("Cloud", false, 777), out _)); Assert.IsTrue(club.TrySave(Data("CloudClub", true), out _));
            var cloud = CloudSnapshot.Unpack(local.Read().Pack("me"), "me");
            Assert.Throws<InvalidDataException>(() => CloudSnapshot.Unpack(cloud.Pack("me"), "other"));   // 다른 계정의 저장
            Assert.IsTrue(career.TrySave(Data("Device"), out _)); Assert.IsTrue(club.TrySave(Data("DeviceClub", true), out _));
            string device = local.Read().Hash;
            Assert.AreNotEqual(device, cloud.Hash);
            Assert.IsNull(local.Import(cloud));
            Assert.AreEqual(cloud.Hash, local.Read().Hash);
            Assert.IsTrue(career.TryLoad(out var d, out string m), m);
            Assert.AreEqual("Cloud", d.player.playerName); Assert.AreEqual(777, d.money);
            Assert.AreEqual(4, Archived());   // 본 파일 2 + 백업 2
            Assert.AreEqual(0, Directory.GetFiles(root, "*.incoming").Length);
        }

        [Test]
        public void BadCloudSaveChangesNothing()
        {
            var local = new CloudLocal(career, club);
            Assert.IsTrue(career.TrySave(Data("Device"), out _)); Assert.IsTrue(club.TrySave(Data("DeviceClub", true), out _));
            var now = local.Read();
            Assert.IsNotNull(local.Import(new CloudSnapshot { career = "{}", club = now.club }));
            Assert.IsNotNull(local.Import(new CloudSnapshot { career = now.career, club = now.career }));   // 나만의 팀 자리에 선수 키우기 저장
            Assert.IsNotNull(local.Import(new CloudSnapshot { career = now.club, club = now.club }));
            Assert.AreEqual(now.Hash, local.Read().Hash);
            Assert.AreEqual(0, Archived());
        }

        [Test]
        public void ReadReportsMissingAndBroken()
        {
            var local = new CloudLocal(career, club);
            var s = local.Read();
            Assert.IsTrue(s.Empty); Assert.IsFalse(s.broken);
            Assert.IsTrue(career.TrySave(Data("A"), out _));
            s = local.Read();
            Assert.IsNotNull(s.career); Assert.IsNull(s.club); Assert.IsFalse(s.broken);
            File.WriteAllText(club.FilePath, "GOF1:AAAA");
            Assert.IsTrue(local.Read().broken);
        }

        [Test]
        public void BaseAndCopyFiles()
        {
            var local = new CloudLocal(career, club);
            Assert.IsNull(local.LoadBase());
            local.SaveBase(new CloudBase { playerId = "p", writeLock = "w", hash = "h", hadClub = true });
            var b = local.LoadBase();
            Assert.AreEqual("p", b.playerId); Assert.AreEqual("w", b.writeLock); Assert.AreEqual("h", b.hash); Assert.IsTrue(b.hadClub);
            local.SaveBase(null);
            Assert.IsNull(local.LoadBase());
            Assert.IsTrue(career.TrySave(Data("A"), out _));
            Assert.IsNull(local.KeepCopy(local.Read()));
            var copies = Directory.GetFiles(root, "*.cloud-*");
            Assert.AreEqual(1, copies.Length);
            File.Copy(copies[0], career.FilePath, true);   // 사본은 이름만 되돌리면 열림
            Assert.IsTrue(career.TryLoad(out var d, out string m), m);
            Assert.AreEqual("A", d.player.playerName);
        }

        [UnityTest]
        public IEnumerator AccountWindowsOpen()
        {
            var go = new GameObject("UI");
            var boot = go.AddComponent<CareerBootstrap>();
            yield return null; yield return null;
            var ui = go.GetComponent<CareerPrototypeUI>();
            Action none = () => { };
            ui.ShowAccount(new AccountView { title = "로그인하지 않음", message = "", signIn = none });
            yield return null;
            Assert.IsTrue(ui.AccountOpen);
            ui.ShowAccount(new AccountView { title = "로그인 중", message = "브라우저", cancel = none });
            yield return null;
            ui.ShowAccount(new AccountView { title = "로그인됨", message = "클라우드와 같습니다.", last = "마지막 확인", signedIn = true, upload = none, signOut = none });
            yield return null;
            Assert.IsTrue(ui.AccountOpen);
            var a = new CloudSideView { title = "이 기기", saved = "마지막 저장", career = "선수 · 시즌 1", club = "없음", exists = true };
            var b = new CloudSideView { title = "클라우드", saved = "저장 없음" };
            ui.ShowCloudChoice(a, b, none, null); yield return null;
            ui.ShowCloudChoice(b, a, null, none); yield return null;
            ui.ShowCloudChoice(a, a, none, none); yield return null;
            Assert.IsFalse(ui.AccountOpen);
            UnityEngine.Object.Destroy(go);
            yield return null;
        }
    }
}
