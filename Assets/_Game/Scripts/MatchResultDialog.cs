using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 경기 결과 창에 보여 줄 데이터
    public class MatchResultData
    {
        public string label;                 // 예: "4라운드 · 3부 리그", "친선 경기"
        public string own, opp, outcome;     // outcome: 승리 / 패배 / 무승부
        public int gf, ga;
        public List<GoalNote> goals = new List<GoalNote>();
        public bool bench;
        public float rating;
        public int myGoals, myAssists, shots, shotsOn, defense;   // shotsOn: 유효슈팅
        public bool keeper;                  // 골키퍼: 수비 칸은 선방 수
        public bool teamMode;                // 나만의 팀 모드: 개인 기록 없음
        public string passText;              // 예: "16/21"
        public List<string> extras = new List<string>();   // 예: "주급 +2,640", "친선 경기 보상: 노력 포인트 +816"
        public MatchBox box;                 // 경기 영상에서 센 우리 팀 기록과 MVP (영상을 못 보면 없음)
        public string myName;                // 내 선수 이름 (MVP가 나인지 보고 평점 카드에 이름을 씀)
    }

    // 경기 영상에서 센 기록: 우리 팀 기록과 경기 MVP
    [System.Serializable] public class MatchBox
    {
        public string[] statNames, statValues;
        public string mvpName, mvpTeam, mvpLine;
        public float mvpRating;
        public bool mvpOurs;
        public List<BoxPlayer> players = new List<BoxPlayer>();   // 두 팀 선수 평점 (경기 결과 창의 '선수 평점 보기'). 예전 기록에는 없음
    }

    // 경기에 뛴 선수 한 명의 평점
    [System.Serializable] public class BoxPlayer
    {
        public string name;
        public int team;        // 0 이 기록을 보는 팀(우리), 1 상대
        public int role;        // SquadRole
        public int goals, assists;
        public float rating;
        public bool me, mvp;
    }

    // 경기 결과 창의 내용: 결과 배지와 큰 점수, 골 타임라인(분 표시), 내 기록 타일, 보상 줄.
    public static class MatchResultDialog
    {
        static readonly Color WinColor = PixelTheme.Win;
        static readonly Color LossColor = PixelTheme.Loss;
        static readonly Color DrawColor = PixelTheme.Draw;
        static readonly Color OurColor = PixelTheme.Our;
        static readonly Color TheirColor = PixelTheme.Their;
        static readonly Color Tile = PixelTheme.Tile;
        static readonly Color RowA = PixelTheme.RowA;

        public static Color OutcomeColor(string outcome) { return outcome == "승리" ? WinColor : outcome == "패배" ? LossColor : DrawColor; }

        // parent(세로로 쌓는 칸) 안에 결과 내용을 만듭니다. me: 내 선수 그림 (없으면 그림 없이)
        public static void Build(Transform parent, Font font, MatchResultData v, Sprite me = null)
        {
            Color oc = OutcomeColor(v.outcome);
            // 1) 위 띠: 빨간 'FULL TIME' 칸과 경기 이름
            var band = Block(parent, 56);
            band.gameObject.AddComponent<Image>().color = RowA;
            var ft = Img(band, PixelTheme.Live, 0f, 0f, 0f, 1f); ft.rectTransform.offsetMax = new Vector2(190, 0);
            Label(ft.rectTransform, font, "FULL TIME", 24, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            var bandText = Fit(Label(band, font, v.label, 20, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft), 12);
            bandText.rectTransform.offsetMin = new Vector2(208, 0);
            Line(band, PixelTheme.Outline, 3);

            // 2) 점수판: 양끝 팀 색 띠, 팀 이름, 가운데 흰 점수판 (점수 + 결과 배지)
            var head = Block(parent, 140);
            head.gameObject.AddComponent<Image>().color = RowA;
            var ourBar = Img(head, OurColor, 0f, 0f, 0f, 1f); ourBar.rectTransform.offsetMax = new Vector2(14, 0);
            var theirBar = Img(head, TheirColor, 1f, 0f, 1f, 1f); theirBar.rectTransform.offsetMin = new Vector2(-14, 0);
            var own = Fit(Label(head, font, v.own, 28, PixelTheme.Text, 0f, 0f, .5f, 1f, TextAnchor.MiddleCenter), 14);
            own.rectTransform.offsetMin = new Vector2(16, 0); own.rectTransform.offsetMax = new Vector2(-134, 0);   // 점수판(반 폭 120)과 겹치지 않게
            var opp = Fit(Label(head, font, v.opp, 28, PixelTheme.Text, .5f, 0f, 1f, 1f, TextAnchor.MiddleCenter), 14);
            opp.rectTransform.offsetMin = new Vector2(134, 0); opp.rectTransform.offsetMax = new Vector2(-16, 0);
            var plate = PixelUI.Slant(head, PixelTheme.Text, .5f, 0f, .5f, 1f); plate.Parallelogram(22f);   // 비스듬한 흰 점수판
            plate.rectTransform.offsetMin = new Vector2(-120, 0); plate.rectTransform.offsetMax = new Vector2(120, 0);
            Label(plate.rectTransform, font, v.gf + " - " + v.ga, 54, PixelTheme.TextDark, 0f, .36f, 1f, 1f, TextAnchor.MiddleCenter).verticalOverflow = VerticalWrapMode.Overflow;
            var pill = Img(plate.rectTransform, oc, .5f, .1f, .5f, .36f);
            pill.rectTransform.offsetMin = new Vector2(-48, 0); pill.rectTransform.offsetMax = new Vector2(48, 0);
            Label(pill.rectTransform, font, v.outcome, 19, oc == DrawColor ? PixelTheme.TextDark : Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            Line(head, PixelTheme.Outline, 3);

            // 3) 골 타임라인: 우리 골은 왼쪽(노란 분 · 공 · 파란 이름 · 오른쪽 도움/방식), 상대 골은 오른쪽(빨간 이름 · 흐린 공)
            var list = Block(parent, 0);
            list.gameObject.AddComponent<Image>().color = RowA;
            var lv = list.gameObject.AddComponent<VerticalLayoutGroup>();
            lv.padding = new RectOffset(18, 18, 12, 14); lv.spacing = 4;
            lv.childControlWidth = true; lv.childControlHeight = true; lv.childForceExpandWidth = true; lv.childForceExpandHeight = false;
            var lle = list.GetComponent<LayoutElement>(); lle.minHeight = lle.preferredHeight = -1;   // 줄 수만큼 늘어남
            if (v.goals != null && v.goals.Count > 0)
            {
                var sorted = new List<GoalNote>(v.goals);
                sorted.Sort((a, b) => a.minute.CompareTo(b.minute));
                var ball = PixelUI.Icon("ball");
                foreach (var g in sorted)
                {
                    var row = Block(list, 38);
                    Label(row, font, g.minute + "'", 20, g.ours ? PixelTheme.Accent : PixelTheme.TextDim, 0f, 0f, .12f, 1f, TextAnchor.MiddleLeft);
                    string note = (string.IsNullOrEmpty(g.how) ? "" : g.how) + (string.IsNullOrEmpty(g.assist) ? "" : (string.IsNullOrEmpty(g.how) ? "" : " · ") + "도움 " + g.assist);
                    if (g.ours)
                    {
                        var bi = Img(row, PixelTheme.Text, .12f, .5f, .12f, .5f); bi.sprite = ball; bi.rectTransform.sizeDelta = new Vector2(24, 24); bi.rectTransform.anchoredPosition = new Vector2(12, 0);
                        var sc = Fit(Label(row, font, g.scorer, 21, PixelTheme.OurText, .12f, 0f, .6f, 1f, TextAnchor.MiddleLeft), 13); sc.rectTransform.offsetMin = new Vector2(34, 0);
                        Fit(Label(row, font, note, 18, PixelTheme.TextDim, .6f, 0f, 1f, 1f, TextAnchor.MiddleRight), 11);
                    }
                    else
                    {
                        Fit(Label(row, font, note, 18, PixelTheme.TextDim, .12f, 0f, .45f, 1f, TextAnchor.MiddleLeft), 11);
                        var sc = Fit(Label(row, font, g.scorer, 21, PixelTheme.TheirText, .45f, 0f, 1f, 1f, TextAnchor.MiddleRight), 13); sc.rectTransform.offsetMax = new Vector2(-34, 0);
                        var bi = Img(row, new Color(1f, 1f, 1f, .6f), 1f, .5f, 1f, .5f); bi.sprite = ball; bi.rectTransform.sizeDelta = new Vector2(24, 24); bi.rectTransform.anchoredPosition = new Vector2(-12, 0);
                    }
                }
            }
            else
            {
                var none = Block(list, 34);
                Label(none, font, "골 없음", 20, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            }
            Line(list, PixelTheme.PanelEdge, 2);

            // 3.5) 경기 MVP: 득점 기록 바로 아래 한 줄 (빨간 사선 MVP 표 · 이름 · 팀과 기록 · 평점)
            bool myMvp = v.box != null && v.box.mvpOurs && !string.IsNullOrEmpty(v.box.mvpName) && v.box.mvpName == v.myName;
            if (v.box != null && !string.IsNullOrEmpty(v.box.mvpName))
            {
                var mvp = Block(parent, 76);
                mvp.gameObject.AddComponent<Image>().color = PixelTheme.GoldRow;
                var tag = PixelUI.Slant(mvp, PixelTheme.Live, 0f, .5f, 0f, .5f); tag.RightCut(10f);
                tag.rectTransform.sizeDelta = new Vector2(92, 36); tag.rectTransform.anchoredPosition = new Vector2(64, 0);
                var tt = Label(tag.rectTransform, font, "MVP", 20, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter); tt.rectTransform.offsetMax = new Vector2(-8, 0);
                var mn = Fit(Label(mvp, font, v.box.mvpName, 22, v.box.mvpOurs ? PixelTheme.Accent : PixelTheme.TheirText, 0f, .45f, .8f, .98f, TextAnchor.MiddleLeft), 13);
                mn.rectTransform.offsetMin = new Vector2(126, 0);
                var ml = Fit(Label(mvp, font, v.box.mvpTeam + (string.IsNullOrEmpty(v.box.mvpLine) ? "" : " · " + v.box.mvpLine), 16, PixelTheme.TextDim, 0f, .04f, .8f, .48f, TextAnchor.MiddleLeft), 11);
                ml.rectTransform.offsetMin = new Vector2(126, 0);
                var mr = Label(mvp, font, v.box.mvpRating.ToString("0.0"), 32, PixelTheme.Accent, .8f, 0f, 1f, 1f, TextAnchor.MiddleRight);
                mr.rectTransform.offsetMax = new Vector2(-18, 0);
                Line(mvp, PixelTheme.PanelEdge, 2);
            }

            // 4) 내 기록: 왼쪽 금색 평점 카드 (내 선수 그림, MVP면 빨간 MVP 표), 오른쪽 기록 칸 (두 칸씩)
            if (!v.teamMode)
            {
                var mine = Block(parent, 0);
                var mle = mine.GetComponent<LayoutElement>(); mle.minHeight = mle.preferredHeight = -1;
                mine.gameObject.AddComponent<Image>().color = RowA;
                var mh = mine.gameObject.AddComponent<HorizontalLayoutGroup>();
                mh.padding = new RectOffset(18, 18, 18, 18); mh.spacing = 16;
                mh.childControlWidth = true; mh.childControlHeight = true; mh.childForceExpandWidth = false; mh.childForceExpandHeight = true;
                RatingCard(mine, font, v, me, myMvp);
                var grid = NewRect("MyStats", mine);
                grid.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                var gv = grid.gameObject.AddComponent<VerticalLayoutGroup>();
                gv.spacing = 10; gv.childControlWidth = true; gv.childControlHeight = true; gv.childForceExpandWidth = true; gv.childForceExpandHeight = true;
                if (v.bench)
                {
                    var b = Block(grid, 0);
                    b.gameObject.AddComponent<Image>().color = Tile;
                    Label(b, font, "벤치 대기\n(출전하지 못함)", 22, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
                }
                else if (v.keeper)   // 골키퍼: 골·도움 대신 선방·선방률·클린시트
                {
                    Pair(grid, font, ("선방", v.defense.ToString(), v.defense > 0), ("선방률", SeasonSystem.SaveRateText(v.defense, v.ga), false));
                    Pair(grid, font, ("클린시트", v.ga == 0 ? "O" : "-", v.ga == 0), ("실점", v.ga.ToString(), false));
                    Pair(grid, font, ("패스", v.passText, false), (null, null, false));
                }
                else
                {
                    Pair(grid, font, ("골", v.myGoals.ToString(), v.myGoals > 0), ("도움", v.myAssists.ToString(), v.myAssists > 0));
                    Pair(grid, font, ("유효/슈팅", v.shotsOn + "/" + v.shots, false), ("패스", v.passText, false));
                    Pair(grid, font, ("수비", v.defense.ToString(), false), (null, null, false));
                }
                Line(mine, PixelTheme.PanelEdge, 2);
            }

            RectTransform pad = null;   // 팀 기록 · 보상을 담는 여백 칸 (처음 쓸 때 만듦)
            // 5) 우리 팀 기록
            if (v.box != null)
            {
                if (v.box.statNames != null)
                {
                    var cap = Block(Pad(parent, ref pad), 34);
                    var ct = Label(cap, font, v.own + " 경기 기록", 18, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
                    ct.rectTransform.offsetMin = new Vector2(4, 0);
                    var items = new (string, string, bool)[v.box.statNames.Length];
                    for (int i = 0; i < items.Length; i++) items[i] = (v.box.statNames[i], v.box.statValues[i], false);
                    Tiles(pad, font, items);
                }
            }

            // 6) 보상 칩: 돈은 노란 네모, 노력 포인트는 초록 네모. 짧으면 한 줄에 나란히, 길면 한 줄에 하나씩
            if (v.extras != null && v.extras.Count > 0)
            {
                var rp = Pad(parent, ref pad);
                bool wide = v.extras.Count > 3;
                foreach (var e in v.extras) if (e.Length > 14) wide = true;
                Transform host = rp;
                if (!wide)
                {
                    var row = Block(rp, 52);
                    var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    h.spacing = 10; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
                    host = row;
                }
                foreach (var e in v.extras)
                {
                    var chip = PixelUI.Frame(wide ? Block(rp, 52) : NewRect("Reward", host), "Chip", Tile);
                    PixelUI.Stretch((RectTransform)chip.parent);
                    chip.parent.GetComponent<Image>().color = PixelTheme.PanelEdge;
                    chip.offsetMin = new Vector2(2, 2); chip.offsetMax = new Vector2(-2, -2);
                    bool money = e.Contains("주급") || e.Contains("돈") || e.Contains("상금");
                    bool effort = e.Contains("노력");
                    Color c = money ? PixelTheme.Accent : effort ? PixelTheme.Up : PixelTheme.Text;
                    var sq = Img(chip, c, 0f, .5f, 0f, .5f); sq.rectTransform.sizeDelta = new Vector2(16, 16); sq.rectTransform.anchoredPosition = new Vector2(20, 0);
                    sq.gameObject.AddComponent<Outline>().effectColor = PixelTheme.Outline;
                    var t = Fit(Label(chip, font, e, 20, c, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft), 12);
                    t.rectTransform.offsetMin = new Vector2(38, 0); t.rectTransform.offsetMax = new Vector2(-8, 0);
                }
            }
        }
        // 선수 평점 창의 내용: 왼쪽 우리 팀, 오른쪽 상대 팀. 팀마다 머리 칸(팀 색 띠 · 우리 팀/상대 팀 · 이름 · 평균) + 선수 줄, 평점 높은 순
        const float RatingRowH = 60f, RatingHeadH = 84f;
        public static void Ratings(Transform parent, Font font, MatchResultData v)
        {
            var ours = v.box.players.FindAll(p => p.team == 0);
            var theirs = v.box.players.FindAll(p => p.team == 1);
            int rows = Mathf.Max(ours.Count, theirs.Count);
            var area = Block(parent, RatingHeadH + 4f + rows * (RatingRowH + 3f));
            RatingColumn(area, font, ours, v.own, true, 0f, .495f);
            RatingColumn(area, font, theirs, v.opp, false, .505f, 1f);
        }

        static void RatingColumn(RectTransform area, Font font, List<BoxPlayer> list, string teamName, bool ours, float x0, float x1)
        {
            list.Sort((a, b) => b.rating.CompareTo(a.rating));
            var col = NewRect(ours ? "Ours" : "Theirs", area);
            col.anchorMin = new Vector2(x0, 0f); col.anchorMax = new Vector2(x1, 1f); col.offsetMin = col.offsetMax = Vector2.zero;
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 3; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            Color tc = ours ? OurColor : TheirColor;
            // 머리 칸: 위쪽 팀 색 띠, '우리 팀'/'상대 팀', 팀 이름, 평균 평점
            var head = Block(col, RatingHeadH);
            head.gameObject.AddComponent<Image>().color = RowA;
            Img(head, tc, 0f, 1f, 1f, 1f).rectTransform.offsetMin = new Vector2(0, -8);
            Label(head, font, ours ? "우리 팀" : "상대 팀", 16, tc, .05f, .56f, .95f, .88f, TextAnchor.MiddleLeft);
            Fit(Label(head, font, teamName, 21, PixelTheme.Text, .05f, .08f, .70f, .56f, TextAnchor.MiddleLeft), 12);
            float sum = 0f; foreach (var p in list) sum += p.rating;
            Label(head, font, list.Count > 0 ? "평균 " + (sum / list.Count).ToString("0.0") : "-", 16, PixelTheme.TextDim, .62f, .08f, .95f, .56f, TextAnchor.MiddleRight);
            // 선수 줄: 이름(위) · 포지션과 골/도움(아래) · 평점(오른쪽)
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                var row = Block(col, RatingRowH);
                row.gameObject.AddComponent<Image>().color = p.me ? PixelTheme.MeRow : i % 2 == 0 ? Tile : RowA;
                Img(row, tc, 0f, 0f, 0f, 1f).rectTransform.offsetMax = new Vector2(4, 0);   // 왼쪽 가는 팀 색 줄
                Fit(Label(row, font, p.name, 19, p.me ? PixelTheme.Accent : PixelTheme.Text, .06f, .48f, .74f, .98f, TextAnchor.MiddleLeft), 11);
                string ga = (p.goals > 0 ? " · " + p.goals + "골" : "") + (p.assists > 0 ? " · " + p.assists + "도움" : "") + (p.mvp ? " · MVP" : "");
                Fit(Label(row, font, Ko.RoleTag((SquadRole)p.role) + ga, 14, PixelTheme.TextDim, .06f, .04f, .76f, .48f, TextAnchor.MiddleLeft), 10);
                Label(row, font, p.rating.ToString("0.0"), 24, p.rating >= 7.5f ? PixelTheme.Up : p.rating < 6f ? PixelTheme.DangerEdge : PixelTheme.Text, .70f, 0f, .96f, 1f, TextAnchor.MiddleRight);
            }
        }

        // 평점 카드: 어두운 바탕에 금빛 테두리 (커리어 탭 선수 카드와 같은 톤) · (MVP면 빨간 표) · 내 선수 그림 · 큰 평점 · '평점'
        static void RatingCard(Transform parent, Font font, MatchResultData v, Sprite me, bool mvp)
        {
            var outer = NewRect("RatingCard", parent);
            var le = outer.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 200; le.minHeight = 264;
            outer.gameObject.AddComponent<Image>().color = PixelTheme.CardMid;
            var body = Img(outer, PixelTheme.RowB, 0f, 0f, 1f, 1f); body.rectTransform.offsetMin = new Vector2(2, 2); body.rectTransform.offsetMax = new Vector2(-2, -2);
            var r = body.rectTransform;
            if (mvp)
            {
                var tag = Img(r, PixelTheme.Live, .5f, 1f, .5f, 1f); tag.rectTransform.sizeDelta = new Vector2(84, 30); tag.rectTransform.anchoredPosition = new Vector2(0, -24);
                Label(tag.rectTransform, font, "MVP", 19, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            }
            if (me != null)
            {
                var pic = Img(r, Color.white, .5f, 1f, .5f, 1f); pic.sprite = me; pic.preserveAspect = true;
                pic.rectTransform.sizeDelta = new Vector2(112, 132); pic.rectTransform.anchoredPosition = new Vector2(0, mvp ? -108 : -84);
            }
            string rating = v.bench ? "-" : v.rating.ToString("0.0");
            Label(r, font, rating, 44, PixelTheme.Accent, 0f, .16f, 1f, .38f, TextAnchor.MiddleCenter).verticalOverflow = VerticalWrapMode.Overflow;
            Fit(Label(r, font, (string.IsNullOrEmpty(v.myName) ? "내" : v.myName) + " 평점", 18, PixelTheme.TextDim, .04f, .02f, .96f, .17f, TextAnchor.MiddleCenter), 11);
        }

        // 기록 칸 두 개 (오른쪽이 비면 빈 자리)
        static void Pair(Transform parent, Font font, (string label, string value, bool hot) a, (string label, string value, bool hot) b)
        {
            var row = NewRect("Pair", parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            StatTile(row, font, a); StatTile(row, font, b);
        }

        static void StatTile(Transform parent, Font font, (string label, string value, bool hot) it)
        {
            if (it.label == null) { NewRect("Empty", parent); return; }
            var tile = PixelUI.Frame(parent, "Tile", Tile);
            tile.parent.GetComponent<Image>().color = PixelTheme.PanelEdge;
            tile.offsetMin = new Vector2(2, 2); tile.offsetMax = new Vector2(-2, -2);
            var l = Label(tile, font, it.label, 17, PixelTheme.TextDim, 0f, .55f, 1f, 1f, TextAnchor.MiddleLeft); l.rectTransform.offsetMin = new Vector2(14, 0);
            var val = Fit(Label(tile, font, it.value, 30, it.hot ? PixelTheme.Accent : PixelTheme.Text, 0f, 0f, 1f, .6f, TextAnchor.MiddleLeft), 16); val.rectTransform.offsetMin = new Vector2(14, 0);
        }

        // 양옆 여백이 있는 세로 칸 (한 번 만들면 계속 그 칸을 씀)
        static RectTransform Pad(Transform parent, ref RectTransform pad)
        {
            if (pad != null) return pad;
            pad = NewRect("Pad", parent);
            var v = pad.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(18, 18, 12, 4); v.spacing = 8;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return pad;
        }

        // 칸 아래쪽에 가는 선 (레이아웃에 끼지 않음)
        static void Line(Transform parent, Color c, float thick)
        {
            var line = Img(parent, c, 0f, 0f, 1f, 0f); line.rectTransform.offsetMax = new Vector2(0, thick);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        static void Tiles(Transform parent, Font font, (string label, string value, bool hot)[] items)
        {
            var row = Block(parent, 66);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            foreach (var it in items)
            {
                var tile = NewRect("Tile", row);
                tile.gameObject.AddComponent<Image>().color = it.hot ? PixelTheme.MeRow : Tile;
                Fit(Label(tile, font, it.value, 26, it.hot ? PixelTheme.Accent : PixelTheme.Text, .03f, .36f, .97f, 1f, TextAnchor.MiddleCenter), 16);   // 칸이 여섯 개여도 넘치지 않게
                Label(tile, font, it.label, 15, PixelTheme.TextDim, 0f, 0f, 1f, .38f, TextAnchor.MiddleCenter);
            }
        }

        // ---------- 공통 (PixelUI의 공용 도우미를 씀) ----------
        internal static RectTransform NewRect(string name, Transform parent) { return PixelUI.NewRect(name, parent); }
        internal static RectTransform Block(Transform parent, float height) { return PixelUI.Block(parent, height); }
        internal static Image Img(Transform parent, Color c, float x0, float y0, float x1, float y1) { return PixelUI.Img(parent, c, x0, y0, x1, y1); }
        internal static Text Label(Transform parent, Font font, string value, int size, Color color, float x0, float y0, float x1, float y1, TextAnchor align)
        { return PixelUI.Label(parent, font, value, size, color, x0, y0, x1, y1, align); }
        internal static Text Fit(Text t, int min) { return PixelUI.Fit(t, min); }
    }
}
