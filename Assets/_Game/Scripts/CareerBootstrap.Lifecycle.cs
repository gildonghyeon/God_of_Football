using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 매 프레임 갱신, 저장, 앱 일시정지·종료
    public partial class CareerBootstrap
    {
        // 메모리 변조를 발견하면: 저장하지 않고 마지막 저장을 다시 읽음 (경기 영상 중이면 끝난 뒤에)
        bool HandleTamper()
        {
            if (!GuardState.Tripped) return false;
            if (saves == null || ui == null || ui.IsMatchPlaying) return true;
            current = null; training = null; club = null; retiring = false; inClub = false; inMenu = false;
            GuardState.Clear();
            LoadClub();
            LoadAndShow("비정상적인 값 변경이 감지되어 마지막 저장으로 되돌렸습니다.");
            return true;
        }

        void Update()
        {
            if (HandleTamper()) return;
            TickCloud();
            if (blocked || training == null || current == null || retiring || inClub || inMenu) return;   // 은퇴 후 새 선수 만들기·나만의 팀 화면에서는 멈춤

            if (Application.isFocused && !ui.IsMatchPlaying) training.Tick(Time.unscaledDeltaTime);   // 경기 영상 중에는 훈련 중지

            if (GameClock.Tick(current, Time.unscaledDeltaTime, trainingSettings.offlineCapHours)) saves.TrySave(current, out _);   // 잘못돼 있던 시계를 다시 맞춤

            autoSaveTimer += Time.unscaledDeltaTime;
            if (autoSaveTimer >= 30f) { autoSaveTimer = 0f; timedSave = true; saves.TrySave(current, out _); timedSave = false; }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 0.2f) { refreshTimer = 0f; ui.RefreshTraining(current.player, training); RefreshRebirthUI(); RefreshFriendlyUI(); RefreshStaminaUI(); RefreshDailyUI(); }
        }

        void Save()
        {
            if (blocked || current == null || saves == null) return;
            saves.TrySave(current, out string message);
            if (ui != null) ui.SetStatus(message);
        }

        void QuietSave()
        {
            if (blocked || current == null || saves == null) return;
            if (inMenu || inClub) return;   // 선수 키우기 밖에서는 저장하지 않음 (저장하면 오프라인 보상 기준 시각이 바뀜. 나갈 때 이미 저장함)
            saves.TrySave(current, out _);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { QuietSave(); CloudSoon(); if (cloud != null) cloud.Tick(0f); return; }   // 앱을 내릴 때: 시간이 되면 올림 (끝나지 못하면 돌아왔을 때)
            GameClock.Sync();
            CloudSoon();
            ApplyOfflineOnResume();
        }
        void OnApplicationFocus(bool focus) { if (!focus) QuietSave(); }
        void OnApplicationQuit() { QuietSave(); }
        void OnDestroy()
        {
            CloseCloud();
            if (temporarySettings && settings != null) Destroy(settings);
            if (temporaryTraining && trainingSettings != null) Destroy(trainingSettings);
            if ((temporaryMatch || clonedMatch) && matchSettings != null) Destroy(matchSettings);
            if (temporaryRebirth && rebirthSettings != null) Destroy(rebirthSettings);
        }
    }
}
