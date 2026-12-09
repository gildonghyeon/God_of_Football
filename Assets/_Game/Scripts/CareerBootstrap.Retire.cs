using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 은퇴와 내가 키운 선수
    public partial class CareerBootstrap
    {
        // ---------- 은퇴 ----------
        void Retire()
        {
            if (blocked || current == null) return;
            if (!ClubSystem.CanRetire(current)) { ui.SetStatus("시즌이 끝나야 은퇴할 수 있습니다."); return; }
            var record = ClubSystem.CurrentRecord(current, matchSettings, settings);
            int legends = ClubSystem.LegendCount(current), need = current.hasClub ? 0 : ClubSystem.FoundLegends;
            ui.ShowCardsConfirm("은퇴할까요?", (body, font) => PopupCards.RetireConfirm(body, font, record, legends, need),
                "은퇴하기", DoRetire);
        }

        // 내가 키운 선수 한 명의 커리어 기록
        // 깜짝 선물: 은퇴 선수 5명 (모든 능력치 70). 나만의 팀을 바로 창단해 볼 수 있게. 한 번만 받음
        void GiveSecretLegends()
        {
            if (current == null) return;
            if (current.secretLegendsClaimed) { ui.ShowPopup("이미 받은 선물입니다", "깜짝 선물(은퇴 선수 5명)은 한 번만 받을 수 있습니다.", 70f); return; }
            var picks = new[]
            {
                ("이경민", Position.Forward, Trait.Finisher), ("길동현", Position.Midfielder, Trait.Playmaker), ("조용현", Position.Defender, Trait.Stopper),
                ("임경율", Position.Defender, Trait.BallPlaying), ("D. Raya", Position.Goalkeeper, Trait.ShotStopper)
            };
            if (current.legends == null) current.legends = new List<RetiredPlayer>();
            int no = 9001;
            var cards = new List<CareerPrototypeUI.GiftCard>(); var lines = new List<string>();
            foreach (var (name, pos, trait) in picks)
            {
                while (current.legends.Exists(l => l.careerNumber == no)) no++;   // 커리어 번호가 겹치지 않게 (내가 키운 선수는 1부터)
                current.legends.Add(new RetiredPlayer
                {
                    name = name, position = pos, trait = trait,
                    shooting = 70f, passing = 70f, dribbling = 70f, defending = 70f, stamina = 70f, goalkeeping = 70f,
                    rating = 70f, careerNumber = no++, age = 30, lastTeam = "깜짝 선물"
                });
                GiftLook(current.legends[current.legends.Count - 1]);
                cards.Add(new CareerPrototypeUI.GiftCard { name = name, position = pos, overall = 70 });
                lines.Add(Ko.Pos(pos) + " " + name + "\n   슈팅 70 · 패스 70 · 드리블 70\n   수비 70 · 체력 70 · GK 70");   // 한 줄이 길어 잘리지 않게 두 줄로
            }
            current.secretLegendsClaimed = true;
            saves.TrySave(current, out _);
            CloudSoon();
            RefreshCareerUI();
            // 선물 상자가 열리는 화면을 보여 준 뒤 알림창 (선수마다 능력치)
            ui.ShowGiftOpening(cards.ToArray(), () =>
                ui.ShowPopup("깜짝 선물!", "은퇴 선수 5명이 선물로 추가되었습니다.\n\n" + string.Join("\n", lines) + "\n\n커리어 탭에서 볼 수 있습니다.", 520f, null, 19));
        }

        // 깜짝 선물 선수마다 다른 모습 (머리색, 피부, 축구화, 등번호)
        static readonly (string name, int hair, int skin, int boots, int number)[] GiftLooks =
        {
            ("이경민", 1, 0, 5, 9), ("길동현", 2, 1, 1, 8), ("조용현", 0, 2, 2, 4), ("임경율", 3, 0, 3, 5), ("D. Raya", 1, 1, 7, 1)
        };

        static bool GiftLook(RetiredPlayer lg)
        {
            if (lg == null || lg.careerNumber < 9001) return false;
            foreach (var g in GiftLooks)
            {
                if (lg.name != g.name) continue;
                bool renamed = lg.lastTeam == "숨은 보상";
                if (renamed) lg.lastTeam = "깜짝 선물";   // 예전 이름
                if (!renamed && lg.hairColor == g.hair && lg.skinTone == g.skin && lg.bootColor == g.boots && lg.number == g.number) return false;
                lg.hairColor = g.hair; lg.skinTone = g.skin; lg.bootColor = g.boots; lg.number = g.number;
                return true;
            }
            return false;
        }

        // 예전에 받은 깜짝 선물 선수는 모두 같은 모습이었으므로, 불러올 때 한 번 고쳐 줌 (나만의 팀에 영입한 선수도)
        void FixGiftLooks()
        {
            if (current == null || current.legends == null) return;
            bool changed = false;
            foreach (var lg in current.legends) if (lg.lastTeam == "깜짝 선물" || lg.lastTeam == "숨은 보상") changed |= GiftLook(lg);
            if (changed) saves.TrySave(current, out _);
            if (club != null && club.legends != null)
            {
                bool clubChanged = false;
                foreach (var lg in club.legends) if (lg.lastTeam == "깜짝 선물" || lg.lastTeam == "숨은 보상") clubChanged |= GiftLook(lg);
                if (clubChanged) clubSaves.TrySave(club, out _);
            }
        }

        void ShowLegend(int careerNumber)
        {
            if (blocked || current == null || current.legends == null) return;
            var lg = current.legends.Find(x => x.careerNumber == careerNumber);
            if (lg == null) return;
            var record = ClubSystem.LegendRecord(current, lg);
            ui.ShowCards("은퇴한 선수", (body, font) => PopupCards.CareerRecord(body, font, record, "은퇴 · 마지막 팀 " + lg.lastTeam), ui.OpenLegends, "◀ 뒤로");   // 닫으면 은퇴한 선수 창으로
        }

        // 은퇴: 선수를 '내가 키운 선수'에 남기고 맨 처음 화면으로. 은퇴한 선수의 커리어 카드를 한 번 보여 줍니다.
        // 선수 키우기는 '육성 중인 선수 없음' 상태가 되고, 선수 키우기 시작을 누르면 새 선수를 만듭니다.
        void DoRetire()
        {
            if (blocked || current == null || !ClubSystem.CanRetire(current)) return;
            var legend = ClubSystem.Retire(current, matchSettings, settings);
            saves.TrySave(current, out _);
            training = null;
            var record = ClubSystem.LegendRecord(current, legend);
            int count = ClubSystem.LegendCount(current);
            bool canFound = ClubSystem.CanFound(current);
            ShowModeSelect();
            ui.ShowCards(legend.name + " 은퇴", (body, font) => PopupCards.RetiredCard(body, font, record, count, ClubSystem.FoundLegends, canFound, club != null));
        }

        // 새 선수 만들기 화면에서 돌아가기: 맨 처음 화면으로
        void CancelRetire()
        {
            if (!retiring || current == null) return;
            retiring = false;
            ShowModeSelect();
        }

        // 은퇴 뒤 새 선수로 다음 커리어 시작
        void StartNextCareer(PlayerData newPlayer, int hair, int skin, int boots)
        {
            retiring = false;
            if (current == null || !current.noActivePlayer) return;
            newPlayer.hairColor = Mathf.Clamp(hair, 0, PlayerLook.HairCount - 1);
            newPlayer.skinTone = Mathf.Clamp(skin, 0, PlayerLook.SkinCount - 1);
            newPlayer.bootColor = Mathf.Clamp(boots, 0, PlayerLook.BootCount - 1);
            ClubSystem.StartCareer(current, newPlayer);
            saves.TrySave(current, out _);
            offlineApplied = true;
            StartPlayer(newPlayer.playerName + " 커리어 시작.", false);
        }
    }
}
