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
        public int kitDesign;               // 나만의 팀 유니폼 디자인 번호 (팀 탭 머리 배경의 색·무늬)
        public int squadCount;              // 선수단 인원 (최대 19)
        public float strength;
        public bool complete;               // 이번 시즌 경기를 모두 마침
        public NextMatchView next;          // 다음 경기 카드 (선수 키우기와 같은 카드)
        public int round, rounds;
        public int w, d, l, gf, ga;
        public List<TableRowView> table = new List<TableRowView>();
        public List<ClubResultLine> results = new List<ClubResultLine>();   // 이번 시즌 치른 경기 전부 (최근 경기부터)
        public List<RetiredPlayer> free = new List<RetiredPlayer>();   // 무료 영입 후보
        public List<SeasonSummary> history = new List<SeasonSummary>();
        public string leadersHeader;                                // 리그 선수 순위 (리그 전체, 우리 팀 선수는 금색)
        public string teamLeadersHeader;                            // 팀 개인 순위 (우리 팀 선수끼리)
        public List<LeaderBlockView> teamLeaders;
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
        public string label = "";             // 있으면 "NR · 홈" 대신 (친구 전적: "온라인 · 12/07 21:30")
        public float rating = -1f;            // 선수 키우기: 내 평점 (-1이면 평점 칸 없음: 나만의 팀 · 친구 전적)
        public bool bench;                    // 선수 키우기: 벤치에서 지켜본 경기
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
        public int clubKit, clubKitDesign, legends, legendNeed;   // clubKitDesign: 나만의 팀 유니폼 디자인 번호 (카드 배경 색·무늬)
        // 선수 카드 (홈 선수 카드와 같은 모양): 능력치, 포지션, 소속 줄, 이번 시즌 경기 · 골 · 도움 (골키퍼: 경기 · 클린시트 · 선방률)
        public int ovr; public Position position; public string cardLine = "";
        public bool keeper; public int apps, goals, assists, cleanSheets; public string saveRate = "-";
        // 나만의 팀 카드의 작은 기록 세 칸
        public string clubRank = "-"; public int clubStrength, clubTrophies;
    }

    // 나만의 팀 모드 화면의 카드들 (버튼은 CareerPrototypeUI가 붙임)
    public static class ClubModeScreen
    {
        static readonly Color Tile = PixelTheme.Tile;
        static readonly Color RowA = PixelTheme.RowA, RowB = PixelTheme.RowB;
        static readonly Color MeRow = PixelTheme.MeRow;
        static readonly Color UpZone = PixelTheme.Up, DownZone = PixelTheme.Down;

        static RectTransform Box(Transform p, Color c, float h)
        {
            var b = PixelUI.Block(p, h);
            var img = b.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            return b;
        }
        static Text L(Transform p, Font f, string s, int size, Color c, float x0, float y0, float x1, float y1, TextAnchor a, int min = 10)
        { return PixelUI.Fit(PixelUI.Label(p, f, s, size, c, x0, y0, x1, y1, a), min); }

        // 트로피 룸: 종류별 개수(받은 것은 금색)와 최근 트로피 (시즌 · 리그 · 종류 · 내용)
        static readonly TrophyKind[] ClubTrophyKinds = { TrophyKind.LeagueTitle, TrophyKind.Promotion, TrophyKind.TopScorer, TrophyKind.TopAssists, TrophyKind.TopDefender, TrophyKind.BestEleven };

        public static void Trophies(Transform p, Font f, List<TrophyRecord> list)
        {
            list = list ?? new List<TrophyRecord>();
            for (int i = 0; i < ClubTrophyKinds.Length; i += 3)
            {
                var row = PixelUI.Block(p, 70);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
                for (int k = i; k < i + 3 && k < ClubTrophyKinds.Length; k++)
                {
                    var kind = ClubTrophyKinds[k];
                    int n = list.FindAll(t => t.kind == kind).Count;
                    var cell = PixelUI.NewRect("Trophy", row);
                    cell.gameObject.AddComponent<Image>().color = n > 0 ? PixelTheme.CardMid : Tile;   // 받은 트로피: 금빛 테두리만 (바탕은 다른 칸과 같은 어두운 색)
                    if (n > 0) { var inside = PixelUI.NewRect("Inside", cell); PixelUI.Stretch(inside); inside.offsetMin = new Vector2(3, 3); inside.offsetMax = new Vector2(-3, -3); inside.gameObject.AddComponent<Image>().color = Tile; }
                    L(cell, f, n > 0 ? "★ " + n : "-", 24, n > 0 ? PixelTheme.Accent : PixelTheme.TextDim, .04f, .40f, .96f, .98f, TextAnchor.MiddleCenter);
                    L(cell, f, AwardSystem.KindName(kind), 14, n > 0 ? PixelTheme.Text : PixelTheme.TextDim, .04f, .02f, .96f, .42f, TextAnchor.MiddleCenter);
                }
            }
            if (list.Count == 0)
            {
                var none = PixelUI.Block(p, 44);
                L(none, f, "아직 트로피가 없습니다. 우승·승격과 시즌 시상으로 채워 보세요.", 16, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
                return;
            }
            // 화면에는 가장 최근 시즌만 (시즌이 쌓여도 길어지지 않게). 지난 시즌은 '시즌별 트로피 보기' 창에서
            var seasons = TrophySeasons(list);
            var cap = PixelUI.Block(p, 26);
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
                var r = Box(p, i % 2 == 0 ? RowA : RowB, tall ? 68 : 34);   // 받은 부문: 줄 바탕은 그대로, 왼쪽에 금빛 막대
                if (won) { var bar = PixelUI.NewRect("Won", r); bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(0f, 1f); bar.offsetMin = Vector2.zero; bar.offsetMax = new Vector2(5, 0); bar.gameObject.AddComponent<Image>().color = PixelTheme.Accent; }
                L(r, f, "★ " + AwardSystem.KindName(kind), 17, won ? PixelTheme.Accent : new Color(.45f, .48f, .55f, 1f), .03f, 0f, .30f, 1f, TextAnchor.MiddleLeft);
                string detail = won ? string.Join(" / ", got.ConvertAll(t => t.detail)) : "·  ·  ·";   // 못 받은 부문은 점선처럼 비움
                var d = L(r, f, detail, 15, won ? PixelTheme.Text : new Color(.38f, .41f, .48f, 1f), .30f, tall ? .06f : 0f, .98f, tall ? .94f : 1f, TextAnchor.MiddleRight);   // 받은 사람·빈 표시 모두 오른쪽에 붙임
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        public static void Table(Transform p, Font f, ClubModeView v)
        {
            var head = PixelUI.Block(p, 24);
            L(head, f, "순위", 14, PixelTheme.TextDim, .01f, 0f, .10f, 1f, TextAnchor.MiddleCenter);
            L(head, f, "팀", 14, PixelTheme.TextDim, .12f, 0f, .60f, 1f, TextAnchor.MiddleLeft);
            L(head, f, "승 · 무 · 패", 14, PixelTheme.TextDim, .60f, 0f, .80f, 1f, TextAnchor.MiddleCenter);
            L(head, f, "득실", 14, PixelTheme.TextDim, .80f, 0f, .89f, 1f, TextAnchor.MiddleCenter);
            L(head, f, "승점", 14, PixelTheme.TextDim, .89f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            for (int i = 0; i < v.table.Count; i++)
            {
                var t = v.table[i];
                var r = Box(p, t.me ? MeRow : i % 2 == 0 ? RowA : RowB, 32);
                if (t.zone != 0) PixelUI.Img(r, t.zone > 0 ? UpZone : DownZone, 0f, 0f, .008f, 1f);
                L(r, f, t.pos.ToString(), 17, PixelTheme.Text, .01f, 0f, .10f, 1f, TextAnchor.MiddleCenter);
                L(r, f, t.name, 16, t.me ? PixelTheme.Accent : PixelTheme.Text, .12f, 0f, .60f, 1f, TextAnchor.MiddleLeft);
                L(r, f, t.w + " · " + t.d + " · " + t.l, 16, PixelTheme.Text, .60f, 0f, .80f, 1f, TextAnchor.MiddleCenter);
                L(r, f, (t.gd > 0 ? "+" : "") + t.gd, 16, PixelTheme.TextDim, .80f, 0f, .89f, 1f, TextAnchor.MiddleCenter);
                L(r, f, t.pts.ToString(), 17, PixelTheme.Accent, .89f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            }
        }

        // 이번 시즌 전적 창의 한 줄: 경기 탭 '최근 결과'와 같은 줄 (MatchPageView.FillResultRow)
        public static RectTransform ResultRow(Transform p, Font f, ClubResultLine r, int index)
        {
            var b = Box(p, index % 2 == 0 ? RowA : RowB, 52);
            MatchPageView.FillResultRow(b, f, new RecentMatchRow
            {
                index = r.index, round = r.round, home = r.home, opp = r.opponent, gf = r.gf, ga = r.ga, label = r.label,
                outcome = r.gf > r.ga ? "승리" : r.gf < r.ga ? "패배" : "무승부",
                rating = r.rating, bench = r.bench, noRating = r.rating < 0f && !r.bench
            });
            return b;
        }

        // 무료 영입 후보 한 줄: 모습, 이름·포지션·평점, 영입 버튼 자리(오른쪽 28%는 비워 둠). 줄 자체를 돌려줍니다.
        public static RectTransform FreeRow(Transform p, Font f, RetiredPlayer lg, int index)
        {
            var r = Box(p, index % 2 == 0 ? RowA : RowB, 76);
            var sprite = PopupCards.LookSprite(lg.hairColor, lg.skinTone, lg.kitColor, lg.bootColor, r.gameObject, lg.position == Position.Goalkeeper);
            if (sprite != null) { var img = PixelUI.Img(r, Color.white, .01f, .04f, .12f, .96f); img.sprite = sprite; img.preserveAspect = true; }
            L(r, f, lg.name, 20, PixelTheme.Text, .14f, .50f, .70f, .96f, TextAnchor.MiddleLeft, 12);
            L(r, f, Ko.Pos(lg.position) + " · 평점 " + Mathf.RoundToInt(lg.rating) + " · " + ClubSystem.LegendLine(lg), 14, PixelTheme.TextDim, .14f, .06f, .70f, .50f, TextAnchor.MiddleLeft, 10);
            return r;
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
                var m = Box(p, move > 0 ? PixelTheme.UpFill : PixelTheme.DownFill, 44);
                L(m, f, move > 0 ? "▲ 승격!" : "▼ 강등", 22, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            }
            var r = Box(p, RowA, 40);
            L(r, f, w + "승 " + d + "무 " + l + "패 · 득점 " + gf + " 실점 " + ga, 18, PixelTheme.Text, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        public static void Signed(Transform p, Font f, RetiredPlayer lg, string club, float before, float after)
        {
            var b = Box(p, Tile, 170);
            var sprite = PopupCards.LookSprite(lg.hairColor, lg.skinTone, lg.kitColor, lg.bootColor, b.gameObject, lg.position == Position.Goalkeeper);
            if (sprite != null) { var img = PixelUI.Img(b, Color.white, .02f, .03f, .32f, .97f); img.sprite = sprite; img.preserveAspect = true; }
            L(b, f, club + " 무료 영입", 16, PixelTheme.TextDim, .35f, .72f, .97f, .94f, TextAnchor.MiddleLeft, 11);
            L(b, f, lg.name, 36, PixelTheme.Accent, .35f, .38f, .97f, .72f, TextAnchor.MiddleLeft, 18);
            L(b, f, Ko.Pos(lg.position) + " · 평점 " + Mathf.RoundToInt(lg.rating), 18, PixelTheme.Text, .35f, .10f, .97f, .38f, TextAnchor.MiddleLeft, 12);
            var r = Box(p, RowA, 40);
            L(r, f, "팀 전력 " + before.ToString("0") + " → " + after.ToString("0"), 20, after > before ? PixelTheme.Up : PixelTheme.Text, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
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
        //  onTap: 있으면 줄 전체를 누를 수 있고(친구 목록 → 메뉴), 오른쪽 버튼 자리 대신 글자를 넓게 쓰고 ›를 붙임
        public static RectTransform FriendRow(Transform p, Font f, FriendRowView v, int index, System.Action onTap = null)
        {
            var r = Box(p, index % 2 == 0 ? RowA : RowB, 96);
            float right = onTap != null ? .90f : .56f;
            if (onTap != null)
            {
                var img = r.GetComponent<Image>(); img.raycastTarget = true;
                var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = img;
                var c = button.colors; c.pressedColor = new Color(.65f, .65f, .65f, 1f); c.fadeDuration = .06f; button.colors = c;
                button.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); onTap(); });
                L(r, f, "›", 34, PixelTheme.TextDim, .90f, .05f, .98f, .95f, TextAnchor.MiddleCenter, 20);
            }
            if (v.kitIndex > 0) TeamKits.PreviewImage(r, v.kitIndex, .01f, .08f, .12f, .92f);
            L(r, f, v.teamName, 21, PixelTheme.Text, .14f, .52f, right, .96f, TextAnchor.MiddleLeft, 12);
            L(r, f, v.record, 15, PixelTheme.TextDim, .14f, .28f, right, .54f, TextAnchor.MiddleLeft, 10);
            if (!string.IsNullOrEmpty(v.status)) L(r, f, "● " + v.status, 15, v.statusColor, .14f, .04f, right, .30f, TextAnchor.MiddleLeft, 10);   // 접속 상태 (전적 대신)
            else L(r, f, v.recent, 14, PixelTheme.TextDim, .14f, .04f, right, .30f, TextAnchor.MiddleLeft, 10);
            return r;
        }
    }

    // 친구 목록 한 줄 (화면용)
    public class FriendRowView { public string playerId, teamName, record, recent; public int kitIndex; public string status = ""; public Color statusColor = Color.gray; }   // status: 접속 상태 ("온라인", "10분 전 접속")

    // 온라인 탭 (화면용)
    public class OnlineView
    {
        public bool available;      // 이 기기에서 온라인을 쓸 수 있는지
        public bool signedIn;
        public bool busy;           // 서버와 주고받는 중
        public string code = "", message = "";
        public string listsText = "";   // 친구 목록을 불러오는 중이거나 못 불러왔을 때 안내
        public List<FriendRowView> friends = new List<FriendRowView>(), incoming = new List<FriendRowView>(), outgoing = new List<FriendRowView>();
    }
}
