using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 시상 한 줄 (level 0 미수상, 1 수상, 2 올해의 축구선수 수상)
    public class AwardRow { public int level; public string label, text; }

    // 시즌 종료 팝업에 보여 줄 데이터
    public class SeasonEndData
    {
        public int season; public string division = "";
        public int position, teams, points; public string champion = "";
        public int move = 9;            // 1 승격, -1 강등, 0 잔류, 9 해당 없음
        public string moveText = "";
        public int wins, draws, losses, goalsFor, goalsAgainst;
        public int goals, assists, apps, played; public float rating;
        public bool keeper; public int saves, cleanSheets; public float saveRate;   // 골키퍼 기록
        public List<AwardRow> awards = new List<AwardRow>();
        public bool noTrophy;
        public bool offersReady; public int score = -1; public string grade = ""; public int offers;
        public bool wageTalk;             // 감독 룸 연봉협상을 기다림
    }

    // 새 시즌 팝업에 보여 줄 데이터
    public class NewSeasonData
    {
        public int season; public string division = "";
        public string fromTeam, toTeam;   // 이적했으면 채워짐
        public int oldWage, newWage;      // 주급이 바뀌었으면 newWage > 0
        public int move;                  // 1 승격, -1 강등, 0 그대로
        public string note;               // 부가 처음 생길 때의 안내
    }

    // 글자만 늘어놓던 팝업을 카드 모양으로 보여 줍니다: 큰 숫자 머리, 배지, 숫자 타일, 줄 목록.
    public static class PopupCards
    {
        static readonly Color Tile = PixelTheme.Tile;
        static readonly Color RowColor = PixelTheme.RowA;
        static readonly Color GoldFill = PixelTheme.MeRow;
        static readonly Color GoldRow = PixelTheme.GoldRow;
        static readonly Color UpFill = PixelTheme.UpFill;
        static readonly Color UpText = PixelTheme.Up;
        static readonly Color DownFill = PixelTheme.DownFill;
        static readonly Color DownText = PixelTheme.Down;
        static readonly Color Dark = PixelTheme.CardDark;

        // ---------- 화면별 내용 ----------
        public static void SeasonEnd(Transform p, Font f, SeasonEndData d)
        {
            bool champ = d.position == 1;
            Hero(p, f, "시즌 " + d.season + (d.division != "" ? " · " + d.division : "") + " 최종 순위",
                 d.position > 0 ? d.position + "위" : "-", champ ? PixelTheme.Accent : PixelTheme.Text,
                 "/ " + d.teams + "팀   ·   승점 " + d.points + (champ || string.IsNullOrEmpty(d.champion) ? "" : "   ·   우승 " + d.champion));
            var pills = new List<(string, Color, Color)>();
            if (champ) pills.Add(("★ 리그 우승", GoldFill, PixelTheme.Accent));
            if (d.move == 1) pills.Add(("▲ " + d.moveText, UpFill, UpText));
            else if (d.move == -1) pills.Add(("▼ " + d.moveText, DownFill, DownText));
            else if (d.move == 0) pills.Add((d.moveText, Tile, PixelTheme.TextDim));
            if (pills.Count > 0) Pills(p, f, pills);

            Caption(p, f, "팀 성적");
            Tiles(p, f, new[] { ("승", d.wins.ToString(), 0), ("무", d.draws.ToString(), 0), ("패", d.losses.ToString(), 0),
                                ("득점 - 실점", d.goalsFor + " - " + d.goalsAgainst, d.goalsFor > d.goalsAgainst ? 2 : d.goalsFor < d.goalsAgainst ? 3 : 0) });
            Caption(p, f, "내 기록");
            if (d.keeper)   // 골키퍼: 골·도움 대신 선방률·클린시트
                Tiles(p, f, new[] { ("선방률", d.saves > 0 ? Mathf.RoundToInt(d.saveRate * 100f) + "%" : "-", d.saveRate >= 0.75f ? 1 : 0), ("클린시트", d.cleanSheets.ToString(), d.cleanSheets > 0 ? 1 : 0),
                                    ("평균 평점", d.apps > 0 ? d.rating.ToString("0.0") : "-", d.rating >= 7f ? 1 : 0), ("출전", d.apps + "/" + d.played, 0) });
            else
                Tiles(p, f, new[] { ("골", d.goals.ToString(), d.goals > 0 ? 1 : 0), ("도움", d.assists.ToString(), d.assists > 0 ? 1 : 0),
                                    ("평균 평점", d.apps > 0 ? d.rating.ToString("0.0") : "-", d.rating >= 7f ? 1 : 0), ("출전", d.apps + "/" + d.played, 0) });

            if (d.awards.Count > 0 || d.noTrophy)
            {
                Caption(p, f, "시상");
                if (d.noTrophy) Note(p, f, "이번 시즌 트로피 없음", PixelTheme.TextDim);
                foreach (var a in d.awards) Award(p, f, a);
            }

            if (d.offersReady)
            {
                Gap(p, 4);
                var box = Box(p, Tile, 76);
                if (d.score >= 0)
                {
                    PixelUI.Label(box, f, "시즌 등급", 15, PixelTheme.TextDim, .02f, .66f, .28f, .96f, TextAnchor.MiddleCenter);
                    PixelUI.Label(box, f, d.grade, 40, PixelTheme.Accent, .02f, .02f, .28f, .70f, TextAnchor.MiddleCenter);
                    PixelUI.Label(box, f, "시즌 점수 " + d.score + " / 100", 17, PixelTheme.TextDim, .31f, .52f, .98f, .94f, TextAnchor.MiddleLeft);
                }
                bool any = d.offers > 0;
                PixelUI.Fit(PixelUI.Label(box, f, any ? "이적 제안 " + d.offers + "건 · 커리어 탭에서 확인" : "이적 제안 없음 · 다음 시즌에 더 활약해 보세요",
                    18, any ? PixelTheme.Accent : PixelTheme.TextDim, d.score >= 0 ? .31f : .03f, .06f, .98f, d.score >= 0 ? .52f : .94f,
                    d.score >= 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter), 12);
                if (d.wageTalk) Note(p, f, "커리어 탭 감독 룸에서 연봉협상을 먼저 하세요", PixelTheme.Accent, 16);
            }
        }

        public static void NewSeason(Transform p, Font f, NewSeasonData d)
        {
            Hero(p, f, "새 시즌 시작", "시즌 " + d.season, PixelTheme.Text, d.division);
            if (d.move == 1) Pills(p, f, new List<(string, Color, Color)> { ("▲ 승격", UpFill, UpText) });
            else if (d.move == -1) Pills(p, f, new List<(string, Color, Color)> { ("▼ 강등", DownFill, DownText) });
            if (!string.IsNullOrEmpty(d.toTeam))
            {
                Caption(p, f, "이적");
                var row = Box(p, Tile, 64);
                PixelUI.Fit(PixelUI.Label(row, f, d.fromTeam, 20, PixelTheme.TextDim, .03f, 0f, .42f, 1f, TextAnchor.MiddleCenter), 12);
                PixelUI.Label(row, f, "→", 28, PixelTheme.Accent, .42f, 0f, .58f, 1f, TextAnchor.MiddleCenter);
                PixelUI.Fit(PixelUI.Label(row, f, d.toTeam, 22, PixelTheme.Accent, .58f, 0f, .97f, 1f, TextAnchor.MiddleCenter), 12);
            }
            if (d.newWage > 0)
            {
                Caption(p, f, "계약");
                Change(p, f, "주급", d.oldWage > 0 ? SeasonSystem.Money(d.oldWage) : "-", SeasonSystem.Money(d.newWage),
                       d.newWage >= d.oldWage ? UpText : DownText);
            }
            if (!string.IsNullOrEmpty(d.note)) Note(p, f, d.note, PixelTheme.TextDim);
        }

        // 한 선수의 커리어: 포지션·평점, 통산 기록, 트로피, 거쳐 간 팀, 시즌별 기록
        public static void CareerRecord(Transform p, Font f, CareerRecordView v, string top)
        {
            if (v.hasLook) Portrait(p, f, v, top);
            else Hero(p, f, top, v.name, PixelTheme.Accent, v.position + " · " + v.trait + " · 평점 " + Mathf.RoundToInt(v.rating) + " · 커리어 " + v.careerNumber);
            if (v.keeper)
                Tiles(p, f, new[] { ("시즌", v.seasons.ToString(), 0), ("출전", v.apps.ToString(), 0),
                                    ("선방률", v.saves + v.conceded > 0 ? Mathf.RoundToInt(100f * v.saves / (v.saves + v.conceded)) + "%" : "-", 0), ("클린시트", v.cleanSheets.ToString(), v.cleanSheets > 0 ? 1 : 0) });
            else
                Tiles(p, f, new[] { ("시즌", v.seasons.ToString(), 0), ("출전", v.apps.ToString(), 0),
                                    ("골", v.goals.ToString(), v.goals > 0 ? 1 : 0), ("도움", v.assists.ToString(), v.assists > 0 ? 1 : 0) });
            Tiles(p, f, new[] { ("평균 평점", v.avgRating > 0f ? v.avgRating.ToString("0.00") : "-", v.avgRating >= 7f ? 2 : 0),
                                ("최고 성적", string.IsNullOrEmpty(v.best) ? "-" : v.best, v.best.EndsWith(" 1위") ? 1 : 0),
                                ("트로피", v.trophyTotal.ToString(), v.trophyTotal > 0 ? 1 : 0) });
            if (v.trophies.Count > 0)
            {
                var chips = new List<string>();
                foreach (var t in v.trophies) chips.Add("★ " + AwardSystem.KindName(t.Key) + (t.Value > 1 ? " ×" + t.Value : ""));
                Chips(p, f, "트로피", chips.ToArray(), GoldRow, PixelTheme.Accent);
            }
            if (v.teams.Count > 0)
            {
                Caption(p, f, "거쳐 간 팀");
                Note(p, f, string.Join("  →  ", v.teams), PixelTheme.Text, 16, v.teams.Count > 3 ? 52 : 30);
            }
            Caption(p, f, "시즌 기록");
            if (v.history.Count == 0) { Note(p, f, "끝낸 시즌이 없습니다", PixelTheme.TextDim); return; }
            var head = PixelUI.Block(p, 24);
            PixelUI.Label(head, f, "시즌", 14, PixelTheme.TextDim, .01f, 0f, .11f, 1f, TextAnchor.MiddleCenter);
            PixelUI.Label(head, f, "순위", 14, PixelTheme.TextDim, .11f, 0f, .29f, 1f, TextAnchor.MiddleCenter);
            PixelUI.Label(head, f, "팀", 14, PixelTheme.TextDim, .30f, 0f, .64f, 1f, TextAnchor.MiddleLeft);
            PixelUI.Label(head, f, v.keeper ? "선방률 · CS" : "골 · 도움", 14, PixelTheme.TextDim, .64f, 0f, .84f, 1f, TextAnchor.MiddleCenter);
            PixelUI.Label(head, f, "평점", 14, PixelTheme.TextDim, .84f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            for (int i = 0; i < v.history.Count; i++)
            {
                var h = v.history[i];
                bool champ = h.finalPosition == 1;
                var r = Box(p, champ ? GoldRow : RowColor, 34);
                PixelUI.Label(r, f, (i + 1).ToString(), 17, PixelTheme.Text, .01f, 0f, .11f, 1f, TextAnchor.MiddleCenter);
                string pos = (h.division > 0 ? h.division + "부 " : "") + (h.finalPosition > 0 ? h.finalPosition + "위" : "-");
                PixelUI.Fit(PixelUI.Label(r, f, pos, 16, champ ? PixelTheme.Accent : PixelTheme.Text, .11f, 0f, .29f, 1f, TextAnchor.MiddleCenter), 10);
                PixelUI.Fit(PixelUI.Label(r, f, h.teamName, 15, PixelTheme.TextDim, .30f, 0f, .64f, 1f, TextAnchor.MiddleLeft), 10);
                PixelUI.Label(r, f, h.keeper ? KeeperLine(h) : h.playerGoals + " · " + h.playerAssists, 16, (h.keeper ? h.cleanSheets : h.playerGoals + h.playerAssists) > 0 ? PixelTheme.Accent : PixelTheme.Text, .64f, 0f, .84f, 1f, TextAnchor.MiddleCenter);
                PixelUI.Label(r, f, h.appearances > 0 ? h.averageRating.ToString("0.0") : "-", 16, h.averageRating >= 7f ? UpText : PixelTheme.Text, .84f, 0f, .99f, 1f, TextAnchor.MiddleCenter);
            }
        }

        // 은퇴 확인: 이번 커리어 기록과 은퇴 후 안내
        public static void RetireConfirm(Transform p, Font f, CareerRecordView v, int legends, int need)
        {
            CareerRecord(p, f, v, "은퇴하면 '내가 키운 선수'에 남습니다");
            Caption(p, f, "은퇴 후");
            Note(p, f, "내가 키운 선수 " + (legends + 1) + "명이 됩니다", PixelTheme.Text);
            Note(p, f, need > 0 ? "은퇴 선수는 감독 커리어의 선수가 됩니다" : "감독 커리어에서 무료로 영입할 수 있습니다", PixelTheme.TextDim, 15);
            Note(p, f, "새 선수를 만들어 처음부터 시작합니다.", PixelTheme.Text);
            Note(p, f, "트로피 · 리그 상황은 그대로", PixelTheme.TextDim, 15);
            if (need > 0)
                Note(p, f, legends + 1 >= need ? "내 팀을 창단할 수 있게 됩니다!" : "내 팀 창단까지 " + (need - legends - 1) + "명 더", PixelTheme.Accent, 15);
        }

        // 은퇴 직후 한 번 보여 주는 커리어 카드
        public static void RetiredCard(Transform p, Font f, CareerRecordView v, int legends, int need, bool canFound, bool hasClub)
        {
            CareerRecord(p, f, v, "은퇴 · 커리어 카드");
            Caption(p, f, "내가 키운 선수");
            Note(p, f, "내가 키운 선수 " + legends + "명", PixelTheme.Text);
            if (hasClub) Note(p, f, "감독 커리어에서 무료로 영입할 수 있습니다", PixelTheme.Accent, 15);
            else if (canFound) Note(p, f, "맨 처음 화면에서 내 팀을 만들 수 있습니다!", PixelTheme.Accent, 15);
            else Note(p, f, "내 팀 창단까지 " + Mathf.Max(0, need - legends) + "명 더", PixelTheme.TextDim, 15);
        }

        public static void RetireDone(Transform p, Font f, string oldName, string newName, int legends, int need, bool canFound)
        {
            Hero(p, f, oldName + " 은퇴", newName, PixelTheme.Accent, "새 커리어가 시작됩니다");
            Tiles(p, f, new[] { ("내가 키운 선수", legends + "명", 1), ("창단 조건", Mathf.Min(legends, need) + " / " + need, canFound ? 2 : 0) });
            if (canFound) Note(p, f, "커리어 탭에서 감독 커리어를 시작할 수 있습니다!", PixelTheme.Accent);
        }

        public static void ClubFounded(Transform p, Font f, string name, int kitIndex, string tactic, int legends, float strength, string division, bool offered)
        {
            Hero(p, f, "내 팀 창단", name, PixelTheme.Accent, tactic);
            var kit = Box(p, Tile, 120);
            TeamKits.PreviewImage(kit, kitIndex, .36f, .04f, .64f, .96f);
            Tiles(p, f, new[] { ("은퇴 선수", legends + "명", 1), ("팀 전력", strength.ToString("0"), 0) });
            Note(p, f, division + "에서 시작합니다", PixelTheme.Text);
            Note(p, f, "은퇴 선수 " + legends + "명 + 새 선수들로 팀을 꾸렸습니다", PixelTheme.TextDim, 15);
            Note(p, f, "앞으로 은퇴하는 선수는 무료로 영입할 수 있습니다", PixelTheme.TextDim, 15);
        }

        public static void TransferConfirm(Transform p, Font f, string team, string division, int startPercent, int wage, int currentWage)
        {
            Hero(p, f, "다음 시즌에 뛸 팀", team, PixelTheme.Accent, division);
            var items = new List<(string, string, int)> { ("선발 확률", startPercent + "%", startPercent >= 80 ? 2 : 0) };
            if (wage > 0) items.Add(("주급", SeasonSystem.Money(wage), wage > currentWage ? 2 : wage < currentWage ? 3 : 0));
            if (currentWage > 0) items.Add(("지금 주급", SeasonSystem.Money(currentWage), 0));
            Tiles(p, f, items.ToArray());
            Warning(p, f, "확정하면 바꿀 수 없습니다");
        }

        // 감독 룸 연봉협상: 고른 요구를 한 번 더 확인
        public static void WageAskConfirm(Transform p, Font f, int ask, int offer, int wage, int chance, int failWage, int currentWage)
        {
            Hero(p, f, ManagerRoom.AskName[ask], SeasonSystem.Money(wage), PixelTheme.Accent, ask == 0 ? "감독이 제시한 다음 시즌 주급" : "제시액 " + SeasonSystem.Money(offer) + "에서 +" + Mathf.RoundToInt(ManagerRoom.AskRaise[ask] * 100f) + "%");
            var items = new List<(string, string, int)> { ("지금 주급", currentWage > 0 ? SeasonSystem.Money(currentWage) : "-", 0) };
            if (ask > 0) { items.Add(("성공 확률", chance + "%", chance >= 70 ? 2 : chance < 40 ? 3 : 0)); items.Add(("실패하면", SeasonSystem.Money(failWage), 3)); }
            Tiles(p, f, items.ToArray());
            Note(p, f, "잔류하면 이 주급으로 다음 시즌을 뜁니다 (이적하면 새 팀 주급)", PixelTheme.TextDim, 15);
            Warning(p, f, "협상은 시즌마다 한 번, 결과는 바꿀 수 없습니다");
        }

        // 감독 룸 연봉협상 결과
        public static void WageResult(Transform p, Font f, bool asked, bool won, int oldWage, int newWage)
        {
            Hero(p, f, !asked ? "계약서에 서명했습니다" : won ? "요구가 받아들여졌습니다!" : "감독이 요구를 거절했습니다", SeasonSystem.Money(newWage),
                 won ? PixelTheme.Accent : PixelTheme.Text, "다음 시즌 주급 (잔류할 때)");
            if (asked) Pills(p, f, new List<(string, Color, Color)> { won ? ("협상 성공", UpFill, UpText) : ("협상 실패 · 제시액보다 깎임", DownFill, DownText) });
            Change(p, f, "주급", oldWage > 0 ? SeasonSystem.Money(oldWage) : "-", SeasonSystem.Money(newWage), newWage >= oldWage ? UpText : DownText);
            Note(p, f, "이제 이적 제안을 고르거나 잔류하세요", PixelTheme.TextDim, 15);
        }

        // 감독 룸 포지션 면담: 거절하기 전에 확인
        public static void ConsultDecline(Transform p, Font f, string mainPos, string newPos)
        {
            Hero(p, f, "이번 시즌 남은 경기", mainPos, PixelTheme.Text, newPos + " 제안을 거절합니다");
            Warning(p, f, "거절하면 이번 시즌에는 다시 제안하지 않습니다");
        }

        // 감독 룸 포지션 면담: 받아들이기 전에 확인
        public static void ConsultConfirm(Transform p, Font f, string mainPos, string newPos, int ratingNow, int ratingThere, int startNow, int startThere)
        {
            Hero(p, f, "이번 시즌 남은 경기", newPos, PixelTheme.Accent, "주 포지션(" + mainPos + ")은 그대로");
            Tiles(p, f, new[] { ("지금 자리 평점", ratingNow.ToString(), 0), (newPos + " 평점", ratingThere.ToString(), ratingThere > ratingNow ? 2 : 0),
                                ("선발 확률", startNow + "% → " + startThere + "%", startThere > startNow ? 2 : startThere < startNow ? 3 : 0) });
            Note(p, f, "감독의 신뢰로 선발 판단 평점 +" + ManagerRoom.TrustBonus.ToString("0"), PixelTheme.TextDim, 15);
            Warning(p, f, "받아들이면 이번 시즌이 끝날 때까지 바꿀 수 없습니다");
        }

        public static void StayConfirm(Transform p, Font f, string team)
        {
            Hero(p, f, "다음 시즌에도 뛸 팀", team, PixelTheme.Text, "모든 이적 제안을 거절합니다");
            Warning(p, f, "확정하면 바꿀 수 없습니다");
        }

        // 저장된 시상 문장을 배지와 내용으로 나눕니다. 예: "* 득점왕: 이름, 12골" -> 수상 / 득점왕 / 이름, 12골
        public static AwardRow ParseAward(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string s = line.Trim();
            int level = 0;
            if (s.StartsWith("***")) { level = 2; s = s.Trim('*', ' '); }
            else if (s.StartsWith("*")) { level = 1; s = s.TrimStart('*', ' '); }
            int colon = s.IndexOf(": "), bang = s.IndexOf("! ");
            string label = "", text = s;
            if (colon > 0 && (bang < 0 || colon < bang)) { label = s.Substring(0, colon); text = s.Substring(colon + 2); }
            else if (bang > 0) { label = s.Substring(0, bang); text = s.Substring(bang + 2); }
            return new AwardRow { level = level, label = label, text = text };
        }

        // 선수 모습 카드: 왼쪽에 선수 그림(그 선수의 머리색·피부색·유니폼·축구화), 오른쪽에 이름과 포지션
        static void Portrait(Transform p, Font f, CareerRecordView v, string top)
        {
            var b = Box(p, Tile, 190);
            var sprite = LookSprite(v.hair, v.skin, v.kit, v.boots, b.gameObject, v.keeper);
            if (sprite != null)
            {
                var img = PixelUI.Img(b, Color.white, .02f, .03f, .36f, .97f);
                img.sprite = sprite; img.preserveAspect = true;
            }
            float x0 = sprite != null ? .38f : .03f;
            PixelUI.Fit(PixelUI.Label(b, f, top, 16, PixelTheme.TextDim, x0, .78f, .97f, .96f, TextAnchor.MiddleLeft), 11);
            PixelUI.Fit(PixelUI.Label(b, f, v.name, 40, PixelTheme.Accent, x0, .44f, .97f, .78f, TextAnchor.MiddleLeft), 20);
            PixelUI.Fit(PixelUI.Label(b, f, v.position + " · " + v.trait, 20, PixelTheme.Text, x0, .25f, .97f, .44f, TextAnchor.MiddleLeft), 12);
            PixelUI.Fit(PixelUI.Label(b, f, "평점 " + Mathf.RoundToInt(v.rating) + " · 커리어 " + v.careerNumber, 17, PixelTheme.TextDim, x0, .05f, .97f, .25f, TextAnchor.MiddleLeft), 11);
        }

        // 정면 대기 그림에 외형을 입힌 그림. 그림은 owner가 사라질 때 같이 지웁니다.
        public static Sprite LookSprite(int hair, int skin, int kit, int boots, GameObject owner, bool gloves = false)
        {
            var asset = Resources.Load<TextAsset>("Art/Chars/blue_idle_front_0");
            if (asset == null) return null;
            var tex = PlayerLook.LoadRecolored(asset.bytes, hair, skin, kit, boots, gloves);
            if (tex == null) return null;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            var owned = owner.GetComponent<OwnedObjects>() ?? owner.AddComponent<OwnedObjects>();
            owned.items.Add(tex); owned.items.Add(sprite);
            return sprite;
        }

        // 선수 세부 능력치: 포지션·나이·능력, 능력치 막대, 이번 시즌 기록
        public static void PlayerDetail(Transform p, Font f, SquadRowView r, string division)
        {
            string style = r.StyleName();
            Hero(p, f, Ko.RoleTag(r.role) + (style.Length > 0 ? " · " + style : "") + (r.me ? " · 내 선수" : r.legend ? " · 내가 키운 선수 ★" : ""), r.name, r.me || r.legend ? PixelTheme.Accent : PixelTheme.Text,
                 (r.number > 0 ? "등번호 " + r.number + " · " : "") + (r.age > 0 ? r.age + "세 · " : "") + "능력 " + Mathf.RoundToInt(r.rating));
            if (r.attrs != null)
            {
                Caption(p, f, "능력치");
                for (int k = 0; k < 6; k++) Bar(p, f, Ko.Attr((AttributeKind)k), r.attrs[k]);   // GK 능력까지 모든 선수에게 보여 줌
                if (!r.me && !r.legend) { Note(p, f, "능력과 포지션으로 추정한 값입니다", PixelTheme.TextDim, 14); Note(p, f, "플레이 유형은 가장 두드러진 능력치로 정해집니다", PixelTheme.TextDim, 14); }
            }
            Caption(p, f, "이번 시즌" + (string.IsNullOrEmpty(division) ? "" : " · " + division));
            if (r.line == null) Note(p, f, "1군으로 뛴 기록이 없습니다", PixelTheme.TextDim);
            else
            {
                Tiles(p, f, new[] { ("출전", r.line.apps.ToString(), 0), ("평점", r.line.apps > 0 ? r.line.avg.ToString("0.0") : "-", r.line.avg >= 7f ? 1 : 0) });
                if (r.role == SquadRole.GK)   // 골키퍼: 선방이 중심
                    Tiles(p, f, new[] { ("선방", r.line.saves.ToString(), r.line.saves > 0 ? 1 : 0), ("골", r.line.goals.ToString(), 0), ("도움", r.line.assists.ToString(), r.line.assists > 0 ? 1 : 0) });
                else
                    Tiles(p, f, new[] { ("골", r.line.goals.ToString(), r.line.goals > 0 ? 1 : 0), ("도움", r.line.assists.ToString(), r.line.assists > 0 ? 1 : 0), ("수비", r.line.defense.ToString(), r.line.defense > 0 ? 1 : 0) });
            }
        }

        // 두 선수 비교: 능력치마다 두 막대를 나란히, 더 높은 쪽을 강조
        public static void ComparePlayers(Transform p, Font f, SquadRowView a, SquadRowView b)
        {
            var head = Box(p, Tile, 70);
            PixelUI.Fit(PixelUI.Label(head, f, a.name + (a.legend ? " ★" : ""), 22, PixelTheme.Accent, .02f, .45f, .46f, .98f, TextAnchor.MiddleLeft), 12);
            PixelUI.Fit(PixelUI.Label(head, f, Ko.RoleTag(a.role) + " " + a.StyleName() + "  능력 " + Mathf.RoundToInt(a.rating), 16, PixelTheme.Text, .02f, .04f, .46f, .45f, TextAnchor.MiddleLeft), 11);
            PixelUI.Label(head, f, "VS", 20, PixelTheme.TextDim, .44f, 0f, .56f, 1f, TextAnchor.MiddleCenter);
            PixelUI.Fit(PixelUI.Label(head, f, b.name + (b.legend ? " ★" : ""), 22, PixelTheme.OurText, .54f, .45f, .98f, .98f, TextAnchor.MiddleRight), 12);
            PixelUI.Fit(PixelUI.Label(head, f, "능력 " + Mathf.RoundToInt(b.rating) + "  " + b.StyleName() + " " + Ko.RoleTag(b.role), 16, PixelTheme.Text, .54f, .04f, .98f, .45f, TextAnchor.MiddleRight), 11);
            Caption(p, f, "능력치");
            bool keeper = a.role == SquadRole.GK || b.role == SquadRole.GK;
            for (int k = 0; k < 6; k++)   // GK 능력까지
                CompareRow(p, f, Ko.Attr((AttributeKind)k), a.attrs != null ? a.attrs[k] : 0f, b.attrs != null ? b.attrs[k] : 0f);
            Caption(p, f, "이번 시즌");
            var la = a.line ?? new SeasonLine(); var lb = b.line ?? new SeasonLine();
            CompareRow(p, f, "출전", la.apps, lb.apps, false);
            CompareRow(p, f, "골", la.goals, lb.goals, false);
            CompareRow(p, f, "도움", la.assists, lb.assists, false);
            CompareRow(p, f, keeper ? "선방" : "수비", keeper ? la.saves : la.defense, keeper ? lb.saves : lb.defense, false);
            if (!(a.legend && b.legend)) Note(p, f, "★가 없는 선수의 능력치는 능력과 포지션으로 추정한 값입니다", PixelTheme.TextDim, 14);
        }

        // 비교 한 줄: 왼쪽 값·막대(오른쪽으로 자람) | 이름 | 막대·값. bars가 false면 숫자만
        static void CompareRow(Transform p, Font f, string label, float va, float vb, bool bars = true)
        {
            var r = Box(p, RowColor, 34);
            Color win = PixelTheme.Accent, lose = PixelTheme.TextDim;
            Color ca = va > vb ? win : va < vb ? lose : PixelTheme.Text, cb = vb > va ? win : vb < va ? lose : PixelTheme.Text;
            PixelUI.Label(r, f, Mathf.RoundToInt(va).ToString(), 19, ca, .01f, 0f, .12f, 1f, TextAnchor.MiddleLeft);
            PixelUI.Fit(PixelUI.Label(r, f, label, 16, PixelTheme.Text, .38f, 0f, .62f, 1f, TextAnchor.MiddleCenter), 10);
            PixelUI.Label(r, f, Mathf.RoundToInt(vb).ToString(), 19, cb, .88f, 0f, .99f, 1f, TextAnchor.MiddleRight);
            if (!bars) return;
            PixelUI.Img(r, PixelTheme.BarBack, .13f, .34f, .37f, .66f);
            PixelUI.Img(r, ca, .37f - .24f * Mathf.Clamp01(va / 100f), .34f, .37f, .66f);
            PixelUI.Img(r, PixelTheme.BarBack, .63f, .34f, .87f, .66f);
            PixelUI.Img(r, cb, .63f, .34f, .63f + .24f * Mathf.Clamp01(vb / 100f), .66f);
        }

        // 능력치 한 줄: 이름, 막대, 숫자
        static void Bar(Transform p, Font f, string label, float value)
        {
            var b = Box(p, RowColor, 34);
            PixelUI.Fit(PixelUI.Label(b, f, label, 17, PixelTheme.Text, .03f, 0f, .26f, 1f, TextAnchor.MiddleLeft), 11);
            PixelUI.Img(b, PixelTheme.BarBack, .28f, .32f, .86f, .68f);
            Color c = value >= 80f ? PixelTheme.Accent : value >= 60f ? PixelTheme.Up : value >= 40f ? PixelTheme.OurText : new Color(.6f, .6f, .65f, 1f);
            PixelUI.Img(b, c, .28f, .32f, .28f + .58f * Mathf.Clamp01(value / 100f), .68f);
            PixelUI.Label(b, f, Mathf.RoundToInt(value).ToString(), 19, c, .87f, 0f, .98f, 1f, TextAnchor.MiddleRight);
        }

        // 골키퍼 시즌 한 줄: 선방률 · 클린시트
        public static string KeeperLine(SeasonSummary h) { return (h.saves + h.conceded > 0 ? Mathf.RoundToInt(h.SaveRate * 100f) + "%" : "-") + " · " + h.cleanSheets; }

        // ---------- 부품 ----------
        // 큰 머리: 위 작은 글, 가운데 큰 글, 아래 작은 글
        static void Hero(Transform p, Font f, string top, string big, Color bigColor, string bottom)
        {
            bool hasBottom = !string.IsNullOrEmpty(bottom);
            var b = Box(p, Tile, hasBottom ? 140 : 112);
            PixelUI.Fit(PixelUI.Label(b, f, top, 18, PixelTheme.TextDim, .03f, hasBottom ? .76f : .70f, .97f, .97f, TextAnchor.MiddleCenter), 12);
            PixelUI.Fit(PixelUI.Label(b, f, big, 56, bigColor, .03f, hasBottom ? .26f : .04f, .97f, hasBottom ? .78f : .72f, TextAnchor.MiddleCenter), 24);
            if (hasBottom) PixelUI.Fit(PixelUI.Label(b, f, bottom, 18, PixelTheme.TextDim, .03f, .03f, .97f, .27f, TextAnchor.MiddleCenter), 12);
        }

        // 가운데 정렬된 배지들 (우승, 승격 등)
        static void Pills(Transform p, Font f, List<(string text, Color fill, Color color)> items)
        {
            var row = PixelUI.Block(p, 40);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            foreach (var it in items)
            {
                var pill = PixelUI.NewRect("Pill", row);
                pill.gameObject.AddComponent<Image>().color = it.fill;
                pill.gameObject.AddComponent<LayoutElement>().preferredWidth = 250;
                PixelUI.Fit(PixelUI.Label(pill, f, it.text, 20, it.color, .04f, 0f, .96f, 1f, TextAnchor.MiddleCenter), 12);
            }
        }

        // 구역 제목: 작은 글자와 밑줄
        static void Caption(Transform p, Font f, string text)
        {
            var b = PixelUI.Block(p, 30);
            PixelUI.Label(b, f, text, 17, PixelTheme.TextDim, 0f, .12f, 1f, 1f, TextAnchor.MiddleLeft);
            var line = PixelUI.Img(b, PixelTheme.PanelEdge, 0f, 0f, 1f, .06f);
            line.color = new Color(line.color.r, line.color.g, line.color.b, .6f);
        }

        // 숫자 타일 한 줄. tone 0 보통, 1 금색(강조), 2 초록(좋음), 3 빨강(나쁨)
        static void Tiles(Transform p, Font f, (string label, string value, int tone)[] items)
        {
            var row = PixelUI.Block(p, 70);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            foreach (var it in items)
            {
                var tile = PixelUI.NewRect("Tile", row);
                tile.gameObject.AddComponent<Image>().color = it.tone == 1 ? GoldFill : Tile;
                Color c = it.tone == 1 ? PixelTheme.Accent : it.tone == 2 ? UpText : it.tone == 3 ? DownText : PixelTheme.Text;
                PixelUI.Fit(PixelUI.Label(tile, f, it.value, 26, c, .04f, .36f, .96f, 1f, TextAnchor.MiddleCenter), 14);
                PixelUI.Fit(PixelUI.Label(tile, f, it.label, 15, PixelTheme.TextDim, .04f, 0f, .96f, .38f, TextAnchor.MiddleCenter), 11);
            }
        }

        // 시상 한 줄: 왼쪽 배지(상 이름), 오른쪽 내용. 받은 상은 금색.
        static void Award(Transform p, Font f, AwardRow a)
        {
            bool won = a.level > 0;
            var row = Box(p, won ? GoldRow : RowColor, a.level == 2 ? 44 : 36);
            bool hasLabel = !string.IsNullOrEmpty(a.label);
            if (hasLabel)
            {
                var badge = PixelUI.Img(row, won ? PixelTheme.Accent : Tile, .015f, .12f, .32f, .88f);
                PixelUI.Fit(PixelUI.Label(badge.rectTransform, f, a.label, 16, won ? Dark : PixelTheme.TextDim, .04f, 0f, .96f, 1f, TextAnchor.MiddleCenter), 10);
            }
            PixelUI.Fit(PixelUI.Label(row, f, (won ? "★ " : "") + a.text, a.level == 2 ? 20 : 17, won ? PixelTheme.Accent : PixelTheme.TextDim,
                hasLabel ? .35f : .03f, 0f, .98f, 1f, hasLabel ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter), 11);
        }

        // 바뀌는 값: 왼쪽 이름, 오른쪽 "전 → 후"
        static void Change(Transform p, Font f, string label, string from, string to, Color toColor)
        {
            var b = Box(p, Tile, 58);
            PixelUI.Fit(PixelUI.Label(b, f, label, 18, PixelTheme.TextDim, .03f, 0f, .36f, 1f, TextAnchor.MiddleLeft), 12);
            PixelUI.Fit(PixelUI.Label(b, f, from, 22, PixelTheme.TextDim, .36f, 0f, .62f, 1f, TextAnchor.MiddleRight), 12);
            PixelUI.Label(b, f, "→", 24, PixelTheme.Accent, .62f, 0f, .72f, 1f, TextAnchor.MiddleCenter);
            PixelUI.Fit(PixelUI.Label(b, f, to, 26, toColor, .72f, 0f, .98f, 1f, TextAnchor.MiddleLeft), 12);
        }

        // 제목 + 작은 칩들 (한 줄에 4개)
        static void Chips(Transform p, Font f, string title, string[] items, Color fill, Color color)
        {
            var head = PixelUI.Block(p, 28);
            PixelUI.Label(head, f, title, 18, color, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
            const int PerRow = 4;
            for (int i = 0; i < items.Length; i += PerRow)
            {
                var row = PixelUI.Block(p, 34);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 6; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
                for (int k = 0; k < PerRow; k++)
                {
                    var chip = PixelUI.NewRect("Chip", row);
                    if (i + k >= items.Length) continue;   // 빈 칸으로 폭을 맞춤
                    chip.gameObject.AddComponent<Image>().color = new Color(fill.r, fill.g, fill.b, .75f);
                    PixelUI.Fit(PixelUI.Label(chip, f, items[i + k], 16, color, .04f, 0f, .96f, 1f, TextAnchor.MiddleCenter), 10);
                }
            }
        }

        static void Warning(Transform p, Font f, string text)
        {
            Gap(p, 2);
            var b = Box(p, new Color(DownFill.r, DownFill.g, DownFill.b, .55f), 36);
            PixelUI.Label(b, f, "! " + text, 18, DownText, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        static void Note(Transform p, Font f, string text, Color color, int size = 17, float height = 30)
        {
            var b = PixelUI.Block(p, height);
            PixelUI.Fit(PixelUI.Label(b, f, text, size, color, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter), 11);
        }

        static RectTransform Box(Transform p, Color c, float height)
        {
            var b = PixelUI.Block(p, height);
            b.gameObject.AddComponent<Image>().color = c;
            return b;
        }

        static void Gap(Transform p, float height) { PixelUI.Block(p, height); }
    }
}
