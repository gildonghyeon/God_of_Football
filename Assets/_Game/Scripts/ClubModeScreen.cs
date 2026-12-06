using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 나만의 팀 모드 화면에 보여 줄 데이터
    public class ClubModeView
    {
        public string name, tactic, division;
        public int kit, season, legends;
        public int squadCount;              // 선수단 인원 (최대 19)
        public float strength;
        public bool complete;               // 이번 시즌 경기를 모두 마침
        public string nextText = "";        // 다음 경기 안내 (예: 5라운드 · 홈 · 상대)
        public string nextOpponentId;       // 다음 경기 상대 (시즌이 끝났으면 null)
        public int round, rounds;
        public int w, d, l, gf, ga;
        public List<TableRowView> table = new List<TableRowView>();
        public List<string> recent = new List<string>();          // 최근 경기 (예: "승 2-1 상대")
        public List<ClubResultLine> results = new List<ClubResultLine>();   // 이번 시즌 치른 경기 전부 (1라운드부터)
        public List<RetiredPlayer> free = new List<RetiredPlayer>();   // 무료 영입 후보
        public List<SeasonSummary> history = new List<SeasonSummary>();
        public string leadersHeader;                                // 개인 순위 (우리 팀 선수끼리)
        public List<LeaderBlockView> leaders;
        public BestElevenSquadView best;
        public List<TrophyRecord> trophies = new List<TrophyRecord>();   // 나만의 팀 트로피 룸                            // 시즌이 끝나면 베스트 11 스쿼드
    }

    // 이번 시즌 경기 한 줄: 라운드, 홈/원정, 상대, 점수, 우리 팀 득점자
    public class ClubResultLine
    {
        public int round, gf, ga;
        public int index;                     // 시즌 경기 목록에서의 자리 (눌렀을 때 그 경기 결과를 엶)
        public bool home;
        public string opponent = "", goals = "";
    }

    // 게임을 켰을 때의 모드 선택 화면에 보여 줄 내용
    public class ModeSelectView
    {
        public string playerName, playerLine;     // 선수 키우기: 이름, "공격수 · 팀 · 2부 · 시즌 3"
        public int hair, skin, kit, boots;
        public bool gloves;                        // 키우는 선수가 골키퍼
        public bool noPlayer;                      // 육성 중인 선수 없음 (은퇴 뒤): 그림은 그림자처럼
        public bool hasClub;                       // 나만의 팀이 있으면 선택 가능
        public string clubName = "", clubLine = "";
        public int clubKit, legends, legendNeed;
    }

    // 나만의 팀 모드 화면의 카드들 (버튼은 CareerPrototypeUI가 붙임)
    public static class ClubModeScreen
    {
        static readonly Color Tile = new Color(.13f, .18f, .28f, 1f);
        static readonly Color RowA = new Color(.12f, .16f, .25f, 1f), RowB = new Color(.10f, .14f, .22f, 1f);
        static readonly Color MeRow = new Color(.42f, .33f, .10f, 1f);
        static readonly Color UpZone = new Color(.35f, .85f, .5f, 1f), DownZone = new Color(.95f, .4f, .4f, 1f);

        static RectTransform Box(Transform p, Color c, float h)
        {
            var b = MatchResultDialog.Block(p, h);
            var img = b.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            return b;
        }
        static Text L(Transform p, Font f, string s, int size, Color c, float x0, float y0, float x1, float y1, TextAnchor a, int min = 10)
        { return MatchResultDialog.Fit(MatchResultDialog.Label(p, f, s, size, c, x0, y0, x1, y1, a), min); }

        // 팀 카드: 유니폼, 이름, 부·시즌, 전술, 전력, 이번 시즌 성적
        public static void Header(Transform p, Font f, ClubModeView v)
        {
            var b = Box(p, Tile, 150);
            TeamKits.PreviewImage(b, v.kit, .02f, .06f, .20f, .94f);
            L(b, f, v.name, 34, PixelTheme.Accent, .23f, .62f, .97f, .96f, TextAnchor.MiddleLeft, 18);
            L(b, f, v.division + " · 시즌 " + v.season, 20, PixelTheme.Text, .23f, .38f, .97f, .62f, TextAnchor.MiddleLeft, 12);
            L(b, f, v.tactic + " · 전력 " + v.strength.ToString("0") + " · 내가 키운 선수 " + v.legends + "명", 16, PixelTheme.TextDim, .23f, .06f, .97f, .36f, TextAnchor.MiddleLeft, 10);
            var row = MatchResultDialog.Block(p, 64);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            foreach (var (label, value) in new[] { ("승 · 무 · 패", v.w + " · " + v.d + " · " + v.l), ("득점 · 실점", v.gf + " · " + v.ga), ("진행", v.round + " / " + v.rounds) })
            {
                var t = MatchResultDialog.NewRect("Tile", row);
                t.gameObject.AddComponent<Image>().color = Tile;
                L(t, f, value, 24, PixelTheme.Text, .04f, .38f, .96f, 1f, TextAnchor.MiddleCenter, 12);
                L(t, f, label, 14, PixelTheme.TextDim, .04f, 0f, .96f, .40f, TextAnchor.MiddleCenter, 10);
            }
        }

        // 다음 경기 카드. 상대가 있으면 카드를 누를 수 있음 (onOpponent)
        public static void Next(Transform p, Font f, ClubModeView v, System.Action onOpponent = null)
        {
            var b = Box(p, Tile, 62);
            if (onOpponent != null && !v.complete)
            {
                var img = b.GetComponent<Image>(); img.raycastTarget = true;
                var button = b.gameObject.AddComponent<Button>(); button.targetGraphic = img;
                var c = button.colors; c.pressedColor = new Color(.65f, .65f, .65f, 1f); c.fadeDuration = .06f; button.colors = c;
                button.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); onOpponent(); });
                TeamKits.PreviewImage(b, TeamKits.Opponent(ClubSystem.ClubId, v.nextOpponentId), .02f, .06f, .12f, .94f);
                L(b, f, "누르면 상대 팀 선수단 ›", 14, PixelTheme.TextDim, .55f, .02f, .98f, .36f, TextAnchor.MiddleRight, 10);
            }
            L(b, f, v.complete ? "시즌 종료! 다음 시즌을 시작하세요." : v.nextText, 20, v.complete ? PixelTheme.Accent : PixelTheme.Text, .03f, 0f, .97f, 1f, TextAnchor.MiddleCenter, 12);
            if (v.recent.Count > 0)
            {
                var r = MatchResultDialog.Block(p, 28);
                L(r, f, "최근: " + string.Join("   ", v.recent), 15, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter, 10);
            }
        }

        // 트로피 룸: 종류별 개수(받은 것은 금색)와 최근 트로피 (시즌 · 리그 · 종류 · 내용)
        static readonly TrophyKind[] ClubTrophyKinds = { TrophyKind.LeagueTitle, TrophyKind.Promotion, TrophyKind.TopScorer, TrophyKind.TopAssists, TrophyKind.TopDefender, TrophyKind.BestEleven };
        static readonly Color Gold = new Color(.36f, .29f, .10f, 1f);

        public static void Trophies(Transform p, Font f, List<TrophyRecord> list)
        {
            list = list ?? new List<TrophyRecord>();
            for (int i = 0; i < ClubTrophyKinds.Length; i += 3)
            {
                var row = MatchResultDialog.Block(p, 70);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
                for (int k = i; k < i + 3 && k < ClubTrophyKinds.Length; k++)
                {
                    var kind = ClubTrophyKinds[k];
                    int n = list.FindAll(t => t.kind == kind).Count;
                    var cell = MatchResultDialog.NewRect("Trophy", row);
                    cell.gameObject.AddComponent<Image>().color = n > 0 ? Gold : Tile;
                    L(cell, f, n > 0 ? "★ " + n : "-", 24, n > 0 ? PixelTheme.Accent : PixelTheme.TextDim, .04f, .40f, .96f, .98f, TextAnchor.MiddleCenter);
                    L(cell, f, AwardSystem.KindName(kind), 14, n > 0 ? PixelTheme.Text : PixelTheme.TextDim, .04f, .02f, .96f, .42f, TextAnchor.MiddleCenter);
                }
            }
            if (list.Count == 0)
            {
                var none = MatchResultDialog.Block(p, 44);
                L(none, f, "아직 트로피가 없습니다. 우승·승격과 시즌 시상으로 채워 보세요.", 16, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
                return;
            }
            // 화면에는 가장 최근 시즌만 (시즌이 쌓여도 길어지지 않게). 지난 시즌은 '시즌별 트로피 보기' 창에서
            var seasons = TrophySeasons(list);
            var cap = MatchResultDialog.Block(p, 26);
            L(cap, f, "최근 시즌 트로피", 16, PixelTheme.TextDim, 0f, 0f, .6f, 1f, TextAnchor.MiddleLeft);
            L(cap, f, "총 " + list.Count + "개 · " + seasons.Count + "시즌", 16, PixelTheme.Accent, .5f, 0f, 1f, 1f, TextAnchor.MiddleRight);
            TrophySeason(p, f, list, seasons[0]);
        }

        // 트로피를 받은 시즌 번호 (최근 시즌부터)
        public static List<int> TrophySeasons(List<TrophyRecord> list)
        {
            var seasons = new List<int>();
            if (list != null) foreach (var t in list) if (!seasons.Contains(t.season)) seasons.Add(t.season);
            seasons.Sort((a, b) => b.CompareTo(a));
            return seasons;
        }

        // 한 시즌의 트로피: 시즌 · 리그 머리줄, 그 아래 모든 부문을 늘 같은 자리에 (받은 부문은 받은 사람, 못 받은 부문은 흐리게 비움).
        // 시즌을 넘겨도 칸 수와 높이가 같아 창 크기가 변하지 않음. 베스트 11은 이름이 많을 수 있어 두 줄 높이
        public static void TrophySeason(Transform p, Font f, List<TrophyRecord> list, int no)
        {
            var items = list.FindAll(t => t.season == no);
            var head = Box(p, Tile, 30);
            int div = items.Count > 0 ? items[0].division : 0;
            L(head, f, "시즌 " + no + (div > 0 ? "  ·  " + div + "부 리그" : ""), 17, PixelTheme.Accent, .02f, 0f, .98f, 1f, TextAnchor.MiddleLeft);
            for (int i = 0; i < ClubTrophyKinds.Length; i++)
            {
                var kind = ClubTrophyKinds[i];
                var got = items.FindAll(t => t.kind == kind);
                bool won = got.Count > 0;
                bool tall = kind == TrophyKind.BestEleven;   // 최대 11명 이름 → 두 줄
                var r = Box(p, won ? Gold : (i % 2 == 0 ? RowA : RowB), tall ? 68 : 34);
                L(r, f, "★ " + AwardSystem.KindName(kind), 17, won ? PixelTheme.Accent : new Color(.45f, .48f, .55f, 1f), .03f, 0f, .30f, 1f, TextAnchor.MiddleLeft);
                string detail = won ? string.Join(" / ", got.ConvertAll(t => t.detail)) : "·  ·  ·";   // 못 받은 부문은 점선처럼 비움
                var d = L(r, f, detail, 15, won ? PixelTheme.Text : new Color(.38f, .41f, .48f, 1f), .30f, tall ? .06f : 0f, .98f, tall ? .94f : 1f, TextAnchor.MiddleRight);   // 받은 사람·빈 표시 모두 오른쪽에 붙임
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        public static void Table(Transform p, Font f, ClubModeView v)
        {
            var head = MatchResultDialog.Block(p, 24);
            L(head, f, "순위", 14, PixelTheme.TextDim, .01f, 0f, .10f, 1f, TextAnchor.MiddleCenter);
            L(head, f, "팀", 14, PixelTheme.TextDim, .12f, 0f, .60f, 1f, TextAnchor.MiddleLeft);
            L(head, f, "승 · 무 · 패", 14, PixelTheme.TextDim, .60f, 0f, .80f, 1f, TextAnchor.MiddleCenter);
            L(head, f, "득실", 14, PixelTheme.TextDim, .80f, 0f, .89f, 1f, TextAnchor.MiddleCenter);
            L(head, f, "승점", 14, PixelTheme.TextDim, .89f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            for (int i = 0; i < v.table.Count; i++)
            {
                var t = v.table[i];
                var r = Box(p, t.me ? MeRow : i % 2 == 0 ? RowA : RowB, 32);
                if (t.zone != 0) MatchResultDialog.Img(r, t.zone > 0 ? UpZone : DownZone, 0f, 0f, .008f, 1f);
                L(r, f, t.pos.ToString(), 17, PixelTheme.Text, .01f, 0f, .10f, 1f, TextAnchor.MiddleCenter);
                L(r, f, t.name, 16, t.me ? PixelTheme.Accent : PixelTheme.Text, .12f, 0f, .60f, 1f, TextAnchor.MiddleLeft);
                L(r, f, t.w + " · " + t.d + " · " + t.l, 16, PixelTheme.Text, .60f, 0f, .80f, 1f, TextAnchor.MiddleCenter);
                L(r, f, (t.gd > 0 ? "+" : "") + t.gd, 16, PixelTheme.TextDim, .80f, 0f, .89f, 1f, TextAnchor.MiddleCenter);
                L(r, f, t.pts.ToString(), 17, PixelTheme.Accent, .89f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            }
        }

        // 무료 영입 후보 한 줄: 모습, 이름·포지션·평점, 영입 버튼 자리(오른쪽 28%는 비워 둠). 줄 자체를 돌려줍니다.
        // 전적 한 줄: 왼쪽 승·무·패 칸(색), 라운드·홈/원정·상대, 오른쪽 점수, 아래 우리 팀 득점자
        public static RectTransform ResultRow(Transform p, Font f, ClubResultLine r, int index)
        {
            var b = Box(p, index % 2 == 0 ? RowA : RowB, string.IsNullOrEmpty(r.goals) ? 54 : 74);
            L(b, f, "›", 26, PixelTheme.TextDim, .955f, 0f, 1f, 1f, TextAnchor.MiddleCenter, 12);   // 누를 수 있다는 표시
            bool win = r.gf > r.ga, draw = r.gf == r.ga;
            var badge = MatchResultDialog.Img(b, win ? new Color(.22f, .6f, .35f, 1f) : draw ? new Color(.4f, .42f, .48f, 1f) : new Color(.72f, .25f, .25f, 1f), .015f, .14f, .10f, .86f);
            L(badge.rectTransform, f, win ? "승" : draw ? "무" : "패", 22, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter, 12);
            float top = string.IsNullOrEmpty(r.goals) ? .0f : .42f;
            L(b, f, r.round + "R · " + (r.home ? "홈" : "원정") + " · " + r.opponent, 19, PixelTheme.Text, .13f, top, .76f, 1f, TextAnchor.MiddleLeft, 12);
            L(b, f, r.gf + " - " + r.ga, 26, win ? PixelTheme.Accent : PixelTheme.Text, .74f, top, .95f, 1f, TextAnchor.MiddleCenter, 14);
            if (!string.IsNullOrEmpty(r.goals)) L(b, f, "골  " + r.goals, 14, PixelTheme.TextDim, .13f, .04f, .95f, .44f, TextAnchor.MiddleLeft, 10);
            return b;
        }

        public static RectTransform FreeRow(Transform p, Font f, RetiredPlayer lg, int index)
        {
            var r = Box(p, index % 2 == 0 ? RowA : RowB, 76);
            var sprite = PopupCards.LookSprite(lg.hairColor, lg.skinTone, lg.kitColor, lg.bootColor, r.gameObject, lg.position == Position.Goalkeeper);
            if (sprite != null) { var img = MatchResultDialog.Img(r, Color.white, .01f, .04f, .12f, .96f); img.sprite = sprite; img.preserveAspect = true; }
            L(r, f, lg.name, 20, PixelTheme.Text, .14f, .50f, .70f, .96f, TextAnchor.MiddleLeft, 12);
            L(r, f, Ko.Pos(lg.position) + " · 평점 " + Mathf.RoundToInt(lg.rating) + " · " + ClubSystem.LegendLine(lg), 14, PixelTheme.TextDim, .14f, .06f, .70f, .50f, TextAnchor.MiddleLeft, 10);
            return r;
        }

        // 모드 카드: 왼쪽 그림(선수 모습 또는 팀 유니폼), 오른쪽 모드 이름·설명. 비활성이면 흐리게
        // shadow: 선수 그림을 검은 그림자로 (빈 자리)
        public static RectTransform ModeCard(Transform p, Font f, string mode, string title, string line, Sprite art, int kit, bool enabled, bool shadow = false)
        {
            var b = Box(p, enabled ? Tile : new Color(.09f, .11f, .16f, 1f), 200);
            Color dim = shadow ? new Color(0f, 0f, 0f, .55f) : enabled ? Color.white : new Color(1f, 1f, 1f, .35f);
            if (art != null) { var img = MatchResultDialog.Img(b, dim, .05f, .15f, .28f, .85f); img.sprite = art; img.preserveAspect = true; }   // 나만의 팀 카드의 선수 그림과 같은 크기
            else if (kit > 0) { var k = TeamKits.PreviewImage(b, kit, .05f, .15f, .28f, .85f); if (k != null) k.color = dim; }
            else L(b, f, "?", 64, PixelTheme.TextDim, .03f, .05f, .30f, .95f, TextAnchor.MiddleCenter, 30);
            L(b, f, mode, 18, enabled ? PixelTheme.TextDim : new Color(.5f, .5f, .55f, 1f), .34f, .74f, .97f, .94f, TextAnchor.MiddleLeft, 12);
            L(b, f, title, shadow ? 26 : 34, shadow ? PixelTheme.TextDim : enabled ? PixelTheme.Accent : new Color(.45f, .45f, .5f, 1f), .34f, .40f, .97f, .74f, TextAnchor.MiddleLeft, 16);
            L(b, f, line, 17, enabled ? PixelTheme.Text : new Color(.45f, .45f, .5f, 1f), .34f, .08f, .97f, .40f, TextAnchor.MiddleLeft, 11);
            return b;
        }

        // 나만의 팀 시즌 결산
        public static void SeasonEnd(Transform p, Font f, string club, int position, int teams, string division, int move, int w, int d, int l, int gf, int ga)
        {
            var b = Box(p, Tile, 130);
            L(b, f, club + " · " + division, 18, PixelTheme.TextDim, .03f, .74f, .97f, .97f, TextAnchor.MiddleCenter, 12);
            L(b, f, position + "위", 56, position == 1 ? PixelTheme.Accent : PixelTheme.Text, .03f, .22f, .97f, .76f, TextAnchor.MiddleCenter, 24);
            L(b, f, teams + "팀 중", 16, PixelTheme.TextDim, .03f, .03f, .97f, .24f, TextAnchor.MiddleCenter, 10);
            if (move != 0)
            {
                var m = Box(p, move > 0 ? new Color(.16f, .40f, .24f, 1f) : new Color(.45f, .16f, .16f, 1f), 44);
                L(m, f, move > 0 ? "▲ 승격!" : "▼ 강등", 22, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            }
            var r = Box(p, RowA, 40);
            L(r, f, w + "승 " + d + "무 " + l + "패 · 득점 " + gf + " 실점 " + ga, 18, PixelTheme.Text, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        public static void Signed(Transform p, Font f, RetiredPlayer lg, string club, float before, float after)
        {
            var b = Box(p, Tile, 170);
            var sprite = PopupCards.LookSprite(lg.hairColor, lg.skinTone, lg.kitColor, lg.bootColor, b.gameObject, lg.position == Position.Goalkeeper);
            if (sprite != null) { var img = MatchResultDialog.Img(b, Color.white, .02f, .03f, .32f, .97f); img.sprite = sprite; img.preserveAspect = true; }
            L(b, f, club + " 무료 영입", 16, PixelTheme.TextDim, .35f, .72f, .97f, .94f, TextAnchor.MiddleLeft, 11);
            L(b, f, lg.name, 36, PixelTheme.Accent, .35f, .38f, .97f, .72f, TextAnchor.MiddleLeft, 18);
            L(b, f, Ko.Pos(lg.position) + " · 평점 " + Mathf.RoundToInt(lg.rating), 18, PixelTheme.Text, .35f, .10f, .97f, .38f, TextAnchor.MiddleLeft, 12);
            var r = Box(p, RowA, 40);
            L(r, f, "팀 전력 " + before.ToString("0") + " → " + after.ToString("0"), 20, after > before ? new Color(.55f, .95f, .65f, 1f) : PixelTheme.Text, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        // ---------- 온라인 친구 대전 ----------
        // 내 친구 코드 (크게)
        public static void FriendCode(Transform p, Font f, string code)
        {
            var b = Box(p, Tile, 110);
            L(b, f, "내 친구 코드", 16, PixelTheme.TextDim, .03f, .70f, .97f, .96f, TextAnchor.MiddleCenter, 11);
            L(b, f, code, 46, PixelTheme.Accent, .03f, .06f, .97f, .72f, TextAnchor.MiddleCenter, 20);
        }

        // 친구 한 줄: 유니폼, 팀 이름, 전적 (오른쪽 버튼은 화면 쪽에서 붙임)
        public static RectTransform FriendRow(Transform p, Font f, FriendRowView v, int index)
        {
            var r = Box(p, index % 2 == 0 ? RowA : RowB, 96);
            if (v.kitIndex > 0) TeamKits.PreviewImage(r, v.kitIndex, .01f, .08f, .12f, .92f);
            L(r, f, v.teamName, 21, PixelTheme.Text, .14f, .52f, .56f, .96f, TextAnchor.MiddleLeft, 12);
            L(r, f, v.record, 15, PixelTheme.TextDim, .14f, .28f, .56f, .54f, TextAnchor.MiddleLeft, 10);
            L(r, f, v.recent, 14, PixelTheme.TextDim, .14f, .04f, .56f, .30f, TextAnchor.MiddleLeft, 10);
            return r;
        }

        // 친구 팀 카드 (찾았을 때): 유니폼, 이름, 전술, 주전 11명
        public static void FriendTeam(Transform p, Font f, PublicTeam t, int kitIndex)
        {
            var b = Box(p, Tile, 130);
            if (kitIndex > 0) TeamKits.PreviewImage(b, kitIndex, .03f, .08f, .24f, .92f);
            L(b, f, t.name, 30, PixelTheme.Accent, .28f, .52f, .97f, .94f, TextAnchor.MiddleLeft, 14);
            L(b, f, TacticSystem.FormationName((Formation)t.formation) + " · " + TacticSystem.StyleName((TacticStyle)t.style), 17, PixelTheme.Text, .28f, .28f, .97f, .52f, TextAnchor.MiddleLeft, 11);
            L(b, f, "주전 평균 " + Mathf.RoundToInt(t.level) + (string.IsNullOrEmpty(t.division) ? "" : " · " + t.division), 16, PixelTheme.TextDim, .28f, .05f, .97f, .28f, TextAnchor.MiddleLeft, 10);
            for (int i = 0; i < t.xi.Count; i++)
            {
                var pl = t.xi[i];
                var r = Box(p, i % 2 == 0 ? RowA : RowB, 34);
                float ovr = 0f; foreach (float x in pl.a) ovr += x; ovr /= Mathf.Max(1, pl.a.Length);
                L(r, f, "<color=#" + Ko.RoleHex((SquadRole)pl.role) + ">" + (SquadRole)pl.role + "</color>  " + pl.number + "  " + pl.name, 16, PixelTheme.Text, .03f, 0f, .75f, 1f, TextAnchor.MiddleLeft, 10);
                L(r, f, "능력 평균 " + Mathf.RoundToInt(ovr), 14, PixelTheme.TextDim, .70f, 0f, .97f, 1f, TextAnchor.MiddleRight, 10);
            }
        }
    }

    // 친구 목록 한 줄 (화면용)
    public class FriendRowView { public string playerId, teamName, record, recent; public int kitIndex; }

    // 온라인 탭 (화면용)
    public class OnlineView
    {
        public bool available;      // 이 기기에서 온라인을 쓸 수 있는지
        public bool signedIn;
        public bool busy;           // 서버와 주고받는 중
        public string code = "", message = "";
        public List<FriendRowView> friends = new List<FriendRowView>();
    }
}
