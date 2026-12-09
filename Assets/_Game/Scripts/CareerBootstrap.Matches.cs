using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 이적, 리그·친선 경기
    public partial class CareerBootstrap
    {
        // 경기 영상용: 한 팀 1군 11명의 세부 능력치 (포메이션 자리 순서). 나만의 팀은 1군 명단, 다른 팀은 선수단의 주전
        // 경기 영상용 우리 팀 이름표: 지금 뛰는 자리의 포지션(포지션 색) + 이름 (자리 순서). youSlot 자리는 내 선수
        static string[] TeamLabels(SaveData save, MatchSettings ms, string teamId, int youSlot, string youName)
        {
            if (save == null || ms == null || string.IsNullOrEmpty(teamId)) return null;
            var xi = SquadSystem.Starters(save, ms, teamId);
            if (xi == null) return null;
            var slots = TacticSystem.Layout(TacticSystem.Of(ms.FindTeam(teamId)).formation);
            var labels = new string[xi.Length];
            for (int i = 0; i < xi.Length; i++)
            {
                string nm = i == youSlot ? youName : xi[i] != null ? xi[i].name : null;
                if (string.IsNullOrEmpty(nm)) continue;
                int dot = nm.IndexOf(". "); if (dot >= 0) nm = nm.Substring(dot + 2);
                var role = i < slots.Length ? slots[i].role : SquadRole.MF;
                labels[i] = "<color=#" + ColorUtility.ToHtmlStringRGB(SquadDialog.RoleColor(role)) + ">" + role + "</color> " + nm;
            }
            return labels;
        }

        // 경기 영상용: 한 팀 주전 11명의 이름 (자리 순서)
        static string[] TeamNames(SaveData save, MatchSettings ms, string teamId)
        {
            if (save == null || ms == null || string.IsNullOrEmpty(teamId)) return null;
            var xi = SquadSystem.Starters(save, ms, teamId);
            if (xi == null) return null;
            var n = new string[xi.Length];
            for (int i = 0; i < xi.Length; i++) n[i] = xi[i] != null ? xi[i].name : null;
            return n;
        }

        // 선수 키우기 이번 시즌 전적: 치른 리그 경기 전부 (최근 경기부터). 누르면 그 경기 결과 창, 닫으면 다시 전적
        void ShowCareerResults()
        {
            if (current == null || current.season == null) return;
            var list = new List<ClubResultLine>();
            var s = current.season;
            for (int i = s.matches.Count - 1; i >= 0; i--)
            {
                var m = s.matches[i];
                if (!m.played) continue;
                var goals = new List<string>();
                if (m.goalNotes != null)
                    foreach (var g in m.goalNotes)
                        if (g.ours) goals.Add(g.minute + "' " + g.scorer + (string.IsNullOrEmpty(g.how) ? "" : "(" + g.how + ")"));
                list.Add(new ClubResultLine { index = i, round = m.round, home = m.home, opponent = m.opponentName, gf = m.goalsFor, ga = m.goalsAgainst, goals = string.Join(", ", goals),
                                              rating = m.playerPlayed ? m.rating : -1f, bench = !m.playerPlayed });   // 내 평점 (최근 결과와 같은 칸)
            }
            ui.ShowSeasonResults("시즌 " + s.seasonNumber + " 전적", list, i =>
            {
                if (current == null || i < 0 || i >= current.season.matches.Count) return;
                var m = current.season.matches[i];
                ui.ShowMatchResult(m.round + "라운드 경기 결과", SeasonSystem.ResultData(m, current, matchSettings, null), ShowCareerResults);
            });
        }

        // 경기 탭 '최근 결과'에서 누른 경기의 결과 창 (닫으면 경기 탭 그대로)
        void ShowMatchDetail(int i)
        {
            if (blocked || current == null || i < 0 || i >= current.season.matches.Count) return;
            var m = current.season.matches[i];
            if (!m.played) return;
            ui.ShowMatchResult(m.round + "라운드 경기 결과", SeasonSystem.ResultData(m, current, matchSettings, null), null);
        }

        // 이적 제안을 고르면 한 번 더 묻고, 확정하면 저장합니다. 확정한 뒤에는 바꿀 수 없습니다.
        void ChooseOffer(string teamId)
        {
            if (blocked || current == null) return;
            if (SeasonSystem.TransferDecided(current)) { ui.SetStatus("이번 시즌 선택은 이미 확정되었습니다."); return; }
            if (NeedTalkFirst()) return;   // 연봉협상 먼저
            var offer = SeasonSystem.FindOffer(current, teamId);
            if (offer == null) return;
            string division = offer.division > 0 ? matchSettings.DivisionName(offer.division) : "";
            int startPercent = Mathf.RoundToInt(offer.startChance * 100f), currentWage = current.weeklyWage;
            ui.ShowCardsConfirm("이적할까요?", (body, font) => PopupCards.TransferConfirm(body, font, offer.teamName, division, startPercent, offer.weeklyWage, currentWage),
                "이적하기", () =>
            {
                if (SeasonSystem.SetPending(current, teamId) == null) return;
                saves.TrySave(current, out string message);
                CloudSoon();
                RefreshSeasonUI();
                ui.SetStatus(offer.teamName + " 이적 확정. 다음 시즌부터 뜁니다. " + message);
            }, ui.OpenTransferDialog);   // 뒤로: 이적 제안 창으로
        }

        void StayWithTeam()
        {
            if (blocked || current == null) return;
            if (SeasonSystem.TransferDecided(current)) { ui.SetStatus("이번 시즌 선택은 이미 확정되었습니다."); return; }
            if (NeedTalkFirst()) return;   // 연봉협상 먼저
            var team = matchSettings.FindTeam(current.teamId);
            string name = team != null ? team.displayName : current.teamId;
            ui.ShowCardsConfirm("잔류할까요?", (body, font) => PopupCards.StayConfirm(body, font, name),
                "잔류하기", () =>
            {
                if (!SeasonSystem.ConfirmStay(current)) return;
                saves.TrySave(current, out string message);
                RefreshSeasonUI();
                ui.SetStatus(name + " 잔류 확정. " + message);
            }, ui.OpenTransferDialog);   // 뒤로: 이적 제안 창으로
        }

        void PlayMatch()
        {
            if (blocked || current == null || ui.IsMatchPlaying) return;

            if (SeasonSystem.IsComplete(current))
            {
                if (NeedTalkFirst()) return;   // 시즌이 끝나면 연봉협상을 꼭 해야 다음 시즌
                string changeMessage = SeasonSystem.StartNextSeason(current, matchSettings, settings, out var newSeason);   // 이적·승강 안내 (바뀐 게 없으면 null)
                int teamKit = TeamKits.PlayerKit(current.teamId, current.player.position);
                if (current.player.kitColor != teamKit) { current.player.kitColor = teamKit; ui.ApplyLook(current.player); }   // 이적하면 새 팀 유니폼으로
                saves.TrySave(current, out string newSeasonMessage);
                RefreshSeasonUI();
                ui.SetStatus("새 시즌이 시작되었습니다. " + newSeasonMessage);
                if (changeMessage != null)
                    ui.ShowCards("새 시즌", (body, font) => PopupCards.NewSeason(body, font, newSeason));
                return;
            }

            long now = GameClock.Now(current);
            if (StaminaSystem.Current(current, trainingSettings, now) <= 0)
            {
                ui.SetStatus("경기 체력이 없습니다. " + IdleRewardSystem.FormatDuration(StaminaSystem.NextIn(current, trainingSettings, now)) + " 뒤에 1 찹니다.");
                RefreshStaminaUI();
                return;
            }
            var record = SeasonSystem.PlayNext(current, matchSettings, settings);
            if (record == null) { ui.SetStatus("경기를 할 수 없습니다: 팀 정보가 없습니다."); return; }
            StaminaSystem.Use(current, trainingSettings, now);
            RefreshStaminaUI();
            CountMatchMissions(record, true);
            saves.TrySave(current, out string message);   // 결과를 바로 저장해 다시 불러와도 바뀌지 않게 합니다.
            ui.SetStatus(message);
            var ownTeam = matchSettings.FindTeam(current.teamId);
            string ownName = ownTeam != null ? ownTeam.displayName : current.teamId;
            // 경기 영상을 보여 준 뒤(건너뛰기 포함) 순위와 요약을 갱신하고 결과를 알려 줍니다.
            ui.ReplayOwnTactic = TacticSystem.Of(ownTeam); ui.ReplayOppTactic = TacticSystem.Of(matchSettings.FindTeam(record.opponentId));
            ui.ReplayOwnKit = TeamKits.Home(current.teamId); ui.ReplayOppKit = TeamKits.Opponent(current.teamId, record.opponentId);
            ui.ReplayYouKit = current.player.kitColor; ui.ReplayTeamMode = false; ui.ReplayDivision = current.season != null ? current.season.division : 0;
            ui.ReplayOwnNames = TeamNames(current, matchSettings, current.teamId); ui.ReplayOppNames = TeamNames(current, matchSettings, record.opponentId);
            ui.ReplayOwnLabels = TeamLabels(current, matchSettings, current.teamId, record.playerPlayed ? SquadSystem.MySlot(current, matchSettings) : -1, current.player.playerName);
            // 세리머니의 '시즌 N호 골': 이번 경기를 뺀 시즌 골 수
            int seasonGoals = 0, seasonAssists = 0;
            foreach (var sm in current.season.matches) if (sm.played && sm.playerPlayed) { seasonGoals += sm.playerGoals; seasonAssists += sm.playerAssists; }
            ui.ReplaySeasonGoals = Mathf.Max(0, seasonGoals - record.playerGoals);
            ui.ReplaySeasonAssists = Mathf.Max(0, seasonAssists - record.playerAssists);
            ui.ShowMatchReplay(record, current.player, ownName, () =>
            {
                RefreshSeasonUI();
                System.Action afterResult = null;
                if (SeasonSystem.IsComplete(current)) CloudSoon();
                if (SeasonSystem.IsComplete(current))   // 마지막 경기라면 결과 팝업을 닫은 뒤 시즌 결산을 보여줍니다.
                    afterResult = ShowSeasonEndWithTrophies;
                ui.ShowMatchResult("경기 결과", SeasonSystem.ResultData(record, current, matchSettings, null), afterResult);
            });
        }

        // 친선 경기: 순위와 상관없는 한 경기. 주급을 받고, friendlyRewardEvery경기마다 노력 포인트 보상
        void PlayFriendly()
        {
            if (blocked || current == null || training == null || ui.IsMatchPlaying) return;
            long now = GameClock.Now(current);
            float wait = training.FriendlyWait(now);
            if (wait > 0f) { ui.SetStatus("다음 친선 경기까지 " + IdleRewardSystem.FormatDuration(wait) + "."); return; }

            var record = SeasonSystem.PlayFriendly(current, matchSettings, settings, new System.Random(unchecked((int)now)));
            if (record == null) { ui.SetStatus("친선 경기를 할 수 없습니다: 상대 팀이 없습니다."); return; }
            long reward = TrainingSystem.CountFriendly(current, trainingSettings, now);
            CountMatchMissions(record, false);
            saves.TrySave(current, out string message);
            ui.SetStatus(message);
            int every = Mathf.Max(1, trainingSettings.friendlyRewardEvery);
            string rewardLine = reward > 0
                ? "\n친선 경기 보상: 노력 포인트 +" + SeasonSystem.Money(reward) + "!"
                : "\n친선 경기 " + current.friendlyCount + "/" + every + "  (" + every + "경기마다 보상)";
            var ownTeam = matchSettings.FindTeam(current.teamId);
            string ownName = ownTeam != null ? ownTeam.displayName : current.teamId;
            ui.ReplayOwnTactic = TacticSystem.Of(ownTeam); ui.ReplayOppTactic = TacticSystem.Of(matchSettings.FindTeam(record.opponentId));
            ui.ReplayOwnKit = TeamKits.Home(current.teamId); ui.ReplayOppKit = TeamKits.Opponent(current.teamId, record.opponentId);
            ui.ReplayYouKit = current.player.kitColor; ui.ReplayTeamMode = false; ui.ReplayDivision = current.season != null ? current.season.division : 0;
            ui.ReplayOwnNames = TeamNames(current, matchSettings, current.teamId); ui.ReplayOppNames = TeamNames(current, matchSettings, record.opponentId);
            ui.ReplayOwnLabels = TeamLabels(current, matchSettings, current.teamId, record.playerPlayed ? SquadSystem.MySlot(current, matchSettings) : -1, current.player.playerName);
            ui.ShowMatchReplay(record, current.player, ownName, () =>
            {
                RefreshMoneyUI();
                RefreshFriendlyUI();
                ui.RefreshTraining(current.player, training);
                ui.ShowMatchResult("친선 경기 결과", SeasonSystem.ResultData(record, current, matchSettings, rewardLine.Trim()), null);
            });
        }

        // 개발용: 경기 체력을 가득 채움 (설정 탭 버튼. 에디터·개발용 빌드에서만 보임)
        void DevFillStamina()
        {
            if (current == null || training == null) return;
            current.staminaUsed = 0;
            current.staminaTicks = GameClock.Now(current);
            saves.TrySave(current, out _);
            RefreshStaminaUI();
            ui.SetStatus("경기 체력을 가득 채웠습니다. (개발용)");
        }

        // 경기 탭의 체력 칸 (시즌이 끝났으면 다음 시즌 시작은 체력을 쓰지 않음)
        void RefreshStaminaUI()
        {
            if (current == null || training == null) return;
            long now = GameClock.Now(current);
            int max = StaminaSystem.Max(trainingSettings), have = StaminaSystem.Current(current, trainingSettings, now);
            string next = have >= max ? "가득 찼습니다" : "다음 회복 " + IdleRewardSystem.FormatDuration(StaminaSystem.NextIn(current, trainingSettings, now))
                + (have < max - 1 ? " · 가득 " + IdleRewardSystem.FormatDuration(StaminaSystem.FullIn(current, trainingSettings, now)) : "");
            ui.SetStamina(have, max, next, have > 0 || SeasonSystem.IsComplete(current));
        }

        void RefreshFriendlyUI()
        {
            if (current == null || training == null) return;
            int every = Mathf.Max(1, trainingSettings.friendlyRewardEvery);
            float wait = training.FriendlyWait(GameClock.Now(current));
            string reward = "노력 포인트 +" + SeasonSystem.Money(training.NextFriendlyReward);
            ui.SetFriendly((every <= 1 ? "친선 경기마다 " + reward
                                       : "친선 경기 " + current.friendlyCount + "/" + every + "   보상 " + reward)
                + "\n" + (wait > 0f ? "다음 친선 경기까지 " + IdleRewardSystem.FormatDuration(wait) : "지금 할 수 있습니다. 주급도 받습니다."),
                wait <= 0f);
        }
    }
}
