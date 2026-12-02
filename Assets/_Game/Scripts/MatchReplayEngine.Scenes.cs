using System;
using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 경기 영상 엔진: 골 세리머니 (골 뒤 득점자와 동료가 모여 기뻐한 뒤 킥오프)
    public partial class MatchReplayEngine
    {
        // 골 뒤: 세리머니 시간이 지나면 실점한 팀의 킥오프
        void UpdateScript(float dt)
        {
            phaseT += dt;
            if (phase == Phase.After && phaseT > CelebrateTime)
            {
                Kickoff(1 - scriptTeam);
                goalKickoff = true;
                script = null; phase = Phase.None;
            }
        }

        // 골 순간: 세리머니할 자리와 모여들 동료를 정합니다.
        void StartCelebration()
        {
            celebMates.Clear(); celebScorer = -1;
            if (script == null || script.scorerSlot < 0) return;
            celebScorer = Idx(scriptTeam, script.scorerSlot);
            var s = dots[celebScorer];
            // 가끔(약 1/3)은 득점자 혼자 가까운 쪽 터치라인 너머 관중석으로 달려가 세리머니
            CelebrateSolo = rng.NextDouble() < 0.35;
            if (CelebrateSolo)
            {
                float sx = s.x < W / 2f ? 0.6f : W - 0.6f;
                float ddx = sx - s.x, ddy = DepthY(scriptTeam, 0.78f) - s.y, dl = Mathf.Sqrt(ddx * ddx + ddy * ddy), go = Mathf.Min(dl, 20f);
                celebX = dl > 0.01f ? s.x + ddx / dl * go : s.x; celebY = dl > 0.01f ? s.y + ddy / dl * go : s.y;
                return;   // 동료는 모이지 않고 자기 자리로
            }
            // 득점자는 가까운 쪽 코너 깃발 방향으로 달려 나감 (상자 옆 측면)
            float cx = s.x < W / 2f ? Rand(6f, 11f) : W - Rand(6f, 11f), cy = DepthY(scriptTeam, Rand(0.84f, 0.9f));
            float dx = cx - s.x, dy = cy - s.y, len = Mathf.Sqrt(dx * dx + dy * dy), run = Mathf.Min(len, 9f);   // 너무 멀리 가지 않게 (동료가 따라올 수 있게)
            celebX = len > 0.01f ? s.x + dx / len * run : s.x; celebY = len > 0.01f ? s.y + dy / len * run : s.y;
            // 득점자에게 가까운 필드 동료 5명 (도움 선수는 꼭 포함)이 달려와 모임
            var near = new List<int>();
            for (int k = 1; k <= 10; k++) { int i = Idx(scriptTeam, k); if (i != celebScorer) near.Add(i); }
            near.Sort((a, b) => DistTo(dots[a], s.x, s.y).CompareTo(DistTo(dots[b], s.x, s.y)));
            if (script.assisterSlot > 0) { int a = Idx(scriptTeam, script.assisterSlot); near.Remove(a); near.Insert(0, a); }
            for (int k = 0; k < near.Count && celebMates.Count < 5; k++)
                if (celebMates.Count < 2 || DistTo(dots[near[k]], s.x, s.y) < 32f) celebMates.Add(near[k]);   // 너무 먼 동료는 제자리로
        }

        // 세리머니 동안의 움직임: 득점자는 코너 쪽으로 뛰어가 멈추고, 동료들은 그 둘레로 모여 듦.
        // 나머지 동료는 천천히 자기 진영으로, 실점한 팀은 고개를 숙이고 자기 진영으로 걸어 돌아감.
        void CelebrationTargets()
        {
            if (celebScorer < 0) return;
            var s = dots[celebScorer];
            s.tx = celebX; s.ty = celebY; s.maxSpeed = CelebrateSolo ? 8.5f : phaseT < 1.4f ? 7.5f : 1.5f;   // 혼자일 때는 관중석까지 전력 질주
            float hx = s.x, hy = s.y;   // 모이는 곳: 득점자 자리
            for (int k = 0; k < celebMates.Count; k++)
            {
                var m = dots[celebMates[k]];
                float ang = (k + 0.5f) / celebMates.Count * Mathf.PI * 2f + phaseT * 0.6f;   // 득점자 둘레를 천천히 돌며 껴안음
                float r = phaseT < 0.9f ? 4f : 1.6f;
                m.tx = Mathf.Clamp(hx + Mathf.Cos(ang) * r, 1f, W - 1f); m.ty = Mathf.Clamp(hy + Mathf.Sin(ang) * r, 1f, L - 1f);
                m.maxSpeed = 8.5f;
            }
            for (int t = 0; t < 2; t++)
                for (int k = 0; k < 11; k++)
                {
                    int i = Idx(t, k);
                    if (i == celebScorer || celebMates.Contains(i)) continue;
                    var d = dots[i];
                    if (k == 0) { d.tx = W / 2f; d.ty = DepthY(t, 0.03f); d.maxSpeed = 1.5f; continue; }   // 골키퍼는 골문 앞
                    // 자기 진영 안쪽(킥오프 자리 쪽)으로 천천히
                    d.tx = d.x + (d.def.x * (t == 0 ? 1f : -1f) + (t == 0 ? 0f : W) - d.x) * 0.3f;
                    d.ty = DepthY(t, Mathf.Min(Dp(t, d.y), 0.45f));
                    d.maxSpeed = t == scriptTeam ? 3f : 2.2f;   // 실점한 팀은 더 느리게 걸음
                }
        }

        void ApplyScriptTargets()
        {
            if (phase == Phase.After) CelebrationTargets();
        }
    }
}
