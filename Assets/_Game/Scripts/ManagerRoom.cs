using System;
using UnityEngine;
namespace MyFootballCareer
{
    // 커리어 탭 '감독 룸'에 보여 줄 내용
    [Serializable] public class ManagerRoomView
    {
        public string teamId = "", teamName = "", status = "";
        public string mainPos = "", playPos = ""; public bool moved;   // moved: 감독 제안으로 이번 시즌 다른 자리에서 뜀
        public string grade = ""; public int score = -1;
        // 포지션 면담 (consult가 true일 때)
        public bool consult; public string consultPos = "", consultLine = "";
        public int ratingNow, ratingThere, startNow, startThere;
        // 연봉협상: 0 시즌 중, 1 협상을 기다림, 2 협상 마침, 3 이적이 확정되어 협상 없음
        public int talk;
        public int wageNow, offer, result, ask; public bool won;
        public string talkLine = "";   // 감독의 말: 시즌 활약 평가와 주급을 정한 이유
        public int[] askWage = new int[3], askChance = new int[3];   // 요구별 주급과 성공 확률(%)
    }

    // 감독 룸: 시즌이 끝나면 연봉협상(마쳐야 이적을 고르고 다음 시즌을 시작함),
    // 시즌 중에는 감독이 능력치에 더 맞는 자리를 권하는 포지션 면담 (주 포지션은 그대로, 받아들이면 그 시즌 남은 경기만 그 자리)
    public static class ManagerRoom
    {
        public static readonly float[] AskRaise = { 0f, 0.10f, 0.25f };   // 요구별 인상률: 제시액 수락, 10% 추가, 25% 추가
        public static readonly string[] AskName = { "제시액 수락", Mathf.RoundToInt(AskRaise[1] * 100f) + "% 추가 요구", Mathf.RoundToInt(AskRaise[2] * 100f) + "% 추가 요구" };   // 인상률에서 만듦
        const float FailCut = 0.95f;        // 요구가 거절되면 제시액의 95%로 계약
        const float ConsultGap = 4f;        // 다른 자리 평점이 주 포지션보다 이만큼 높아야 면담을 요청
        const int ConsultAfter = 3;         // 이만큼 경기를 치렀고 남은 경기도 이만큼 있을 때 요청
        public const float TrustBonus = 3f; // 제안을 받아들이면 감독 신뢰로 선발 판단 평점 +3 (선발 확률 +10%p)
        static readonly Position[] Outfield = { Position.Forward, Position.Midfielder, Position.Defender };

        // 이번 시즌을 가리키는 값 (0이면 '없음'과 헷갈리므로 1로)
        static int Seed(SaveData s) { int v = s.season != null ? s.season.seed : 0; return v == 0 ? 1 : v; }
        static bool Active(SaveData s) { return s != null && s.player != null && !s.teamMode && !s.noActivePlayer && s.season != null; }

        // ---------- 연봉협상 ----------
        public static bool NegotiationDone(SaveData s) { return s != null && s.season != null && s.wageTalkSeed == Seed(s); }

        // 협상을 해야 하는지: 시즌이 끝났고 아직 협상하지 않았으며 이적도 확정하지 않았을 때
        public static bool NeedsNegotiation(SaveData s)
        {
            return Active(s) && SeasonSystem.IsComplete(s) && !NegotiationDone(s) && string.IsNullOrEmpty(s.pendingTeamId);
        }

        // 잔류할 때 다음 시즌 주급 (협상하지 않았으면 0)
        public static int NegotiatedWage(SaveData s) { return NegotiationDone(s) ? s.wageTalkWage : 0; }

        // 이번 시즌 성적 점수 (0~100, 아직 없으면 50)
        static float Score(SaveData s) { return s.offersScore >= 0 && s.offersSeason == s.season.seasonNumber ? s.offersScore : 50f; }

        static int Round10(float w) { return Mathf.Max(10, Mathf.RoundToInt(w / 10f) * 10); }

        // 감독이 제시하는 다음 시즌 주급: 시즌이 끝날 때의 능력치·다음 시즌 부의 주급 × 성적 배율 (점수 0이면 0.9배, 100이면 1.15배)
        // 처음 계산할 때 저장해 두고 그 시즌 동안 그대로 씀 (훈련으로 능력치가 올라도 보여 준 제시액과 실제 협상 금액이 같게)
        public static int BaseOffer(SaveData s, MatchSettings ms, CareerSettings career)
        {
            if (s.wageOfferSeed == Seed(s) && s.wageOffer > 0) return s.wageOffer;
            s.wageOffer = Round10(SeasonSystem.WageFor(s, ms, career, s.teamId) * (0.9f + 0.25f * Score(s) / 100f));
            s.wageOfferSeed = Seed(s);
            return s.wageOffer;
        }

        // 제시액을 아직 정하지 않았으면 지금 정함 (정했으면 true: 저장 필요)
        public static bool EnsureOffer(SaveData s, MatchSettings ms, CareerSettings career)
        {
            if (!NeedsNegotiation(s) || (s.wageOfferSeed == Seed(s) && s.wageOffer > 0)) return false;
            BaseOffer(s, ms, career);
            return true;
        }

        public static int AskWage(int baseOffer, int ask) { return Round10(baseOffer * (1f + AskRaise[Mathf.Clamp(ask, 0, 2)])); }

        // 요구가 거절되면 받는 주급 (제시액의 95%)
        public static int FailWage(int baseOffer) { return Round10(baseOffer * FailCut); }

        // 요구가 받아들여질 확률: 성적이 좋을수록 높음
        public static float AskChance(SaveData s, int ask)
        {
            float sc = Score(s) / 100f;
            if (ask <= 0) return 1f;
            if (ask == 1) return Mathf.Clamp(0.35f + 0.6f * sc, 0.35f, 0.95f);
            return Mathf.Clamp(-0.1f + 0.8f * sc, 0.05f, 0.7f);
        }

        // 협상: 결과는 시즌마다 정해져 있음 (불러오기를 반복해도 같은 결과). 마쳤으면 true
        public static bool Negotiate(SaveData s, MatchSettings ms, CareerSettings career, int ask)
        {
            if (!NeedsNegotiation(s)) return false;
            ask = Mathf.Clamp(ask, 0, 2);
            int offer = BaseOffer(s, ms, career);
            var rng = new System.Random(Seed(s) ^ 0x3C5A1 ^ (ask * 7919));
            bool won = ask == 0 || rng.NextDouble() < AskChance(s, ask);
            s.wageTalkSeed = Seed(s);
            s.wageTalkAsk = ask;
            s.wageTalkWon = won;
            s.wageTalkWage = won ? AskWage(offer, ask) : FailWage(offer);
            return true;
        }

        // ---------- 포지션 면담 ----------
        static float RatingAt(SaveData s, MatchSettings ms, CareerSettings career, Position p)
        {
            return MatchSimulation.PositionRating(ms.Profile(p), s.player, career.attributeCap);
        }

        // 이번 경기에서 뛰는 자리 (면담을 받아들였으면 그 자리, 아니면 주 포지션)
        public static Position MatchPosition(SaveData s)
        {
            if (s == null || s.player == null) return Position.Midfielder;
            if (Active(s) && s.consultSeed == Seed(s) && s.consultState == 1 && s.consultPosition >= 0 && s.consultPosition <= (int)Position.Defender
                && s.player.position != Position.Goalkeeper)
                return (Position)s.consultPosition;
            return s.player.position;
        }

        public static bool Moved(SaveData s) { return s != null && s.player != null && MatchPosition(s) != s.player.position; }

        // 경기에 넣을 내 선수: 다른 자리에서 뛰면 그 자리로 바꾼 사본 (저장된 주 포지션은 그대로)
        public static PlayerData MatchPlayer(SaveData s)
        {
            var p = s.player;
            var pos = MatchPosition(s);
            if (p == null || pos == p.position) return p;
            return new PlayerData { playerName = p.playerName, position = pos, trait = p.trait, shooting = p.shooting, passing = p.passing, dribbling = p.dribbling,
                                    defending = p.defending, stamina = p.stamina, goalkeeping = p.goalkeeping, hairColor = p.hairColor, skinTone = p.skinTone,
                                    kitColor = p.kitColor, bootColor = p.bootColor, number = p.number };
        }

        // 선발 판단에 더하는 평점 (감독 제안을 받아들였을 때)
        public static float StartBonus(SaveData s) { return Moved(s) ? TrustBonus : 0f; }

        public static bool ConsultPending(SaveData s)
        {
            return Active(s) && s.consultSeed == Seed(s) && s.consultState == 0 && s.consultPosition >= 0 && !SeasonSystem.IsComplete(s);
        }

        // 시즌 중 한 번: 다른 필드 포지션 평점이 주 포지션보다 충분히 높고, 그 자리 주전보다 낫고, 팀 전체로 봐도 그 자리가 나으면 감독이 면담을 요청. 새로 요청했으면 true
        public static bool EnsureConsult(SaveData s, MatchSettings ms, CareerSettings career)
        {
            if (!Active(s) || s.player.position == Position.Goalkeeper || s.consultSeed == Seed(s)) return false;
            int played = s.season.nextMatchIndex, left = s.season.matches.Count - played;
            if (played < ConsultAfter || left < ConsultAfter) return false;
            var main = s.player.position;
            float mine = RatingAt(s, ms, career, main);
            float bestGain = 0f;
            int pick = -1;
            foreach (var p in Outfield)
            {
                if (p == main) continue;
                float r = RatingAt(s, ms, career, p);
                if (r < mine + ConsultGap) continue;   // 1) 그 자리 평점이 주 포지션보다 충분히 높고
                if (!SquadFit(s, ms, main, mine, p, r, out float gain)) continue;   // 2) 그 자리 주전보다 낫고, 3) 팀 전체로 봐도 그게 나을 때
                if (gain > bestGain) { bestGain = gain; pick = (int)p; }
            }
            if (pick < 0) return false;
            s.consultSeed = Seed(s); s.consultPosition = pick; s.consultState = 0;
            return true;
        }

        // 팀 선수단과 비교: 내가 target 자리로 가면
        //  - 그 자리 주전 중 가장 약한 선수(내가 밀어낼 선수)보다 내 그 자리 평점이 높아야 하고
        //  - 주전 11명 합계가 더 좋아져야 함: (내 target 평점 - 밀려날 target 주전) + (내 자리에 들어올 main 선수 - 내 main 평점) > 0
        //  gain: 주전 합계가 얼마나 좋아지는지 (클수록 감독이 그 자리를 권함)
        static bool SquadFit(SaveData s, MatchSettings ms, Position main, float mainRating, Position target, float targetRating, out float gain)
        {
            gain = 0f;
            var squad = SquadSystem.Find(s, s.teamId);
            var team = ms.FindTeam(s.teamId);
            if (squad == null || team == null) return false;
            var counts = TacticSystem.RoleCounts(TacticSystem.Of(team).formation);
            var mainRole = ClubSystem.RoleOf(main); var targetRole = ClubSystem.RoleOf(target);
            int nMain = counts[(int)mainRole], nTarget = counts[(int)targetRole];
            if (nMain <= 0 || nTarget <= 0) return false;
            var mains = squad.players.FindAll(p => p.role == mainRole); mains.Sort((a, b) => b.rating.CompareTo(a.rating));
            var targets = squad.players.FindAll(p => p.role == targetRole); targets.Sort((a, b) => b.rating.CompareTo(a.rating));
            // 지금: 내가 main 자리 하나를 차지 → main 주전은 위에서 nMain-1명, target 주전은 위에서 nTarget명
            float pushedOut = nTarget - 1 < targets.Count ? targets[nTarget - 1].rating : 0f;   // 내가 target으로 가면 빠질 가장 약한 target 주전
            float comesIn = nMain - 1 < mains.Count ? mains[nMain - 1].rating : 0f;               // 내가 비운 main 자리에 들어올 선수
            if (targetRating <= pushedOut) return false;
            gain = (targetRating - pushedOut) + (comesIn - mainRating);
            return gain > 0f;
        }

        // 면담에 답함. 답했으면 true
        public static bool Answer(SaveData s, bool accept)
        {
            if (!ConsultPending(s)) return false;
            s.consultState = accept ? 1 : 2;
            return true;
        }

        // 감독이 그 자리를 권하는 이유: 내 능력치 중 그 자리에서 가장 중요한 것
        static string Reason(SaveData s, MatchSettings ms, Position target)
        {
            var pr = ms.Profile(target);
            var p = s.player;
            var kinds = new[] { AttributeKind.Shooting, AttributeKind.Passing, AttributeKind.Dribbling, AttributeKind.Defending };
            var weights = new[] { pr.shooting, pr.passing, pr.dribbling, pr.defending };
            int best = 0; float bestV = -1f;
            for (int i = 0; i < kinds.Length; i++) { float v = weights[i] * p.Get(kinds[i]); if (v > bestV) { bestV = v; best = i; } }
            return Ko.Attr(kinds[best]);
        }

        // ---------- 화면 ----------
        public static ManagerRoomView View(SaveData s, MatchSettings ms, CareerSettings career)
        {
            if (!Active(s)) return null;
            var team = ms.FindTeam(s.teamId);
            var v = new ManagerRoomView
            {
                teamId = s.teamId, teamName = team != null ? team.displayName : s.teamId,
                mainPos = Ko.Pos(s.player.position), playPos = Ko.Pos(MatchPosition(s)), moved = Moved(s), wageNow = s.weeklyWage
            };
            bool complete = SeasonSystem.IsComplete(s);
            if (complete && s.offersScore >= 0 && s.offersSeason == s.season.seasonNumber) { v.score = s.offersScore; v.grade = SeasonSystem.Grade(s.offersScore); }

            if (ConsultPending(s) && team != null)
            {
                var target = (Position)s.consultPosition;
                float now = RatingAt(s, ms, career, s.player.position), there = RatingAt(s, ms, career, target);
                v.consult = true; v.consultPos = Ko.Pos(target);
                v.ratingNow = Mathf.FloorToInt(now); v.ratingThere = Mathf.FloorToInt(there);
                v.startNow = Mathf.RoundToInt(MatchSimulation.StartChance(team, now) * 100f);
                v.startThere = Mathf.RoundToInt(MatchSimulation.StartChance(team, there + TrustBonus) * 100f);
                v.consultLine = "\"" + s.player.playerName + ", 네 " + Reason(s, ms, target) + " 능력이면 " + Ko.Pos(target) + "로 뛰어도 충분히 통할 것 같다. 지금 우리 " + Ko.Pos(target) + "보다 네가 낫고, 팀 전체로 봐도 그쪽이 균형이 맞아. 이번 시즌 남은 경기, 그 자리에서 뛰어 보겠나?\"";
            }

            if (complete && !string.IsNullOrEmpty(s.pendingTeamId) && !NegotiationDone(s)) { v.talk = 3; v.status = "감독이 면담을 요청하면 입장할 수 있습니다."; }
            else if (NegotiationDone(s))
            {
                v.talk = 2; v.result = s.wageTalkWage; v.ask = s.wageTalkAsk; v.won = s.wageTalkWon;
                v.status = "감독이 면담을 요청하면 입장할 수 있습니다.";   // 협상을 마친 뒤엔 결과 대신 안내만
            }
            else if (complete)
            {
                v.talk = 1;
                v.offer = BaseOffer(s, ms, career);
                for (int i = 0; i < 3; i++) { v.askWage[i] = AskWage(v.offer, i); v.askChance[i] = Mathf.RoundToInt(AskChance(s, i) * 100f); }
                v.talkLine = TalkLine(s, ms, v.offer);
                v.status = "감독이 면담을 요청했습니다. 감독과 면담하세요.";
            }
            else v.status = v.consult ? "감독이 면담을 요청했습니다. 감독 룸에 입장해 확인하세요."
                          : v.moved ? "이번 시즌은 감독 제안으로 " + v.playPos + "로 뜁니다."
                          : "시즌 중에는 감독이 면담을 요청하면 입장할 수 있습니다.";
            return v;
        }

        // 연봉협상 때 감독의 말: 이번 시즌 활약 평가(등급별) + 기록 + 주급을 정한 이유 (기본 주급에 성적을 얼마나 반영했는지)
        static string TalkLine(SaveData s, MatchSettings ms, int offer)
        {
            float score = Score(s);
            string grade = SeasonSystem.Grade(score);
            string review;
            switch (grade)
            {
                case "S": review = "이번 시즌 자네는 팀의 핵심이었네. 거의 매 경기 최고의 활약을 보여 줬지."; break;
                case "A": review = "아주 좋은 시즌이었네. 꾸준히 경기에 나와 높은 평점을 받아 줬어."; break;
                case "B": review = "괜찮은 시즌이었네. 자네 몫은 충분히 해 줬어."; break;
                case "C": review = "무난한 시즌이었네. 좋은 경기도 있었지만 기복이 있었지."; break;
                case "D": review = "아쉬운 시즌이었네. 출전도 활약도 기대에 못 미쳤어."; break;
                default: review = "솔직히 실망스러운 시즌이었네. 경기에서 보여 준 게 거의 없었지."; break;
            }
            // 주급을 정한 이유: 성적 배율이 기본 주급보다 높은지(올려 줌) 낮은지(깎음)만 짧게
            int pct = Mathf.RoundToInt((0.9f + 0.25f * score / 100f - 1f) * 100f);
            string money = SeasonSystem.Money(offer);
            string how = pct > 0 ? "그 활약을 높이 사서 다음 시즌 주급으로 " + money + "을 제시하겠네."
                       : pct < 0 ? "그래서 다음 시즌 주급은 " + money + "으로 조금 낮출 수밖에 없네."
                       : "다음 시즌 주급으로 " + money + "을 제시하겠네.";
            // 다음 시즌 부가 바뀌면 한마디 (승격하면 기본 주급이 오르고, 강등되면 줄어듦)
            int before = s.season.division, after = SeasonSystem.DivisionOf(s, ms, s.teamId);
            string division = before > 0 && after > 0 && after != before
                ? (after < before ? " 다음 시즌엔 " + ms.DivisionName(after) + "로 올라가니 기본 주급도 그만큼 올랐네."
                                  : " 다음 시즌엔 " + ms.DivisionName(after) + "로 내려가니 기본 주급도 줄었네.")
                : "";
            return "\"" + review + division + " " + how + "\"";
        }
    }
}
