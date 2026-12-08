using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 시작 화면(모드 고르기)
    public partial class CareerBootstrap
    {
        // ---------- 시작 화면 ----------
        void ShowModeSelect()
        {
            if (blocked || current == null) return;
            inMenu = true; inClub = false; retiring = false; choicePrompted = false;
            CloudOnMenu();
            var p = current.player;
            var team = matchSettings.FindTeam(current.teamId);
            var v = new ModeSelectView
            {
                gloves = p.position == Position.Goalkeeper,
                playerName = p.playerName, hair = p.hairColor, skin = p.skinTone, kit = p.kitColor, boots = p.bootColor,
                playerLine = Ko.Pos(p.position) + " · " + (team != null ? team.displayName : "")
                           + (current.season != null && current.season.division > 0 ? " · " + matchSettings.DivisionName(current.season.division) : "")
                           + (current.season != null ? " · 시즌 " + Mathf.Max(1, current.season.seasonNumber) : ""),
                hasClub = club != null, legends = ClubSystem.LegendCount(current), legendNeed = ClubSystem.FoundLegends
            };
            // 선수 카드: 능력치(능력치 평균, 홈 카드와 같은 계산), 소속 줄, 이번 시즌 기록
            float sum = 0f; int count = Ko.AttributeCount(p.position);
            for (int i = 0; i < count; i++) sum += Mathf.Floor(p.Get((AttributeKind)i));
            v.ovr = count > 0 ? Mathf.RoundToInt(sum / count) : 0;
            v.position = p.position; v.keeper = p.position == Position.Goalkeeper;
            v.cardLine = (team != null ? team.displayName : "")
                       + (current.season != null && current.season.division > 0 ? " · " + matchSettings.DivisionName(current.season.division) : "")
                       + (current.season != null ? " · 시즌 " + Mathf.Max(1, current.season.seasonNumber) : "");
            if (current.season != null)
            {
                int saves = 0, conceded = 0;
                foreach (var m in current.season.matches)
                    if (m.played && m.playerPlayed)
                    {
                        v.apps++; v.goals += m.playerGoals; v.assists += m.playerAssists;
                        saves += m.defensiveActions; conceded += m.goalsAgainst;
                        if (m.goalsAgainst == 0) v.cleanSheets++;
                    }
                v.saveRate = SeasonSystem.SaveRateText(saves, conceded);
            }
            if (current.noActivePlayer) { v.noPlayer = true; v.playerName = "육성 중인 선수가 없습니다"; v.playerLine = "선수 커리어 시작을 누르면 새 선수를 만듭니다"; }
            if (club != null)
            {
                ClubSystem.ApplyRoster(club, clubMs, baseTeams);
                v.clubName = club.myClub.name; v.clubKit = TeamKits.Home(ClubSystem.ClubId); v.clubKitDesign = club.myClub.kit;
                v.clubLine = clubMs.DivisionName(club.season.division) + " · 시즌 " + club.season.seasonNumber;   // 부 · 시즌 (은퇴 선수 수는 보이지 않음)
                // 작은 기록 세 칸: 순위(한 경기라도 치렀을 때), 전력, 트로피
                var own = clubMs.FindTeam(ClubSystem.ClubId);
                v.clubStrength = own != null ? Mathf.RoundToInt(own.strength) : 0;
                v.clubTrophies = club.trophies != null ? club.trophies.Count : 0;
                bool played = false;
                foreach (var m in club.season.matches) if (m.played) { played = true; break; }
                if (played)
                {
                    var rows = SeasonSystem.Standings(club, clubMs);
                    for (int i = 0; i < rows.Count; i++) if (rows[i].id == ClubSystem.ClubId) { v.clubRank = (i + 1) + "위"; break; }
                }
            }
            ui.ShowModeSelect(v);
        }

        void PickCareer()
        {
            if (blocked || current == null) return;
            inMenu = false;
            if (current.noActivePlayer) { retiring = true; ui.ShowCreation(true); return; }   // 은퇴 뒤: 새 선수 만들기
            offlineApplied = true;
            string message = menuMessage; menuMessage = null;
            StartPlayer(message, true);   // 선수 키우기를 비운 동안(앱을 껐거나 다른 모드에 있었던 시간)의 오프라인 보상
        }

        // 선수 키우기 설정 탭에서 모드 선택으로: 지금 진행을 저장하고 맨 처음 화면으로 (비운 시간은 돌아올 때 오프라인 보상)
        void ExitToMenu()
        {
            if (blocked || current == null || ui.IsMatchPlaying) return;
            saves.TrySave(current, out _);
            ShowModeSelect();
        }

        void PickClub()
        {
            if (blocked || current == null || club == null) return;
            inMenu = false;
            OpenClubMode();
        }
    }
}
