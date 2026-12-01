using System;
using System.Diagnostics;
namespace MyFootballCareer
{
    // 보상에 쓰는 시계. 기기 시계를 돌려 보상을 여러 번 받지 못하게 합니다.
    //  · 게임을 켜 둔 동안: 시작할 때의 시각에 실제로 흐른 시간을 더함 (게임 중에 기기 시계를 바꿔도 소용없음)
    //  · 저장에 '지금까지 본 가장 늦은 시각'(clockMark)을 남김. 기기 시계가 그보다 과거면 게임 속 시간은 그 시각에 멈춤
    //    → 시계를 앞으로 돌려 보상을 받은 뒤 되돌리면, 실제 시간이 따라잡을 때까지 시간 보상이 쌓이지 않음
    //  · 시계가 잘못돼 있던 사람이 영영 멈추지 않도록, 멈춘 채로 오프라인 보상 상한만큼(최소 1시간) 플레이하면 지금 시각으로 다시 맞춤
    public static class GameClock
    {
        static long baseTicks;
        static Stopwatch watch;
        static long BehindTolerance { get { return TimeSpan.TicksPerMinute; } }

        // 시험용: 기기 시계 대신 쓸 시각 (평소 null)
        public static Func<long> TestNow;

        static long DeviceTicks() { return TestNow != null ? TestNow() : DateTime.UtcNow.Ticks; }

        // 게임을 켰을 때와 백그라운드에서 돌아왔을 때 기기 시계에 맞춤
        public static void Sync() { baseTicks = DeviceTicks(); watch = Stopwatch.StartNew(); }

        static long Raw()
        {
            if (TestNow != null) return TestNow();
            if (watch == null) Sync();
            return baseTicks + watch.Elapsed.Ticks;
        }

        // 보상 계산에 쓰는 시각: 절대 과거로 가지 않음
        public static long Now(SaveData save)
        {
            long t = Raw();
            return save != null && save.clockMark > t ? save.clockMark : t;
        }

        // 기기 시계가 기록보다 1분 넘게 과거인지
        public static bool Behind(SaveData save) { return save != null && save.clockMark - Raw() > BehindTolerance; }

        // 저장할 때: 본 시각을 남김
        public static void Mark(SaveData save)
        {
            long now = Now(save);
            save.clockMark = now;
            save.lastSeenUtcTicks = now;
        }

        // 매 프레임: 시계가 과거인 채로 충분히 플레이했으면 지금 시각으로 다시 맞춤. 맞췄으면 true
        public static bool Tick(SaveData save, float seconds, float capHours)
        {
            if (save == null) return false;
            if (!Behind(save)) { save.clockBehindSeconds = 0f; return false; }
            save.clockBehindSeconds += Math.Max(0f, Math.Min(1f, seconds));
            if (save.clockBehindSeconds < Math.Max(1f, capHours) * 3600f) return false;
            long now = Raw();
            save.clockBehindSeconds = 0f;
            save.clockMark = now;
            save.lastSeenUtcTicks = now;
            if (save.lastFriendlyTicks > now) save.lastFriendlyTicks = now;
            string today = DailySystem.Today(now);   // 미래 날짜로 받은 보상은 오늘 받은 것으로
            if (string.CompareOrdinal(save.dailyDate, today) > 0) save.dailyDate = today;
            if (string.CompareOrdinal(save.attendanceLastDate, today) > 0) save.attendanceLastDate = today;
            return true;
        }
    }
}
