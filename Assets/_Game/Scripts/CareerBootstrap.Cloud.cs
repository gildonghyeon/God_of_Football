using System;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 로그인과 클라우드 저장
    public partial class CareerBootstrap
    {
        CloudSync cloud;        // 지원하지 않는 기기이거나 자동 점검 중이면 null
        bool choicePrompted;    // 이번에 시작 화면에 온 뒤 저장 고르기를 이미 보여 줬는지

        void StartCloud()
        {
            if (CareerSaveSystem.TestMode) return;   // 자동 점검은 서버에 접속하지 않음
            var backend = CloudBackends.Create();
            if (backend == null) return;
            cloudBackend = backend; onlineBackend = backend as IOnlineBackend;
            cloud = new CloudSync(backend, new CloudLocal(saves, clubSaves));
            cloud.Changed += CloudChanged;
            cloud.Imported += CloudImported;
            CareerSaveSystem.Saved += CloudSaved;
            ui.OnAccount = ShowCloudChoice; ui.OnSettingsAccount = SettingsAccount; ui.SettingsAccountText = SettingsAccountText;
            ui.NeedsChoice = () => cloud != null && cloud.Phase == CloudPhase.NeedChoice;
            ui.IsSignedIn = () => cloud != null && cloud.Connected;
            _ = cloud.Start();
        }

        void CloseCloud()
        {
            if (cloud == null) return;
            CareerSaveSystem.Saved -= CloudSaved;
            if (cloud.Phase == CloudPhase.SigningIn) cloud.CancelSignIn();
            cloud.Close();
            cloud = null; cloudBackend = null; onlineBackend = null;
        }

        bool timedSave;   // 30초 자동 저장처럼 행동이 아닌 저장 (바로 올리지 않고 5분마다 묶어서)
        void CloudSaved()
        {
            cloud.MarkDirty();
            if (!timedSave) cloud.RequestSoon();   // 행동할 때마다 올림
        }

        void CloudSoon() { if (cloud != null) cloud.RequestSoon(); }
        // 시작 화면에 왔을 때: 골라야 하는 상태면 양쪽을 다시 읽어 최신으로 보여 줌
        void CloudOnMenu()
        {
            if (cloud == null) return;
            if (cloud.Phase == CloudPhase.NeedChoice) _ = cloud.Sync(); else cloud.RequestSoon();
        }
        void ForgetCloudBase() { if (cloud != null) cloud.ForgetBase(); else new CloudLocal(saves, clubSaves).SaveBase(null); }

        // 저장을 바꿔도 되는 화면: 시작 화면, 첫 선수 만들기 화면
        bool CanChoose { get { return !blocked && !retiring && !inClub && !inTitle && (inMenu || current == null); } }

        void TickCloud()
        {
            if (cloud == null) return;
            cloud.Tick(Time.unscaledDeltaTime);
            TickOnline();
            if (accountChanged)
            {
                accountChanged = false;
                ui.RefreshSettingsAccount();
                if (OnlineReady != onlineShown) { onlineShown = OnlineReady; ui.RefreshOnline(); if (onlineShown && inClub) _ = PublishTeam(); }   // 로그인·로그아웃하면 온라인 탭을 다시 (입력 중인 칸을 지우지 않게 그때만)
                if (ui.AccountOpen)
                {
                    if (cloud.Phase == CloudPhase.NeedChoice && CanChoose) ShowCloudChoice(); else OpenAccount();
                }
            }
            if (cloud.Phase == CloudPhase.NeedChoice && !choicePrompted && CanChoose && !ui.DialogOpen) ShowCloudChoice();
        }

        bool accountChanged;
        void CloudChanged() { accountChanged = true; }   // 화면은 프레임마다 한 번만 바꿈

        void OpenAccount()
        {
            if (cloud == null) return;
            var v = new AccountView { message = cloud.Message, signedIn = cloud.Connected, working = cloud.Phase == CloudPhase.Busy };
            switch (cloud.Phase)
            {
                case CloudPhase.SigningIn:
                    v.title = "로그인 중"; v.cancel = () => cloud.CancelSignIn(); break;
                case CloudPhase.SignedOut:
                    v.title = "로그인하지 않음"; v.signIn = () => { _ = cloud.SignIn(); }; break;
                default:
                    v.title = cloud.Phase == CloudPhase.NeedChoice ? "저장을 골라야 합니다" : cloud.Phase == CloudPhase.Failed ? "올리지 못했습니다" : "로그인됨";
                    if (cloud.LastSynced != null) v.last = "마지막 확인 " + cloud.LastSynced.Value.ToString("M월 d일 HH:mm");
                    if (cloud.Phase == CloudPhase.NeedChoice)
                    {
                        if (CanChoose) v.choose = ShowCloudChoice;
                        else v.message = "이 기기와 클라우드의 저장이 다릅니다. 모드 선택 화면으로 나가면 고를 수 있습니다.";
                    }
                    else if (cloud.Phase != CloudPhase.Busy) v.upload = UploadNow;
                    v.signOut = () => ConfirmSignOut(OpenAccount);
                    break;
            }
            ui.ShowAccount(v);
        }

        void ConfirmSignOut(Action after)
        {
            ui.ShowConfirm("로그아웃할까요?", "이 기기의 저장은 그대로 남습니다.\n다시 로그인할 때까지 클라우드에 올리지 않습니다.", 120f, "로그아웃", () =>
            {
                if (cloud == null) return;
                cloud.SignOut();
                ui.RefreshSettingsAccount();
                if (after != null) after();
            });
        }

        // 시작 화면과 설정 탭: 로그인했으면 로그아웃, 아니면 바로 로그인 (진행은 창으로 보여 줌)
        void SettingsAccount()
        {
            if (cloud == null) return;
            if (cloud.Connected) { ConfirmSignOut(() => ui.SetStatus(cloud.Message)); return; }
            if (cloud.Phase == CloudPhase.SignedOut) _ = cloud.SignIn();
            OpenAccount();
        }

        string SettingsAccountText()
        {
            if (cloud == null || !cloud.Connected) return "로그인하면 행동할 때마다 클라우드에도 저장되어, 다른 기기에서 이어서 할 수 있습니다.";
            if (cloud.Phase == CloudPhase.NeedChoice) return "이 기기와 클라우드의 저장이 다릅니다. 모드 선택 화면으로 나가면 고를 수 있습니다.";
            if (cloud.Phase == CloudPhase.Failed) return cloud.Message;
            return "로그인됨 · 행동할 때마다 클라우드에 저장합니다." + (cloud.LastSynced != null ? "\n마지막 저장 " + cloud.LastSynced.Value.ToString("M월 d일 HH:mm") : "");
        }

        void UploadNow()
        {
            QuietSave();
            _ = cloud.Sync();
        }

        // ---------- 저장 고르기 ----------
        static CloudSideView Side(string title, CloudSnapshot s, MatchSettings ms)
        {
            var v = new CloudSideView { title = title, saved = "저장 없음" };
            if (s == null || s.Empty) return v;
            v.exists = true;
            if (s.savedUtcTicks > 0 && s.savedUtcTicks <= DateTime.MaxValue.Ticks) v.saved = "마지막 저장 " + new DateTime(s.savedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy년 M월 d일 HH:mm");
            if (!CareerSaveSystem.TryParsePlain(s.career, out var a)) { v.career = "열 수 없음"; return v; }
            v.career = (a.noActivePlayer ? "육성 중인 선수 없음" : a.player.playerName + " · 시즌 " + Mathf.Max(1, a.season.seasonNumber)) + " · 은퇴 선수 " + (a.legends != null ? a.legends.Count : 0) + "명";
            v.club = s.club == null ? "없음" : CareerSaveSystem.TryParsePlain(s.club, out var b) ? b.myClub.name + " · " + ms.DivisionName(b.season.division) + " · 시즌 " + b.season.seasonNumber : "열 수 없음";
            return v;
        }

        void ShowCloudChoice()
        {
            var c = cloud != null ? cloud.Choice : null;
            if (c == null || !CanChoose) return;
            choicePrompted = true;
            Action device = null, fromCloud = null;
            if (!c.device.Empty) device = () => { if (!CanChoose || cloud.Choice != c) return; choicePrompted = false; _ = cloud.ChooseDevice(); };
            if (c.cloud != null && !c.cloud.Empty) fromCloud = () =>
            {
                if (!CanChoose || cloud.Choice != c) return;
                if (!cloud.ChooseCloud()) ui.SetStatus(cloud.Message);
            };
            ui.ShowCloudChoice(Side("이 기기", c.device, matchSettings), Side("클라우드", c.cloud, matchSettings), device, fromCloud);
        }

        // 클라우드 저장을 불러온 뒤: 처음부터 다시 읽음
        void CloudImported()
        {
            current = null; training = null; club = null; retiring = false; inClub = false; carryLegends = null;
            ui.ReplayTeamMode = false;
            GuardState.Clear();
            LoadClub();
            LoadAndShow(null);
            ui.SetStatus("클라우드 저장을 불러왔습니다.");
        }
    }
}
