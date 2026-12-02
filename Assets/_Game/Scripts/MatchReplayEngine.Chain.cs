using UnityEngine;
namespace MyFootballCareer
{
    // 경기 영상 엔진: 전반·경기 종료 휘슬과 굴절
    //  · 휘슬: 공이 날아가거나 재개·세트피스 직후·골문 앞 공격 중에는 끝내지 않음
    //  · 굴절: 수비 몸에 맞고 나간 공은 실제로 그 수비에게 맞은 뒤 밖으로 나감 (판정 글자에 이유도 붙음)
    public partial class MatchReplayEngine
    {
        // ---------- 전반·경기 종료 휘슬 ----------
        // 실제 심판처럼 시간이 되면 곧바로 끝냄. 다만 공이 날아가는 중, 재개(코너킥 등) 중, 세트피스 직후(두 번째 공까지),
        // 상대 골문 앞 공격 중에는 그 공격이 끝날 때까지 (경기 속 최대 8초) 기다림
        // (예전처럼 공이 가운데에서 잔잔할 때만 불면 휘슬 직전마다 선수들이 느려지는 장면이 됨)
        float setPieceT = 99f, halfWait, fullWait;
        const float BlowWaitMax = 8f;

        bool CanBlow(float waited)
        {
            if (executing || script != null) return false;
            // 공이 밖으로 나가 스로인·골킥·일반 프리킥을 기다리는 동안이면 바로 끝냄 (선수들이 멈춰 서는 걸 기다리지 않음)
            if (restart == Restart.ThrowIn || restart == Restart.GoalKick || (restart == Restart.FreeKick && !rDanger)) return true;
            if (flying && fKind == KindOut && (outKind == Restart.ThrowIn || outKind == Restart.GoalKick)) return true;   // 공이 터치라인·골라인을 넘어가는 중
            if (flying || restart != Restart.None) return false;   // 코너킥·페널티킥·골문 앞 프리킥, 날아가는 공은 끝까지
            if (waited > BlowWaitMax) return true;
            if (setPieceT < 3f) return false;
            if (carrier >= 0 && BallDepth(dots[carrier].team) > 0.72f) return false;   // 골문 앞 공격 중
            return true;
        }

        // 경기 종료 휘슬을 불어도 되는지 (화면이 90분 뒤에 확인)
        public bool FullTimeReady { get { return script == null && CanBlow(fullWait); } }

        // ---------- 굴절 ----------
        const int KindBlock = 6;   // 공이 수비 몸에 맞으러 가는 짧은 비행 (끝나면 밖으로)
        float blkTx, blkTy, blkDur, blkZ; Restart blkKind; int blkTeam; string blkNote;
        public int DeflectId; public float DeflectX, DeflectY;   // 화면: 공이 수비에 맞은 자리 (번쩍임)
        string outNote;            // 밖으로 나간 이유 (판정 글자 앞에 붙음: "굴절 · 코너킥")

        // 공이 blocker의 몸에 맞은 뒤 (tx, ty)로 나감
        void DeflectOut(int blocker, float tx, float ty, Restart next, int team, float dur, float z, string note)
        {
            var b = dots[blocker];
            float bx = b.x + (ballX - b.x) * 0.25f, by = b.y + (ballY - b.y) * 0.25f;   // 수비의 발 앞
            // 맞고 나가는 공은 원래 가던 방향과 확실히 다르게 꺾여 (천천히 떠서) 나감
            blkTx = tx; blkTy = ty; blkKind = next; blkTeam = team; blkDur = Mathf.Max(dur, 0.6f); blkZ = Mathf.Max(z, 1.4f); blkNote = note;
            float d = Mathf.Sqrt((bx - ballX) * (bx - ballX) + (by - ballY) * (by - ballY));
            if (carrier >= 0) lastPoss = dots[carrier].team;
            StartFlight(bx, by, Mathf.Max(0.16f, d / 16f), KindBlock, -1, 0.25f);
        }

        // 공 가까이에 있는 상대 필드 선수
        int NearestOpponent(int team, float x, float y, out float dist)
        {
            int best = -1; dist = float.MaxValue;
            for (int s = 1; s <= 10; s++)
            {
                int i = Idx(1 - team, s);
                float d = DistTo(dots[i], x, y);
                if (d < dist) { dist = d; best = i; }
            }
            return best;
        }

        static string WithNote(string note, string call) { return string.IsNullOrEmpty(note) ? call : note + " · " + call; }
    }
}
