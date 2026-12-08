using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // ---------- 경기 탭에 보여 줄 데이터 (규칙 쪽에서 만들어 넘김) ----------
    public class NextMatchView
    {
        public bool done;                 // 시즌이 끝났으면 true (doneTitle/doneBody를 보여 줌)
        public string header;             // 예: "시즌 2 · 3부 리그 · 5 / 18 라운드"
        public string own, opp;
        public string ownId, oppId;       // 유니폼 그림과 상대 선수단 보기에 씀
        public bool home;
        public string note;               // 예: "내 평점 52 / 권장 39"
        public string ownTactic, oppTactic; // 예: "4-3-3 · 역습"
        public string ownRank, oppRank;     // 예: "4위 · 승점 18" (팀 이름 아래)
        public string doneTitle, doneBody;
    }

    // 경기 탭의 '최근 결과': 최근 경기부터 최대 세 경기
    public class ResultView
    {
        public bool any;                  // 치른 경기가 있는지
        public List<RecentMatchRow> recent = new List<RecentMatchRow>();
    }

    public class RecentMatchRow
    {
        public int index, round, gf, ga;   // index: 시즌 경기 번호 (누르면 그 경기 결과 창)
        public string opp, outcome;       // outcome: 승리 / 패배 / 무승부
        public bool home, bench;          // bench: 벤치에서 지켜봄 (평점 없음)
        public bool noRating;             // 나만의 팀: 개인 평점 칸 없음
        public string label;              // 있으면 라운드·홈/원정 대신 (친구 전적: "온라인 · 12/07 21:30")
        public float rating;
    }

    // 리그 팀 목록 창 (순위표의 '팀 선수단 보기')
    public class LeagueTeamsView
    {
        public string title;
        public int division, divisionCount, myDivision, played;
        public List<TableRowView> rows = new List<TableRowView>();
    }

    public class TableRowView
    {
        public string id;
        public int pos, w, d, l, gd, pts, zone;   // zone: 1 승격권, -1 강등권, 0 그 외
        public string name;
        public bool me;
    }

    public class LeaderRowView
    {
        public int rank, value;           // rank 0: 순위 밖(출전 부족)
        public string name, team;
        public SquadRole role;            // 선수 포지션 (이름 옆에 포지션 색 글자)
        public string valueText, sub;     // 보여 줄 값(평점·선방률 등 소수·퍼센트), 아래 작은 글(출전 수·경기당)
        public bool me, gap;              // gap: 이 줄 앞에 "…" 표시 (내 순위가 3위 밖)
    }

    // 시즌이 끝난 뒤 개인 순위 아래 '베스트 11 스쿼드': 공격수 3 · 미드필더 3 · 수비수 4 · 골키퍼 1 (평균 평점 순)
    public class BestElevenSquadView
    {
        public string title;              // 예: "5부 리그 · 시즌 2"
        public List<BestElevenPick> picks = new List<BestElevenPick>();
    }

    public class BestElevenPick
    {
        public SquadRole role;
        public string name, team, teamId;
        public float avg;
        public int apps;
        public bool mine;                 // 내 선수(선수 키우기) 또는 우리 팀 선수(나만의 팀)
    }

    public class LeaderBlockView
    {
        public string title;
        public List<LeaderRowView> rows = new List<LeaderRowView>();
    }

    // 경기 탭의 카드와 표. 글 대신 큰 점수, 팀 대 팀 카드, 줄 맞춘 순위표로 보여 줍니다.
    // CareerPrototypeUI가 칸(Section) 안에 만들고, 데이터가 바뀔 때 Set으로 다시 그립니다.
    public class MatchPageView
    {
        static readonly Color CardFill = PixelTheme.RowB;
        static readonly Color RowA = PixelTheme.RowA;
        static readonly Color RowB = PixelTheme.RowB;
        static readonly Color MeRow = PixelTheme.MeRow;
        static readonly Color PromoColor = PixelTheme.Up;
        static readonly Color RelegColor = PixelTheme.Down;
        static readonly Color WinColor = PixelTheme.Win;
        static readonly Color LossColor = PixelTheme.Loss;
        static readonly Color DrawColor = PixelTheme.Draw;

        readonly Font font;
        RectTransform nextRoot, resultRoot, tableRoot, leadersRoot;

        public MatchPageView(Font font) { this.font = font; }

        public void BuildResult(Transform parent) { resultRoot = Box(parent, "LastResult"); }
        public System.Action<int> OnRecent;   // 최근 결과 줄을 누름 (시즌 경기 번호)
        public void BuildTable(Transform parent) { tableRoot = Stack(parent, "Table", 2); }
        public void BuildLeaders(Transform parent) { leadersRoot = Stack(parent, "Leaders", 4); }

        // ---------- 다음 경기 ----------
        // 선수 키우기와 나만의 팀이 같은 카드를 씀: 위 줄(라운드·홈/원정) → 점수판(팀 색 띠 · 팀 이름과 순위 · 흰 VS 판) → 전술 줄 → 버튼 줄.
        // 버튼 줄(Actions)은 부르는 쪽이 채움 (경기 시작 ▶ · 상대 선수단). 상대 선수단 버튼은 OpponentButton에 넣으면 누를 수 있을 때만 보임
        public RectTransform Actions { get; private set; }
        public GameObject OpponentButton;
        System.Action opponentAct;
        public void OpenOpponent() { if (opponentAct != null) opponentAct(); }

        public void BuildNext(Transform parent)
        {
            var card = NewRect("NextCard", parent);
            card.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(2, 2, 2, 2); v.spacing = 0;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            nextRoot = NewRect("NextMatch", card);
            nextRoot.gameObject.AddComponent<Image>().color = CardFill;
            Height(nextRoot, 100);
            Actions = NewRect("Actions", card);
            Actions.gameObject.AddComponent<Image>().color = CardFill;
            var line = Image(Actions, PixelTheme.PanelEdge, 0f, 1f, 1f, 1f); line.rectTransform.offsetMin = new Vector2(0, -2);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var h = Actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(12, 12, 14, 14); h.spacing = 12;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        }

        public void SetNext(NextMatchView v, System.Action onOpponent = null)
        {
            if (nextRoot == null || v == null) return;
            Clear(nextRoot);
            bool tap = onOpponent != null && !v.done;
            opponentAct = tap ? onOpponent : null;
            if (OpponentButton != null && OpponentButton.activeSelf != tap) OpponentButton.SetActive(tap);
            if (v.done)
            {
                Height(nextRoot, 144);
                Text(nextRoot, v.header, 16, PixelTheme.TextDim, 0f, .78f, 1f, .97f, TextAnchor.MiddleCenter);
                Text(nextRoot, v.doneTitle, 28, PixelTheme.Accent, 0f, .5f, 1f, .78f, TextAnchor.MiddleCenter);
                Fit(Text(nextRoot, v.doneBody, 17, PixelTheme.Text, .03f, .04f, .97f, .5f, TextAnchor.MiddleCenter), 11);
                return;
            }
            bool tactics = !string.IsNullOrEmpty(v.ownTactic) || !string.IsNullOrEmpty(v.oppTactic);
            float T = tactics ? 38f : 0f, B = 108f, H = T + B + 44f;   // 아래에서부터 전술 줄 · 점수판 · 위 줄
            Height(nextRoot, H);
            float F(float px) => Mathf.Clamp01(px / H);
            // 위 줄: 라운드 (왼쪽), 홈/원정 (오른쪽), 아래에 가는 선
            var top = Image(nextRoot, PixelTheme.PanelEdge, 0f, F(T + B), 1f, F(T + B)); top.rectTransform.offsetMax = new Vector2(0, 2);
            var head = Fit(Text(nextRoot, v.header, 17, PixelTheme.TextDim, 0f, F(T + B + 2f), .78f, 1f, TextAnchor.MiddleLeft), 12);
            head.rectTransform.offsetMin = new Vector2(18, 0);
            var ha = Text(nextRoot, v.home ? "홈" : "원정", 18, v.home ? PixelTheme.Accent : PixelTheme.Text, .78f, F(T + B + 2f), 1f, 1f, TextAnchor.MiddleRight);
            ha.rectTransform.offsetMax = new Vector2(-18, 0);
            // 점수판: 양끝 팀 색 띠, 팀 이름과 순위, 가운데 흰 VS 판
            var ourBar = Image(nextRoot, PixelTheme.Our, 0f, F(T), 0f, F(T + B)); ourBar.rectTransform.offsetMax = new Vector2(14, 0);
            var theirBar = Image(nextRoot, PixelTheme.Their, 1f, F(T), 1f, F(T + B)); theirBar.rectTransform.offsetMin = new Vector2(-14, 0);
            const float VsHalf = 46f;   // 가운데 VS 판의 반 폭 (팀 이름은 이 판과 겹치지 않음)
            bool ranks = !string.IsNullOrEmpty(v.ownRank) || !string.IsNullOrEmpty(v.oppRank);
            float nameY0 = ranks ? T + 50f : T, nameY1 = ranks ? T + B - 8f : T + B;
            var own = Fit(Text(nextRoot, v.own, 30, PixelTheme.Text, 0f, F(nameY0), .5f, F(nameY1), TextAnchor.MiddleLeft), 16);
            own.rectTransform.offsetMin = new Vector2(30, 0); own.rectTransform.offsetMax = new Vector2(-(VsHalf + 14), 0);   // VS 판 바로 앞까지 (길면 글자가 작아짐)
            var opp = Fit(Text(nextRoot, v.opp, 30, PixelTheme.Text, .5f, F(nameY0), 1f, F(nameY1), TextAnchor.MiddleRight), 16);
            opp.rectTransform.offsetMin = new Vector2(VsHalf + 14, 0); opp.rectTransform.offsetMax = new Vector2(-30, 0);
            if (ranks)
            {
                var or = Fit(Text(nextRoot, v.ownRank, 19, PixelTheme.TextDim, 0f, F(T + 12f), .5f, F(T + 50f), TextAnchor.MiddleLeft), 12);
                or.rectTransform.offsetMin = new Vector2(30, 0); or.rectTransform.offsetMax = new Vector2(-(VsHalf + 14), 0);
                var pr = Fit(Text(nextRoot, v.oppRank, 19, PixelTheme.TextDim, .5f, F(T + 12f), 1f, F(T + 50f), TextAnchor.MiddleRight), 12);
                pr.rectTransform.offsetMin = new Vector2(VsHalf + 14, 0); pr.rectTransform.offsetMax = new Vector2(-30, 0);
            }
            var plate = PixelUI.Slant(nextRoot, PixelTheme.Text, .5f, F(T), .5f, F(T + B)); plate.Parallelogram(14f);   // 비스듬한 흰 VS 판
            plate.rectTransform.offsetMin = new Vector2(-VsHalf, 0); plate.rectTransform.offsetMax = new Vector2(VsHalf, 0);
            Text(plate.rectTransform, "VS", 28, PixelTheme.TextDark, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            // 전술 줄: 우리 (파랑 글씨, 왼쪽) · 상대 (빨강 글씨, 오른쪽)
            if (tactics)
            {
                var tl = Image(nextRoot, PixelTheme.PanelEdge, 0f, F(T), 1f, F(T)); tl.rectTransform.offsetMin = new Vector2(0, -2);
                var ot = Fit(Text(nextRoot, v.ownTactic, 17, PixelTheme.OurText, 0f, 0f, .5f, F(T), TextAnchor.MiddleLeft), 12);
                ot.rectTransform.offsetMin = new Vector2(18, 0);
                var pt = Fit(Text(nextRoot, v.oppTactic, 17, PixelTheme.TheirText, .5f, 0f, 1f, F(T), TextAnchor.MiddleRight), 12);
                pt.rectTransform.offsetMax = new Vector2(-18, 0);
            }
        }

        // ---------- 최근 결과 ----------
        // 최근 경기부터 한 줄씩: 결과 칸(승/무/패) · 라운드 · 홈/원정 · 상대 · 점수 · 내 평점 (7.5 이상은 노랑)
        public void SetResult(ResultView v)
        {
            if (resultRoot == null || v == null) return;
            Clear(resultRoot);
            if (!v.any || v.recent.Count == 0)
            {
                Height(resultRoot, 70);
                Text(resultRoot, "아직 치른 경기가 없습니다.", 20, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
                return;
            }
            const float RowH = 52f;
            float H = RowH * v.recent.Count;
            Height(resultRoot, H);
            for (int i = 0; i < v.recent.Count; i++)
            {
                var m = v.recent[i];
                var row = Image(resultRoot, i % 2 == 0 ? RowA : RowB, 0f, 1f - (i + 1) * RowH / H, 1f, 1f - i * RowH / H);
                var r = row.rectTransform;
                if (i > 0) { var sep = Image(r, PixelTheme.PanelEdge, 0f, 1f, 1f, 1f); sep.rectTransform.offsetMin = new Vector2(0, -1); }
                FillResultRow(r, font, m);   // 한 줄 내용 (이번 시즌 전적 창과 같은 함수)
                int index = m.index;
                row.raycastTarget = true;
                var b = row.gameObject.AddComponent<Button>(); b.targetGraphic = row;
                var bc = b.colors; bc.pressedColor = new Color(.7f, .7f, .7f, 1f); bc.fadeDuration = .05f; b.colors = bc;
                b.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); if (OnRecent != null) OnRecent(index); });
            }
        }

        // 경기 결과 한 줄 (최근 결과 · 이번 시즌 전적 창 공통): 결과 칸(승/무/패) · 라운드 · 홈/원정 · 상대 · 점수 · 내 평점 · ›
        // r: 한 줄 높이의 칸. label이 있으면 라운드·홈/원정 자리에 대신 씀 (친구 전적의 날짜 등)
        public static void FillResultRow(RectTransform r, Font font, RecentMatchRow m)
        {
            Color oc = m.outcome == "승리" ? PixelTheme.Win : m.outcome == "패배" ? PixelTheme.Loss : PixelTheme.Draw;
            var badge = PixelUI.Img(r, oc, 0f, .5f, 0f, .5f); badge.rectTransform.sizeDelta = new Vector2(36, 36); badge.rectTransform.anchoredPosition = new Vector2(34, 0);
            PixelUI.Label(badge.rectTransform, font, m.outcome.Substring(0, 1), 20, oc == PixelTheme.Win ? new Color(.04f, .14f, .08f, 1f) : oc == PixelTheme.Draw ? PixelTheme.TextDark : Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            float oppX = 180f;
            if (!string.IsNullOrEmpty(m.label))
            {
                var lb = PixelUI.Fit(PixelUI.Label(r, font, m.label, 17, PixelTheme.TextDim, 0f, 0f, 0f, 1f, TextAnchor.MiddleLeft), 11);
                lb.rectTransform.offsetMin = new Vector2(64, 0); lb.rectTransform.offsetMax = new Vector2(236, 0);
                oppX = 240f;
            }
            else
            {
                var rd = PixelUI.Label(r, font, m.round > 0 ? m.round + "R" : "", 19, PixelTheme.TextDim, 0f, 0f, 0f, 1f, TextAnchor.MiddleLeft);
                rd.rectTransform.offsetMin = new Vector2(64, 0); rd.rectTransform.offsetMax = new Vector2(124, 0);
                var ha = PixelUI.Label(r, font, m.home ? "홈" : "원정", 18, m.home ? PixelTheme.Accent : PixelTheme.TextDim, 0f, 0f, 0f, 1f, TextAnchor.MiddleLeft);   // 홈 / 원정 (다음 경기 카드와 같은 색)
                ha.rectTransform.offsetMin = new Vector2(120, 0); ha.rectTransform.offsetMax = new Vector2(176, 0);
            }
            var opp = PixelUI.Fit(PixelUI.Label(r, font, m.opp, 21, PixelTheme.Text, 0f, 0f, .62f, 1f, TextAnchor.MiddleLeft), 13);
            opp.rectTransform.offsetMin = new Vector2(oppX, 0);
            PixelUI.Label(r, font, m.gf + "-" + m.ga, 21, PixelTheme.Text, .62f, 0f, .78f, 1f, TextAnchor.MiddleCenter);
            var rt = PixelUI.Label(r, font, m.noRating ? "" : m.bench ? "벤치" : m.rating.ToString("0.0"), 21, m.bench ? PixelTheme.TextDim : m.rating >= 7.5f ? PixelTheme.Accent : PixelTheme.Text, .78f, 0f, 1f, 1f, TextAnchor.MiddleRight);
            rt.rectTransform.offsetMax = new Vector2(-40, 0);
            var arrow = PixelUI.Label(r, font, "›", 24, PixelTheme.TextDim, 1f, 0f, 1f, 1f, TextAnchor.MiddleCenter);   // 눌러서 상세 보기
            arrow.rectTransform.offsetMin = new Vector2(-34, 0); arrow.rectTransform.offsetMax = new Vector2(-8, 0);
        }

        // ---------- 순위표 ----------
        public void SetTable(List<TableRowView> rows)
        {
            if (tableRoot == null || rows == null) return;
            Clear(tableRoot);
            Row(tableRoot, null, RowB, true);
            for (int i = 0; i < rows.Count; i++) Row(tableRoot, rows[i], rows[i].me ? MeRow : (i % 2 == 0 ? RowA : RowB), false);
            var legend = Text(NewRect("Legend", tableRoot), "", 14, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
            Height(legend.rectTransform.parent as RectTransform, 24);
            legend.supportRichText = true;
            legend.text = "<color=#" + ColorUtility.ToHtmlStringRGB(PixelTheme.Up) + ">■</color> 승격권    <color=#" + ColorUtility.ToHtmlStringRGB(PixelTheme.Down) + ">■</color> 강등권    <color=#" + ColorUtility.ToHtmlStringRGB(PixelTheme.Accent) + ">■</color> 내 팀";
        }

        static readonly float[] Cols = { 44f, -1f, 104f, 50f, 54f };   // 순위, 팀(남은 폭), 승·무·패, 득실, 승점 (나만의 팀 순위표와 같은 칸)

        void Row(Transform parent, TableRowView r, Color fill, bool header)
        {
            var row = NewRect(header ? "Header" : "Row", parent);
            row.gameObject.AddComponent<Image>().color = fill;
            Height(row, header ? 24 : 32);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(10, 8, 0, 0); h.spacing = 2;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            if (!header && r.zone != 0)   // 왼쪽 색 띠
            {
                var stripe = NewRect("Zone", row);
                stripe.gameObject.AddComponent<Image>().color = r.zone > 0 ? PromoColor : RelegColor;
                var ie = stripe.gameObject.AddComponent<LayoutElement>(); ie.ignoreLayout = true;
                stripe.anchorMin = new Vector2(0, 0); stripe.anchorMax = new Vector2(0, 1); stripe.pivot = new Vector2(0, .5f);
                stripe.sizeDelta = new Vector2(6, 0); stripe.anchoredPosition = Vector2.zero;
            }
            string[] cells = header
                ? new[] { "순위", "팀", "승 · 무 · 패", "득실", "승점" }
                : new[] { r.pos.ToString(), r.name + (r.me ? "  ★" : ""), r.w + " · " + r.d + " · " + r.l, (r.gd > 0 ? "+" : "") + r.gd, r.pts.ToString() };
            for (int c = 0; c < cells.Length; c++)
            {
                var cell = NewRect("Cell", row);
                var le = cell.gameObject.AddComponent<LayoutElement>();
                if (Cols[c] < 0) le.flexibleWidth = 1; else { le.preferredWidth = Cols[c]; le.minWidth = Cols[c]; }
                var t = Text(cell, cells[c], header ? 14 : (c == 0 || c == 4 ? 17 : 16), header ? PixelTheme.TextDim : (r.me && c == 1 ? PixelTheme.Accent : PixelTheme.Text),
                    0f, 0f, 1f, 1f, c == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                if (!header && c == 3) t.color = PixelTheme.TextDim;   // 득실은 흐리게
                if (!header && c == 4) t.color = PixelTheme.Accent;    // 승점은 강조색
                if (c == 1) Fit(t, 11);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        // ---------- 개인 순위 ----------
        // 항목 버튼(득점·도움·공격포인트·평점·수비 / 골키퍼는 선방·클린시트·선방률·평점)으로 한 항목씩, 아래에 베스트 11 카드
        string lHeader; List<LeaderBlockView> lBlocks; BestElevenSquadView lBest;
        public System.Action<BestElevenSquadView> OnBestEleven;   // '베스트 11 스쿼드' 버튼
        static readonly Dictionary<string, int> leaderTabs = new Dictionary<string, int>();   // 고른 항목 (화면을 다시 그려도 유지, 모드마다 따로)
        public string LeaderKey = "career";
        int leaderTab { get { return leaderTabs.TryGetValue(LeaderKey, out var t) ? t : 0; } set { leaderTabs[LeaderKey] = value; } }
        static readonly Color TabOn = PixelTheme.TabActive, TabOff = PixelTheme.QuietFill;   // 항목 버튼: 고르면 파란 칸에 흰 글자 (다른 고르기 칸과 같은 모양)

        public void SetLeaders(string header, List<LeaderBlockView> blocks, BestElevenSquadView best)
        {
            lHeader = header; lBlocks = blocks; lBest = best;
            RenderLeaders();
        }

        void RenderLeaders()
        {
            if (leadersRoot == null) return;
            Clear(leadersRoot);
            var head = Text(NewRect("Head", leadersRoot), lHeader, 18, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
            Height(head.rectTransform.parent as RectTransform, 28);
            if (lBlocks == null || lBlocks.Count == 0) return;
            leaderTab = Mathf.Clamp(leaderTab, 0, lBlocks.Count - 1);

            // 항목 버튼
            var tabs = NewRect("Tabs", leadersRoot); Height(tabs, 44);
            var h = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 4; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            for (int i = 0; i < lBlocks.Count; i++)
            {
                int index = i; bool on = i == leaderTab;
                var tab = NewRect("Tab", tabs);
                var img = tab.gameObject.AddComponent<Image>(); img.color = on ? TabOn : TabOff;
                var button = tab.gameObject.AddComponent<Button>(); button.targetGraphic = img;
                button.onClick.AddListener(() => { if (leaderTab == index) return; SoundFx.Play(Sfx.Click); leaderTab = index; RenderLeaders(); });
                Fit(Text(tab, lBlocks[i].title, 17, on ? PixelTheme.Text : PixelTheme.TextDim, .02f, 0f, .98f, 1f, TextAnchor.MiddleCenter), 11);
            }

            // 고른 항목의 순위 (상위 5명 + 내 순위)
            var b = lBlocks[leaderTab];
            if (b.rows.Count == 0)
            {
                var none = Text(NewRect("None", leadersRoot), "아직 기록이 없습니다.", 17, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
                Height(none.rectTransform.parent as RectTransform, 40);
            }
            for (int i = 0; i < b.rows.Count; i++)
            {
                var r = b.rows[i];
                if (r.gap)
                {
                    var dots = Text(NewRect("Gap", leadersRoot), "...", 16, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
                    Height(dots.rectTransform.parent as RectTransform, 16);
                }
                var row = NewRect("Leader", leadersRoot);
                row.gameObject.AddComponent<Image>().color = r.me ? MeRow : (i % 2 == 0 ? RowA : RowB);
                Height(row, 50);
                Text(row, r.rank > 0 ? r.rank.ToString() : "-", 20, r.rank == 1 ? PixelTheme.Accent : PixelTheme.Text, .01f, 0f, .09f, 1f, TextAnchor.MiddleCenter);
                Fit(Text(row, "<color=#" + ColorUtility.ToHtmlStringRGB(SquadDialog.RoleColor(r.role)) + ">" + r.role + "</color>  " + r.name + (r.me ? "  ★" : ""), 19, r.me ? Color.white : PixelTheme.Text, .1f, .46f, .62f, 1f, TextAnchor.MiddleLeft), 12);   // 이름 앞 포지션 (포지션 색)
                Fit(Text(row, r.team, 14, PixelTheme.TextDim, .1f, 0f, .62f, .5f, TextAnchor.MiddleLeft), 10);
                Text(row, string.IsNullOrEmpty(r.valueText) ? r.value.ToString() : r.valueText, 22, r.me ? PixelTheme.Accent : PixelTheme.Text, .6f, .42f, .98f, 1f, TextAnchor.MiddleRight);
                Fit(Text(row, r.sub, 13, PixelTheme.TextDim, .5f, 0f, .98f, .46f, TextAnchor.MiddleRight), 10);
            }

            // 시즌이 끝나면: 베스트 11 스쿼드 버튼 (포메이션 그림 창)
            if (lBest == null) return;
            Height(NewRect("Space", leadersRoot), 8);
            var edge = NewRect("BestElevenButton", leadersRoot);
            edge.gameObject.AddComponent<Image>().color = PixelTheme.PurpleEdge;
            Height(edge, 64);
            var fill = NewRect("Fill", edge); fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = new Vector2(3, 3); fill.offsetMax = new Vector2(-3, -3);
            var fi = fill.gameObject.AddComponent<Image>(); fi.color = PixelTheme.PurpleFill;
            var bb = edge.gameObject.AddComponent<Button>(); bb.targetGraphic = fi;
            var best = lBest;
            bb.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); if (OnBestEleven != null) OnBestEleven(best); });
            Text(fill, "베스트 11 스쿼드", 24, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        // ---------- 공통 (PixelUI의 공용 도우미를 씀) ----------
        static Text Fit(Text t, int min) { return PixelUI.Fit(t, min); }

        // 카드: 검은 외곽선 + 안쪽 색 (안쪽을 돌려줌)
        RectTransform Box(Transform parent, string name)
        {
            var inner = PixelUI.Frame(parent, name, CardFill);
            Height(inner, 100);
            return inner;
        }

        static RectTransform Stack(Transform parent, string name, float spacing)
        {
            var r = NewRect(name, parent);
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return r;
        }

        // 카드(Box 안쪽)면 바깥 틀의 높이를, 아니면 자기 높이를 정합니다.
        static void Height(RectTransform r, float h)
        {
            if (r == null) return;
            var target = r.name == "Inner" && r.parent != null ? (RectTransform)r.parent : r;
            var le = target.GetComponent<LayoutElement>() ?? target.gameObject.AddComponent<LayoutElement>();
            le.minHeight = h; le.preferredHeight = h;
        }

        static void Clear(RectTransform r)
        {
            foreach (Transform child in r) { child.gameObject.SetActive(false); Object.Destroy(child.gameObject); }
        }

        static RectTransform NewRect(string name, Transform parent) { return PixelUI.NewRect(name, parent); }

        static Image Image(Transform parent, Color color, float x0, float y0, float x1, float y1) { return PixelUI.Img(parent, color, x0, y0, x1, y1); }

        Text Text(Transform parent, string value, int size, Color color, float x0, float y0, float x1, float y1, TextAnchor align)
        { return PixelUI.Label(parent, font, value, size, color, x0, y0, x1, y1, align); }

        void Pill(Transform parent, string label, Color fill, float x0, float y0, float x1, float y1)
        {
            var img = Image(parent, fill, x0, y0, x1, y1);
            Text(img.rectTransform, label, 17, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }
    }
}
