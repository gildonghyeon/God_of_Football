using System;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 나만의 팀 모드의 '온라인' 탭: 내 친구 코드, 친구 추가, 친구 목록과 친구 대전
    public partial class CareerPrototypeUI
    {
        public Func<OnlineView> OnlineViewSource;        // 온라인 탭을 그릴 때 지금 상태
        public Action OnOnlineOpen;                      // 온라인 탭을 열었을 때 (내 팀 올리기)
        public Action<string> OnFriendFind;              // 친구 코드로 찾기
        public Action<string> OnFriendPlay;              // 이 친구와 대전 (계정 번호)
        public Action<string> OnFriendRemove;            // 친구 목록에서 빼기

        const int OnlineTab = 1, SettingsTab = 2;
        public bool OnlineTabOpen { get { return place == Where.Club && clubTab == OnlineTab && !DialogOpen && !IsMatchPlaying; } }

        // 서버 일이 끝나 화면을 다시 그림 (온라인 탭을 보고 있을 때만)
        public void RefreshOnline() { if (OnlineTabOpen && lastClubView != null) ShowClubMode(lastClubView); }

        void BuildOnline(Transform page)
        {
            var v = OnlineViewSource != null ? OnlineViewSource() : null;
            currentParent = Section(page, "온라인 친구 대전", true);
            Label("친구의 나만의 팀과 친선 경기를 합니다.\n보상과 순위는 없고 친구별 전적만 남습니다.", 19, 58).color = PixelTheme.TextDim;
            if (v == null || !v.available)
            {
                Label("이 기기에서는 온라인을 쓸 수 없습니다.", 20, 50).color = PixelTheme.TextDim;
                return;
            }
            if (!v.signedIn)
            {
                Label("구글 계정으로 로그인하면 친구 코드가 생기고 친구와 겨룰 수 있습니다.", 19, 56).color = PixelTheme.TextDim;
                PixelButton("구글 계정으로 로그인", () => { if (OnSettingsAccount != null) OnSettingsAccount(); }, Parent, 72f, PixelTheme.PurpleFill, PixelTheme.PurpleEdge);
                return;
            }

            ClubModeScreen.FriendCode(Parent, font, FriendMatch.Pretty(v.code));
            string code = FriendMatch.Pretty(v.code);
            PixelButton("코드 복사", () => { GUIUtility.systemCopyBuffer = code; SetStatus("친구 코드를 복사했습니다."); }, Parent, 56f, PixelTheme.QuietFill, PixelTheme.QuietEdge).GetComponentInChildren<Text>().fontSize = 22;
            if (!string.IsNullOrEmpty(v.message)) Label(v.message, 17, 46).color = PixelTheme.TextDim;

            currentParent = Section(page, "친구 추가", true);
            var input = NameField(Parent, "친구 코드 (예: ABCD-EFGH)", 12);
            var find = PixelButton(v.busy ? "확인하는 중..." : "찾기", () => { if (OnFriendFind != null) OnFriendFind(input.text); }, Parent, 64f);
            find.interactable = !v.busy;

            currentParent = Section(page, "친구 목록 · " + v.friends.Count + " / " + FriendMatch.MaxFriends, true);
            if (v.friends.Count == 0) Label("아직 친구가 없습니다.\n친구에게 내 코드를 알려 주거나, 친구 코드를 넣어 찾아보세요.", 18, 60).color = PixelTheme.TextDim;
            for (int i = 0; i < v.friends.Count; i++)
            {
                var f = v.friends[i];
                var row = ClubModeScreen.FriendRow(Parent, font, f, i);
                string id = f.playerId, name = f.teamName;
                var play = PixelButton("대전", () => { if (OnFriendPlay != null) OnFriendPlay(id); }, row, 0f);
                Place(play, .58f, .52f, .98f, .94f, 22);
                play.interactable = !v.busy;
                var remove = PixelButton("삭제", () => ShowConfirm("친구 삭제", name + "을(를) 친구 목록에서 뺄까요?\n전적도 함께 지워집니다.", 80f, "삭제", () => { if (OnFriendRemove != null) OnFriendRemove(id); }),
                    row, 0f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
                Place(remove, .58f, .08f, .98f, .46f, 17);
            }
        }

        // 줄 안의 버튼 자리
        static void Place(Button b, float x0, float y0, float x1, float y1, int fontSize)
        {
            var r = (RectTransform)b.transform;
            var le = b.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true;
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero;
            b.GetComponentInChildren<Text>().fontSize = fontSize;
        }

        // 친구 코드로 찾은 팀: 보여 주고 친구로 추가할지
        public void ShowFriendFound(PublicTeam team, int kitIndex, bool already, Action add)
        {
            var inner = BuildDialog("친구 팀을 찾았습니다", already ? "이미 친구 목록에 있는 팀입니다." : "이 팀을 친구로 추가할까요?", 34f, 20);
            ClubModeScreen.FriendTeam(inner, font, team, kitIndex);
            if (!already) PixelButton("친구로 추가", () => { CloseDialog(); if (add != null) add(); }, inner, 72f, PixelTheme.PurpleFill, PixelTheme.PurpleEdge);
            PixelButton(already ? "닫기" : "취소", () => CloseDialog(), inner, 60f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
        }
    }
}
