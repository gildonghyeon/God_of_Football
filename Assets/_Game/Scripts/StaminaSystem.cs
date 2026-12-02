using System;
using UnityEngine;
namespace MyFootballCareer
{
    // 경기 체력: 선수 키우기의 시즌 경기는 체력 1을 씁니다. 체력은 정해진 시간마다 1씩 차고, 게임을 꺼 둬도 찹니다.
    // 시간은 GameClock(되돌릴 수 없는 시계)을 쓰므로 기기 시계를 돌려 채울 수 없습니다.
    // 저장에는 '쓴 체력'(0이면 가득)과 '회복을 센 기준 시각'만 둡니다. 예전 저장은 0이라 가득 찬 채로 시작합니다.
    public static class StaminaSystem
    {
        public static int Max(TrainingSettings t) { return Mathf.Max(1, t.matchStaminaMax); }
        static long Period(TrainingSettings t) { return (long)(Mathf.Max(1f, t.matchStaminaMinutes) * TimeSpan.TicksPerMinute); }

        // 지난 시간만큼 회복을 반영
        public static void Settle(SaveData s, TrainingSettings t, long now)
        {
            int max = Max(t);
            s.staminaUsed = Mathf.Clamp(s.staminaUsed, 0, max);
            if (s.staminaUsed == 0 || s.staminaTicks <= 0 || s.staminaTicks > now) { s.staminaTicks = now; return; }   // 가득 찼거나, 시계가 다시 맞춰졌으면 지금부터
            long period = Period(t);
            long steps = (now - s.staminaTicks) / period;
            int back = (int)Math.Min(steps, s.staminaUsed);
            s.staminaUsed -= back;
            s.staminaTicks = s.staminaUsed == 0 ? now : s.staminaTicks + back * period;
        }

        public static int Current(SaveData s, TrainingSettings t, long now) { Settle(s, t, now); return Max(t) - s.staminaUsed; }

        // 체력 1을 씀. 없으면 false
        public static bool Use(SaveData s, TrainingSettings t, long now)
        {
            Settle(s, t, now);
            if (s.staminaUsed >= Max(t)) return false;
            if (s.staminaUsed == 0) s.staminaTicks = now;   // 가득 찬 동안은 회복 시간이 흐르지 않음
            s.staminaUsed++;
            return true;
        }

        // 다음 체력이 찰 때까지 남은 초 (가득이면 0)
        public static float NextIn(SaveData s, TrainingSettings t, long now)
        {
            Settle(s, t, now);
            if (s.staminaUsed == 0) return 0f;
            return Mathf.Max(0f, (Period(t) - (now - s.staminaTicks)) / (float)TimeSpan.TicksPerSecond);
        }

        // 가득 찰 때까지 남은 초
        public static float FullIn(SaveData s, TrainingSettings t, long now)
        {
            float next = NextIn(s, t, now);
            return s.staminaUsed == 0 ? 0f : next + (s.staminaUsed - 1) * Period(t) / (float)TimeSpan.TicksPerSecond;
        }
    }
}
