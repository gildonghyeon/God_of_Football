using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace MyFootballCareer
{
    // 휴대폰: 뒤로 가기 버튼, 화면 속도, 경기 영상 중 화면 꺼짐 막기, 처음 안내, 테스트용 오류 기록
    public partial class CareerPrototypeUI
    {
        enum Where { None, Title, Menu, Creation, RetireCreation, Career, Club, ClubTeam }
        Where place;

        void SetupMobile() { Application.targetFrameRate = 60; }   // 휴대폰의 기본값(30)보다 부드럽게

        void TickMobile()
        {
            if (pendingOffline != null && !IsMatchPlaying && overlay == null && (ceremony == null || !ceremony.Active))
            { var r = pendingOffline; pendingOffline = null; ShowOfflineReward(r); }   // 경기 중에 미뤄 둔 '다시 오셨군요!' 창
            else if (queuedPopups.Count > 0 && !IsMatchPlaying && overlay == null && (ceremony == null || !ceremony.Active))
            { var p = queuedPopups[0]; queuedPopups.RemoveAt(0); ShowPopup(p.title, p.body, p.height); }   // 다른 창이 다 닫힌 뒤 차례로
            int sleep = IsMatchPlaying ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            if (Screen.sleepTimeout != sleep) Screen.sleepTimeout = sleep;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();   // 안드로이드의 뒤로 가기
#endif
        }

        // 다른 창이 다 닫힌 뒤에 띄울 알림 (보상 안내 등)
        readonly System.Collections.Generic.List<(string title, string body, float height)> queuedPopups = new System.Collections.Generic.List<(string, string, float)>();
        public void QueuePopup(string title, string body, float height) { queuedPopups.Add((title, body, height)); }

        // 뒤로 가기: 열린 창 닫기 → 앞 화면 → 끝낼지 묻기
        public void Back()
        {
            if (IsMatchPlaying || (ceremony != null && ceremony.Active)) return;   // 경기 영상·시상식은 화면의 버튼으로
            if (overlay != null) { PressClose(); return; }
            switch (place)
            {
                case Where.Career:
                    if (pages[0] != null && !pages[0].gameObject.activeSelf) SetPage(0);
                    else if (OnExitToMenu != null) OnExitToMenu();
                    break;
                case Where.Club:
                    if (clubTab == 1) { clubTab = 0; ShowClubMode(lastClubView); }
                    else if (OnClubBack != null) OnClubBack();
                    break;
                case Where.ClubTeam: if (OnClubTeamBack != null) OnClubTeamBack(); break;
                case Where.RetireCreation: if (OnCancelCreation != null) OnCancelCreation(); break;
                case Where.Title: case Where.Menu: case Where.Creation:
                    ShowConfirm("게임을 끝낼까요?", "진행 상황은 저장되어 있습니다.", 60f, "끝내기", Application.Quit);
                    break;
            }
        }

        // 창의 닫는 버튼을 눌러 줌 (닫힌 뒤의 동작까지 그대로). 닫는 버튼이 없는 창은 그대로 둠
        static readonly string[] CloseLabels = { "취소", "닫기", "뒤로", "나중에", "확인", "받기" };
        void PressClose()
        {
            var buttons = overlay.GetComponentsInChildren<Button>(false);
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                if (!buttons[i].interactable) continue;
                var label = buttons[i].GetComponentInChildren<Text>();
                if (label == null) continue;
                foreach (string c in CloseLabels)
                    if (label.text == c || label.text == "◀ " + c || (c == "나중에" && label.text.StartsWith(c, StringComparison.Ordinal))) { buttons[i].onClick.Invoke(); return; }
            }
        }

        // 첫 선수를 만든 뒤 한 번 보여 주는 안내
        public void ShowFirstGuide()
        {
            ShowPopup("처음 오셨군요!",
                "홈   노력 포인트가 시간마다 쌓입니다.\n게임을 꺼도 쌓입니다. 능력치를 강화하세요.\n\n"
                + "경기   시즌 경기로 승격에 도전하세요. 경기마다 체력 1을 쓰고,\n체력은 시간이 지나면 다시 찹니다. 시즌이 끝나면 이적 제안이 와요.\n\n"
                + "미션   출석과 일일 미션 보상을 받으세요.\n\n"
                + "커리어   시즌이 끝나면 은퇴할 수 있습니다.\n은퇴 선수 " + ClubSystem.FoundLegends + "명을 모으면 나만의 팀을 만듭니다.", 400f, null, 21);
        }

        // 설정 탭: 버전과 오류 기록 복사
        void BuildTestSection(Transform page)
        {
            currentParent = Section(page, "테스트", true);
            Label("버전 " + Application.version + "\n문제가 생기면 기록을 복사해 개발자에게 보내 주세요. (기기 종류와 오류 내용만 담깁니다)", 20, 92).color = PixelTheme.TextDim;
            PixelButton("오류 기록 복사", () =>
            {
                GUIUtility.systemCopyBuffer = ErrorLog.Report();
                ShowPopup("복사했습니다", "메신저 등에 붙여 넣어 보내 주세요.", 60f);
            }, Parent, 68f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
        }
    }
}
