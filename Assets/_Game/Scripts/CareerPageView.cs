using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
namespace MyFootballCareer
{

    // 지금 뛰는 팀 정보 (이적 제안 카드와 같은 숫자로 비교)
    [Serializable] public class TeamInfoView
    {
        public string teamId, name;
        public int division, wage, myRating, required;
        public int seasonDivision, position, teams;   // 이번 시즌 뛰는(뛴) 부와 순위, 그 부의 팀 수 (division은 승강 뒤 다음 시즌의 부)
        public float strength, startChance;
        public AttributeKind focus;
    }

    // 커리어 탭에 보여 줄 데이터 (규칙 쪽에서 만들어 넘김)
    [Serializable] public class CareerPageData
    {
        public string name, position, trait, team, division;
        public int season, career;
        public int seasonApps, seasonGoals, seasonAssists;   // 이번 시즌 출전 · 골 · 도움 (홈 선수 카드)
        public int seasonDefense; public float seasonRating;   // 이번 시즌 수비 횟수, 평균 평점 (커리어 성적 칸)
        public bool keeper; public int seasonCleanSheets, seasonSaves, seasonConceded;   // 골키퍼면 카드에 클린시트 · 선방률
        public long money; public int pay, agentPercent, wage;
        public int[] trophyCounts = new int[0]; public int trophyTotal;
        public List<TrophyRecord> recent = new List<TrophyRecord>();        // 최근 트로피부터
        public List<SeasonSummary> history = new List<SeasonSummary>();     // 최근 시즌부터
        public bool hasLastCareer; public CareerSummary lastCareer;
        // 은퇴 · 내가 키운 선수 · 나만의 팀
        public bool canRetire;
        public List<RetiredPlayer> legends = new List<RetiredPlayer>();   // 평점 높은 순
        public int legendNeed;
        public bool hasClub, clubActive;
        public string clubName, clubTactic, clubDivision;
        public int clubKit; public float clubStrength;
    }

    // 커리어 탭의 카드들: 선수 프로필, 트로피 룸, 시즌 기록 표, 은퇴, 내가 키운 선수.
    // CareerPrototypeUI가 칸(Section) 안에 자리를 만들고, 데이터가 바뀔 때만 다시 그립니다.
    public class CareerPageView
    {
        static readonly Color Tile = PixelTheme.Tile;
        static readonly Color RowA = PixelTheme.RowA;
        static readonly Color RowB = PixelTheme.RowB;
        static readonly Color GoldFill = PixelTheme.MeRow;
        static readonly Color GoodText = PixelTheme.Up;
        static readonly Color BarBack = PixelTheme.BarBack;

        readonly Font font;
        RectTransform profileRoot, statsRoot, trophyRoot, historyRoot, retireRoot, legendRoot;
        string lastKey;

        public Action<int> OnLegend;   // 내가 키운 선수 줄을 누르면 (커리어 번호)

        public CareerPageView(Font font) { this.font = font; }

        public void BuildProfile(Transform parent) { profileRoot = Stack(parent, "Profile", 8); }
        public void BuildStats(Transform parent) { statsRoot = Stack(parent, "Stats", 6); }
        public void BuildTrophies(Transform parent) { trophyRoot = Stack(parent, "Trophies", 6); }
        public void BuildHistory(Transform parent) { historyRoot = Stack(parent, "History", 2); }
        public void BuildRetire(Transform parent) { retireRoot = Stack(parent, "Retire", 6); }
        public void BuildLegends(Transform parent) { legendRoot = Stack(parent, "Legends", 4); }

        // 0.2초마다 불려도 값이 바뀌었을 때만 다시 만듭니다.
        public void Set(CareerPageData d)
        {
            if (d == null) return;
            string key = JsonUtility.ToJson(d);
            if (key == lastKey) return;
            lastKey = key; last = d;
            SetProfile(d); SetStats(d); SetTrophies(d); SetHistory(d); SetRetire(d); SetLegends(d);
        }

        CareerPageData last;   // 은퇴한 선수 창을 열 때 씀

        // ---------- 프로필 ----------
        void SetProfile(CareerPageData d)
        {
            if (profileRoot == null) return;
            Clear(profileRoot);
            // 내 선수 카드 (홈의 선수 카드와 같은 금색 카드)
            var frame = Box(profileRoot, PixelTheme.CardDark, 100);
            var gold = Img(frame, PixelTheme.CardGold, 0f, 0f, 1f, 1f); gold.rectTransform.offsetMin = new Vector2(3, 3); gold.rectTransform.offsetMax = new Vector2(-3, -3);
            var head = Img(gold.rectTransform, PixelTheme.CardLight, 0f, 0f, 1f, 1f).rectTransform; head.offsetMin = new Vector2(4, 4); head.offsetMax = new Vector2(-4, -4);
            Fit(Label(head, d.name, 30, PixelTheme.CardDark, .04f, .48f, .56f, .94f, TextAnchor.MiddleLeft), 16);
            Fit(Label(head, d.position + " · " + d.trait, 18, PixelTheme.CardSub, .04f, .08f, .56f, .46f, TextAnchor.MiddleLeft), 12);
            Fit(Label(head, d.team, 22, PixelTheme.CardDark, .52f, .48f, .96f, .94f, TextAnchor.MiddleRight), 12);
            Fit(Label(head, "시즌 " + d.season + (string.IsNullOrEmpty(d.division) ? "" : " · " + d.division), 17, PixelTheme.CardSub, .52f, .08f, .96f, .46f, TextAnchor.MiddleRight), 11);
            Tiles(profileRoot, new[] {
                ("보유 돈", SeasonSystem.Money(d.money), 1),
                ("경기당 수입" + (d.agentPercent > 0 ? " (+" + d.agentPercent + "%)" : ""), SeasonSystem.Money(d.pay), 0),
                ("커리어", d.career + "번째", 0) });
        }

        // ---------- 커리어 성적 (이번 시즌) ----------
        // 필드 선수: 출전 경기 · 골 · 도움 · 수비 · 평점 / 골키퍼: 출전 경기 · 선방 · 선방률 · 평점
        void SetStats(CareerPageData d)
        {
            if (statsRoot == null) return;
            Clear(statsRoot);
            string rating = d.seasonApps > 0 ? d.seasonRating.ToString("0.0") : "-";   // 강조 없이 같은 색으로
            if (d.keeper)
            {
                int shots = d.seasonSaves + d.seasonConceded;
                Tiles(statsRoot, new[] {
                    ("출전 경기", d.seasonApps.ToString(), 0), ("선방", d.seasonSaves.ToString(), 0),
                    ("선방률", shots > 0 ? Mathf.RoundToInt(100f * d.seasonSaves / shots) + "%" : "-", 0), ("평점", rating, 0) });
            }
            else
                Tiles(statsRoot, new[] {
                    ("출전 경기", d.seasonApps.ToString(), 0), ("골", d.seasonGoals.ToString(), 0),
                    ("도움", d.seasonAssists.ToString(), 0), ("수비", d.seasonDefense.ToString(), 0), ("평점", rating, 0) });
        }

        // ---------- 트로피 룸 ----------
        void SetTrophies(CareerPageData d)
        {
            if (trophyRoot == null) return;
            Clear(trophyRoot);
            int kinds = d.trophyCounts.Length;
            const int PerRow = 4;
            for (int i = 0; i < kinds; i += PerRow)
            {
                var row = Row(trophyRoot, 74);
                for (int k = 0; k < PerRow; k++)
                {
                    var cell = NewRect("Trophy", row);
                    if (i + k >= kinds) continue;   // 빈 칸으로 폭을 맞춤
                    int n = d.trophyCounts[i + k];
                    cell.gameObject.AddComponent<Image>().color = n > 0 ? PixelTheme.CardMid : Tile;   // 받은 트로피: 금빛 테두리만 (바탕은 다른 칸과 같은 어두운 색)
                    if (n > 0) { var inside = NewRect("Inside", cell); PixelUI.Stretch(inside); inside.offsetMin = new Vector2(3, 3); inside.offsetMax = new Vector2(-3, -3); inside.gameObject.AddComponent<Image>().color = Tile; }
                    Label(cell, n > 0 ? "★ " + n : "-", 24, n > 0 ? PixelTheme.Accent : PixelTheme.TextDim, .04f, .40f, .96f, .98f, TextAnchor.MiddleCenter);
                    Fit(Label(cell, AwardSystem.KindName((TrophyKind)(i + k)), 14, n > 0 ? PixelTheme.Text : PixelTheme.TextDim, .04f, .02f, .96f, .42f, TextAnchor.MiddleCenter), 10);
                }
            }
            if (d.trophyTotal == 0)
            {
                Note(trophyRoot, "아직 트로피가 없습니다. 우승과 시즌 시상으로 채워 보세요.", PixelTheme.TextDim);
                return;
            }
            var cap = Block(trophyRoot, 26);
            Label(cap, "최근 트로피", 16, PixelTheme.TextDim, 0f, 0f, .6f, 1f, TextAnchor.MiddleLeft);
            Label(cap, "총 " + d.trophyTotal + "개", 16, PixelTheme.Accent, .6f, 0f, 1f, 1f, TextAnchor.MiddleRight);
            for (int i = 0; i < d.recent.Count; i++)
            {
                var t = d.recent[i];
                var r = Box(trophyRoot, i % 2 == 0 ? RowA : RowB, 32);
                Fit(Label(r, "커리어" + t.career + " · 시즌" + t.season + (t.division > 0 ? " · " + t.division + "부" : ""), 15, PixelTheme.TextDim, .02f, 0f, .40f, 1f, TextAnchor.MiddleLeft), 10);
                Fit(Label(r, "★ " + AwardSystem.KindName(t.kind), 17, PixelTheme.Accent, .40f, 0f, .70f, 1f, TextAnchor.MiddleLeft), 11);
                Fit(Label(r, t.detail, 15, PixelTheme.Text, .70f, 0f, .98f, 1f, TextAnchor.MiddleRight), 10);
            }
        }

        // ---------- 시즌 기록 ----------
        void SetHistory(CareerPageData d)
        {
            if (historyRoot == null) return;
            Clear(historyRoot);
            if (d.history.Count == 0) { Note(historyRoot, "아직 끝낸 시즌이 없습니다.", PixelTheme.TextDim); return; }
            var head = Block(historyRoot, 26);
            Label(head, "시즌", 14, PixelTheme.TextDim, .01f, 0f, .11f, 1f, TextAnchor.MiddleCenter);
            Label(head, "순위", 14, PixelTheme.TextDim, .11f, 0f, .27f, 1f, TextAnchor.MiddleCenter);
            Label(head, "팀", 14, PixelTheme.TextDim, .28f, 0f, .52f, 1f, TextAnchor.MiddleLeft);
            Label(head, "승 · 무 · 패", 14, PixelTheme.TextDim, .52f, 0f, .73f, 1f, TextAnchor.MiddleCenter);
            bool keeper = d.history.Count > 0 && d.history[0].keeper;
            Label(head, keeper ? "선방률·CS" : "골 · 도움", 14, PixelTheme.TextDim, .73f, 0f, .88f, 1f, TextAnchor.MiddleCenter);
            Label(head, "평점", 14, PixelTheme.TextDim, .88f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            for (int i = 0; i < d.history.Count; i++)
            {
                var h = d.history[i];
                bool champ = h.finalPosition == 1;
                var r = Box(historyRoot, champ ? GoldFill : i % 2 == 0 ? RowA : RowB, 36);
                Label(r, h.seasonNumber.ToString(), 18, PixelTheme.Text, .01f, 0f, .11f, 1f, TextAnchor.MiddleCenter);
                string pos = (h.division > 0 ? h.division + "부 " : "") + (h.finalPosition > 0 ? h.finalPosition + "위" : "-");
                Fit(Label(r, pos, 17, champ ? PixelTheme.Accent : PixelTheme.Text, .11f, 0f, .27f, 1f, TextAnchor.MiddleCenter), 11);
                Fit(Label(r, h.teamName, 16, PixelTheme.TextDim, .28f, 0f, .52f, 1f, TextAnchor.MiddleLeft), 10);
                Fit(Label(r, h.wins + " · " + h.draws + " · " + h.losses, 17, PixelTheme.Text, .52f, 0f, .73f, 1f, TextAnchor.MiddleCenter), 11);
                Label(r, h.keeper ? PopupCards.KeeperLine(h) : h.playerGoals + " · " + h.playerAssists, 17, (h.keeper ? h.cleanSheets : h.playerGoals + h.playerAssists) > 0 ? PixelTheme.Accent : PixelTheme.Text, .73f, 0f, .88f, 1f, TextAnchor.MiddleCenter);
                Label(r, h.appearances > 0 ? h.averageRating.ToString("0.0") : "-", 17, h.averageRating >= 7f ? GoodText : PixelTheme.Text, .88f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            }
        }

        void SetRetire(CareerPageData d)
        {
            if (retireRoot == null) return;
            Clear(retireRoot);
            Note(retireRoot, d.canRetire ? "시즌이 끝났습니다. 원하면 지금 은퇴할 수 있습니다." : "시즌이 끝나면 은퇴할 수 있습니다.",
                 d.canRetire ? PixelTheme.Accent : PixelTheme.TextDim);
            Note(retireRoot, "은퇴하면 새 선수로 다시 시작하고, 은퇴한 선수는 감독 커리어에서 함께할 수 있습니다.", PixelTheme.TextDim, 15);
        }

        // ---------- 내가 키운 선수 · 나만의 팀 ----------
        // 커리어 탭: 은퇴한 선수 수 한 줄만 (목록과 내 팀 창단 안내는 '은퇴한 선수 보기' 창에서)
        void SetLegends(CareerPageData d)
        {
            if (legendRoot == null) return;
            Clear(legendRoot);
            int n = d.legends.Count;
            Note(legendRoot, n == 0 ? "아직 은퇴한 선수가 없습니다." : "은퇴한 선수 " + n + "명", n == 0 ? PixelTheme.TextDim : PixelTheme.Text);
        }

        // 은퇴한 선수 창의 내용: 창단 전이면 창단 진행도, 선수 목록 (누르면 커리어 기록)
        public void FillLegends(Transform root)
        {
            var d = last;
            if (d == null) return;
            var legendRoot = Stack(root, "Legends", 4);
            if (!d.hasClub)   // 감독 커리어(내 팀) 정보는 여기 안 보여 줌. 창단 전이면 창단 진행도만
            {
                int n = d.legends.Count;
                var cap = Block(legendRoot, 30);
                Label(cap, "내 팀 창단", 16, PixelTheme.TextDim, 0f, 0f, .5f, 1f, TextAnchor.MiddleLeft);
                Label(cap, Mathf.Min(n, d.legendNeed) + " / " + d.legendNeed, 16, n >= d.legendNeed ? GoodText : PixelTheme.Accent, .5f, 0f, 1f, 1f, TextAnchor.MiddleRight);
                var bar = Box(legendRoot, BarBack, 12);
                Img(bar, n >= d.legendNeed ? PixelTheme.Bar : PixelTheme.Accent, 0f, 0f, Mathf.Clamp01(d.legendNeed > 0 ? (float)n / d.legendNeed : 1f), 1f);
                Note(legendRoot, n >= d.legendNeed ? "창단할 수 있습니다! 맨 처음 화면에서 내 팀을 만드세요."
                                                    : "은퇴 선수 " + d.legendNeed + "명을 모으면 맨 처음 화면에서 내 팀을 만들 수 있습니다.",
                     n >= d.legendNeed ? PixelTheme.Accent : PixelTheme.TextDim, 15);
            }
            if (d.legends.Count == 0) { Note(legendRoot, "아직 은퇴한 선수가 없습니다.", PixelTheme.TextDim); return; }
            Note(legendRoot, "선수를 누르면 커리어 기록을 볼 수 있습니다.", PixelTheme.TextDim, 14);
            for (int i = 0; i < d.legends.Count; i++)
            {
                var lg = d.legends[i];
                var r = Box(legendRoot, i % 2 == 0 ? RowA : RowB, 56);
                var img = r.GetComponent<Image>(); img.raycastTarget = true;
                var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = img;
                int careerNo = lg.careerNumber;
                button.onClick.AddListener(() => { if (OnLegend != null) OnLegend(careerNo); });
                Label(r, Mathf.RoundToInt(lg.rating).ToString(), 24, PixelTheme.Accent, .01f, 0f, .12f, 1f, TextAnchor.MiddleCenter);
                Fit(Label(r, lg.name, 19, PixelTheme.Text, .13f, .48f, .58f, 1f, TextAnchor.MiddleLeft), 11);
                Fit(Label(r, Ko.Pos(lg.position) + " · " + Ko.TraitName(lg.trait) + " · 커리어" + lg.careerNumber, 14, PixelTheme.TextDim, .13f, 0f, .58f, .50f, TextAnchor.MiddleLeft), 10);
                Fit(Label(r, ClubSystem.LegendLine(lg), 15, PixelTheme.Text, .58f, .48f, .99f, 1f, TextAnchor.MiddleRight), 10);
                Fit(Label(r, (lg.trophies > 0 ? "★ " + lg.trophies + " · " : "") + lg.lastTeam + "  ›", 14, lg.trophies > 0 ? PixelTheme.Accent : PixelTheme.TextDim, .58f, 0f, .99f, .50f, TextAnchor.MiddleRight), 10);
            }
        }

        // ---------- 부품 ----------
        // 숫자 타일 한 줄. tone 1이면 금색 강조
        void Tiles(Transform p, (string label, string value, int tone)[] items)
        {
            var row = Row(p, 70);
            foreach (var it in items)
            {
                var tile = NewRect("Tile", row);
                tile.gameObject.AddComponent<Image>().color = it.tone == 1 ? GoldFill : Tile;
                Fit(Label(tile, it.value, 26, it.tone == 1 ? PixelTheme.Accent : PixelTheme.Text, .04f, .36f, .96f, 1f, TextAnchor.MiddleCenter), 14);
                Fit(Label(tile, it.label, 15, PixelTheme.TextDim, .04f, 0f, .96f, .38f, TextAnchor.MiddleCenter), 10);
            }
        }

        // 같은 폭으로 나눠 담는 가로 줄
        static RectTransform Row(Transform p, float height)
        {
            var row = Block(p, height);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            return row;
        }

        void Note(Transform p, string text, Color color, int size = 16)
        {
            var b = Block(p, 30);
            Fit(Label(b, text, size, color, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter), 10);
        }

        static RectTransform Stack(Transform parent, string name, float spacing)
        {
            var r = PixelUI.NewRect(name, parent);
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return r;
        }

        static void Clear(RectTransform r)
        {
            foreach (Transform child in r) { child.gameObject.SetActive(false); Object.Destroy(child.gameObject); }
        }

        static RectTransform Box(Transform p, Color c, float height)
        {
            var b = Block(p, height);
            var img = b.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            return b;
        }

        static RectTransform NewRect(string name, Transform p) { return PixelUI.NewRect(name, p); }
        static RectTransform Block(Transform p, float h) { return PixelUI.Block(p, h); }
        static Image Img(Transform p, Color c, float x0, float y0, float x1, float y1) { return PixelUI.Img(p, c, x0, y0, x1, y1); }
        static Text Fit(Text t, int min) { return PixelUI.Fit(t, min); }
        Text Label(Transform p, string value, int size, Color color, float x0, float y0, float x1, float y1, TextAnchor align)
        { return PixelUI.Label(p, font, value, size, color, x0, y0, x1, y1, align); }
    }
}
