using System;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 나만의 팀 모드의 '온라인' 탭: 내 친구 코드, 친구 찾기, 받은·보낸 친구 요청, 친구 목록과 친구 대전
    public partial class CareerPrototypeUI
    {
        public Func<OnlineView> OnlineViewSource;        // 온라인 탭을 그릴 때 지금 상태
        public Action OnOnlineOpen;                      // 온라인 탭을 열었을 때 (내 팀 올리기, 친구 목록 새로)
        public Action<string> OnFriendFind;              // 친구 코드로 찾기
        public Action<string> OnFriendView;              // 이 사람의 팀 보기 (계정 번호)
        public Action<string> OnFriendPlay;              // 이 친구와 대전
        public Action<string> OnFriendRemove;            // 친구 끊기
        public Action<string> OnFriendLive;              // 이 친구에게 실시간 대전 초대
        public Action<string> OnFriendRecord;            // 이 친구와의 전적 창
        public Action<string> OnFriendAccept;            // 받은 요청 수락
        public Action<string> OnFriendDecline;           // 받은 요청 거절
        public Action<string> OnFriendCancel;            // 보낸 요청 취소

        const int LeagueTab = 1, OnlineTab = 2, SettingsTab = 3;   // 나만의 팀 아래 탭: 팀 · 리그 · 온라인 · 설정
        public bool OnlineTabOpen { get { return place == Where.Club && clubTab == OnlineTab && !DialogOpen && !IsMatchPlaying; } }

        // 서버 일이 끝나 화면을 다시 그림 (온라인 탭을 보고 있을 때만)
        public void RefreshOnline() { if (OnlineTabOpen && lastClubView != null) ShowClubMode(lastClubView); }

        void BuildOnline(Transform page)
        {
            var v = OnlineViewSource != null ? OnlineViewSource() : null;
            currentParent = Section(page, "친구 코드", true);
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

            string code = FriendMatch.Pretty(v.code);
            ClubModeScreen.FriendCode(Parent, font, code);
            PixelButton("코드 복사", () => { GUIUtility.systemCopyBuffer = code; SetStatus("친구 코드를 복사했습니다."); }, Parent, 56f, PixelTheme.QuietFill, PixelTheme.QuietEdge).GetComponentInChildren<Text>().fontSize = 22;
            if (!string.IsNullOrEmpty(v.message)) Label(v.message, 17, 46).color = PixelTheme.TextDim;

            currentParent = Section(page, "친구 찾기", true);
            var input = NameField(Parent, "친구 코드 (예: ABCD-EFGH)", 12);
            var find = PixelButton(v.busy ? "확인하는 중..." : "찾기", () => { if (OnFriendFind != null) OnFriendFind(input.text); }, Parent, 64f);
            find.interactable = !v.busy;
            Label("찾은 팀을 보고 친구 요청을 보낼 수 있습니다. 상대가 수락하면 서로 친구가 됩니다.", 16, 44).color = PixelTheme.TextDim;

            if (!string.IsNullOrEmpty(v.listsText)) { currentParent = Section(page, "친구", true); Label(v.listsText, 18, 50).color = PixelTheme.TextDim; }

            if (v.incoming.Count > 0)
            {
                currentParent = Section(page, "받은 친구 요청 · " + v.incoming.Count, true);
                for (int i = 0; i < v.incoming.Count; i++)
                {
                    var f = v.incoming[i]; string id = f.playerId;
                    var row = ClubModeScreen.FriendRow(Parent, font, f, i);
                    Place(PixelButton("수락", () => { if (OnFriendAccept != null) OnFriendAccept(id); }, row, 0f, PixelTheme.PurpleFill, PixelTheme.PurpleEdge), .58f, .52f, .98f, .94f, 21, !v.busy);
                    Place(PixelButton("팀 보기", () => { if (OnFriendView != null) OnFriendView(id); }, row, 0f, PixelTheme.QuietFill, PixelTheme.QuietEdge), .58f, .08f, .775f, .46f, 16, true);
                    Place(PixelButton("거절", () => { if (OnFriendDecline != null) OnFriendDecline(id); }, row, 0f, PixelTheme.QuietFill, PixelTheme.QuietEdge), .785f, .08f, .98f, .46f, 16, !v.busy);
                }
            }

            currentParent = Section(page, "친구 목록 · " + v.friends.Count + " / " + FriendMatch.MaxFriends, true);
            if (v.friends.Count == 0) Label("아직 친구가 없습니다.\n친구에게 내 코드를 알려 주거나, 친구 코드로 찾아 요청을 보내 보세요.", 18, 60).color = PixelTheme.TextDim;
            for (int i = 0; i < v.friends.Count; i++)
            {
                var f = v.friends[i]; string id = f.playerId;
                bool busy = v.busy;
                ClubModeScreen.FriendRow(Parent, font, f, i, () => ShowFriendMenu(f, busy));   // 줄을 누르면 메뉴 (친구 삭제는 '팀 보기' 화면에서)
            }

            if (v.outgoing.Count > 0)
            {
                currentParent = Section(page, "보낸 친구 요청 · " + v.outgoing.Count, true);
                for (int i = 0; i < v.outgoing.Count; i++)
                {
                    var f = v.outgoing[i]; string id = f.playerId;
                    var row = ClubModeScreen.FriendRow(Parent, font, f, i);
                    Place(PixelButton("팀 보기", () => { if (OnFriendView != null) OnFriendView(id); }, row, 0f, PixelTheme.QuietFill, PixelTheme.QuietEdge), .58f, .52f, .98f, .94f, 18, true);
                    Place(PixelButton("요청 취소", () => { if (OnFriendCancel != null) OnFriendCancel(id); }, row, 0f, PixelTheme.QuietFill, PixelTheme.QuietEdge), .58f, .08f, .98f, .46f, 16, !v.busy);
                }
            }
        }

        // 친구 메뉴: 큰 버튼 네 개 (대전·실시간 대전 / 팀 보기·전적)
        void ShowFriendMenu(FriendRowView f, bool busy)
        {
            string id = f.playerId;
            string info = f.record + (string.IsNullOrEmpty(f.status) ? "" : "\n● " + f.status);
            var inner = BuildDialog(f.teamName, info, 64f, 20);
            Action<string, Action, Color, Color, bool> big = (label, act, fill, edge, on) =>
            {
                var b = PixelButton(label, () => { CloseDialog(); act(); }, inner, 68f, fill, edge);   // 선수 키우기의 경기 버튼과 같은 높이
                b.interactable = on;
            };
            big("오프라인 대전", () => { if (OnFriendPlay != null) OnFriendPlay(id); }, PixelTheme.AccentFill, PixelTheme.Accent, !busy);
            big("온라인 대전", () => { if (OnFriendLive != null) OnFriendLive(id); }, PixelTheme.PurpleFill, PixelTheme.PurpleEdge, !busy);
            big("팀 보기", () => { if (OnFriendView != null) OnFriendView(id); }, PixelTheme.QuietFill, PixelTheme.QuietEdge, true);
            big("전적", () => { if (OnFriendRecord != null) OnFriendRecord(id); }, PixelTheme.QuietFill, PixelTheme.QuietEdge, true);
            CloseButton("닫기", () => CloseDialog(), inner);
        }

        // 줄 안의 버튼 자리
        static void Place(Button b, float x0, float y0, float x1, float y1, int fontSize, bool on)
        {
            var r = (RectTransform)b.transform;
            var le = b.GetComponent<LayoutElement>(); if (le != null) le.ignoreLayout = true;
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero;
            b.GetComponentInChildren<Text>().fontSize = fontSize;
            b.interactable = on;
        }
    }
}
