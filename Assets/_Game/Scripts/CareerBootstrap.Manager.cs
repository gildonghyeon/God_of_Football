using UnityEngine;
namespace MyFootballCareer
{
    // 감독 룸: 시즌 끝 연봉협상(마쳐야 이적·다음 시즌), 시즌 중 포지션 면담
    public partial class CareerBootstrap
    {
        // 시즌 화면을 새로 그릴 때 함께 (감독의 면담 요청도 여기서 정함)
        void RefreshManagerUI()
        {
            if (current == null || current.player == null || current.noActivePlayer) { ui.SetManagerRoom(null); return; }
            if (ManagerRoom.EnsureConsult(current, matchSettings, settings))
            {
                saves.TrySave(current, out _);
                ui.SetStatus("감독이 면담을 요청했습니다. 감독 룸에 입장해 확인하세요.");
            }
            if (ManagerRoom.EnsureOffer(current, matchSettings, settings)) saves.TrySave(current, out _);   // 시즌이 끝나면 감독 제시액을 한 번 정해 둠
            ui.SetManagerRoom(ManagerRoom.View(current, matchSettings, settings));
        }

        // 연봉협상을 아직 안 했으면 감독 룸으로 보내고 true
        bool NeedTalkFirst()
        {
            if (!ManagerRoom.NeedsNegotiation(current)) return false;
            ui.SetStatus("먼저 감독 룸에서 연봉협상을 마치세요.");
            ui.OpenManagerRoom();
            return true;
        }

        // 연봉협상: 고른 요구를 한 번 더 묻고, 결과를 보여 줌
        void WageAsk(int ask)
        {
            if (blocked || current == null || !ManagerRoom.NeedsNegotiation(current)) return;
            ask = Mathf.Clamp(ask, 0, 2);
            int offer = ManagerRoom.BaseOffer(current, matchSettings, settings);
            int wage = ManagerRoom.AskWage(offer, ask), chance = Mathf.RoundToInt(ManagerRoom.AskChance(current, ask) * 100f);
            int fail = ManagerRoom.FailWage(offer), oldWage = current.weeklyWage;
            ui.ShowCardsConfirm(ask == 0 ? "이 주급에 서명할까요?" : "이렇게 요구할까요?",
                (body, font) => PopupCards.WageAskConfirm(body, font, ask, offer, wage, chance, fail, oldWage),
                ask == 0 ? "서명하기" : "요구하기", () =>
            {
                if (!ManagerRoom.Negotiate(current, matchSettings, settings, ask)) return;
                saves.TrySave(current, out string message);
                CloudSoon();
                RefreshSeasonUI();
                ui.SetStatus("연봉협상 완료. " + message);
                bool won = current.wageTalkWon; int result = current.wageTalkWage;
                ui.ShowCards("연봉협상 결과", (body, font) => PopupCards.WageResult(body, font, ask > 0, won, oldWage, result));
            }, ui.OpenManagerRoom);   // 뒤로: 감독 룸으로 돌아가 다시 고름
        }

        // 포지션 면담에 답함: 받아들이든 거절하든 한 번 더 묻고, '◀ 뒤로'면 감독 룸으로 돌아감
        void ConsultAnswer(bool accept)
        {
            if (blocked || current == null || !ManagerRoom.ConsultPending(current)) return;
            var main = current.player.position; var target = (Position)current.consultPosition;
            if (!accept)
            {
                ui.ShowCardsConfirm(Ko.Pos(main) + "로 남을까요?", (body, font) => PopupCards.ConsultDecline(body, font, Ko.Pos(main), Ko.Pos(target)),
                    "거절하기", () =>
                {
                    if (!ManagerRoom.Answer(current, false)) return;
                    saves.TrySave(current, out string m);
                    RefreshSeasonUI();
                    ui.SetStatus("감독의 제안을 거절했습니다. 이번 시즌도 " + Ko.Pos(main) + "로 뜁니다. " + m);
                }, ui.OpenManagerRoom);
                return;
            }
            var v = ManagerRoom.View(current, matchSettings, settings);
            ui.ShowCardsConfirm(Ko.Pos(target) + "로 뛸까요?",
                (body, font) => PopupCards.ConsultConfirm(body, font, Ko.Pos(main), Ko.Pos(target), v.ratingNow, v.ratingThere, v.startNow, v.startThere),
                "받아들이기", () =>
            {
                if (!ManagerRoom.Answer(current, true)) return;
                saves.TrySave(current, out string message);
                RefreshSeasonUI();
                ui.SetStatus("이번 시즌 남은 경기는 " + Ko.Pos(target) + "로 뜁니다. " + message);
            }, ui.OpenManagerRoom);
        }
    }
}
