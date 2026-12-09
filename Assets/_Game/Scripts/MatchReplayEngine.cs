using System;
using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    public partial class MatchReplayEngine
    {
        public const float W = 68f, L = 105f;

        // 두 팀의 전술: 포메이션 자리, 스타일 값, 킥오프하는 선수 자리
        readonly SlotDef[][] lay = new SlotDef[2][];
        readonly StyleParams[] sp = new StyleParams[2];
        readonly int[] kickSlot = new int[2];
        readonly float[] counterT = new float[2];   // 공을 뺏은 뒤 빠른 역습 중이면 남은 시간
        int lastOwner = -1;                         // 마지막으로 공을 가졌던 팀 (역습 시작 판정)
        int finalPasses;                            // 공격 진영(상대 골문 앞)에서 이어진 패스 수. 많을수록 슈팅·돌파를 고름

        // 경기가 멈췄다가 다시 시작하는 장면 (킥오프, 스로인, 골킥, 코너킥, 프리킥, 페널티킥)
        public enum Restart { None, Kickoff, ThrowIn, GoalKick, Corner, FreeKick, Penalty }
        Restart restart;                            // 지금 준비 중인 재개
        int rTeam, rTaker;                          // 재개하는 팀과 차는(던지는) 선수
        float rX, rY, rT;                           // 공을 놓는 자리, 남은 준비 시간
        // 재개 단계: 0 멈춤(나간 공이 굴러가다 멈추고 선수들도 멈춤) → 1 공을 재개 자리로 가져옴 → 2 준비(자리 잡기) 뒤 재개
        int rStage = 2;
        float rDeadT, rollVX, rollVY;               // 멈춤 단계 남은 시간, 나간 공이 굴러가는 속도
        const float FetchSpeed = 11f;               // 공을 재개 자리로 가져오는 속도 (m/s)
        const float CornerSpeed = 21f;              // 코너킥 크로스가 나는 속도 (m/s)
        bool rDanger, executing;                    // 골문을 직접 노릴 수 있는 프리킥인가 / 재개 킥 중
        readonly bool[] rUse = new bool[22];        // 재개 때 정해진 자리로 가는 선수
        readonly float[] rSx = new float[22], rSy = new float[22];
        Restart outKind; int outTeam;               // 공이 밖으로 나가는 중이면 이어질 재개
        bool fLong;                                 // 높이 차 올린 긴 공 (경합이 많아 자주 뺏김)
        bool halfDone;                              // 후반 킥오프를 했는가
        public string CallText = ""; public int CallId;     // 화면에 잠깐 띄울 판정 (스로인, 코너킥…). 새 판정마다 CallId가 늘어남
        public int CallTeam = -1;                           // 그 판정으로 공을 가진 팀 (0 우리, 1 상대, -1 없음)
        public bool CallFoul;                               // 파울 판정인지 (휘슬)
        // 공이 밖으로 나가거나 재개(스로인·골킥·코너킥·프리킥·페널티킥)를 준비하는 동안: 화면에서 느리게 보여 줍니다. 킥오프는 제외
        // 골 뒤 킥오프 자리로 돌아가는 동안도 천천히 (세리머니와 이어지게)
        public bool RestartFocus { get { return (restart != Restart.None && (restart != Restart.Kickoff || goalKickoff)) || (flying && fKind == KindOut); } }
        bool goalKickoff;   // 지금 킥오프가 골 뒤의 킥오프인가
        bool focusFlight;                                   // 코너킥 크로스·프리킥 슈팅이 날아가는 중
        // 코너킥·페널티킥·골문 앞 프리킥은 화면에서 천천히 보여 줍니다.
        public bool SetPieceFocus { get { return restart == Restart.Corner || restart == Restart.Penalty || (restart == Restart.FreeKick && rDanger) || (flying && focusFlight); } }
        public Action<ReplayEvent> SetPieceCalled;          // 페널티킥이 선언됨 (화면 카드)
        // 후반전: 두 팀이 진영을 바꿉니다. 엔진 좌표는 그대로 두고 화면이 경기장을 180도 돌려 그립니다.
        public bool SecondHalf { get; private set; }
        public Action HalfTime;                             // 전반이 끝나고 후반 킥오프 준비를 시작함
        public readonly int[] RestartCount = new int[7];    // 재개 종류별 횟수 (확인용)
        public int OffsideCount;                            // 오프사이드 판정 수 (확인용)
        // 오프사이드: 패스 순간 받는 선수가 오프사이드 자리였으면, 공이 도착할 때 판정 → 상대 프리킥
        bool offsidePass, offsideCall;
        float offX, offY;
        // 공을 잃은 팀의 전환 시간: 압박 팀은 바로 되찾으러(게겐프레싱), 나머지는 빠르게 복귀
        readonly float[] lossT = new float[2];
        int prevPoss = -1;
        // 경기마다 2~3번 오프사이드 장면(조건이 맞을 때만 일어나 실제로는 경기당 1번 안팎): 라인 위의 공격수가 너무 일찍 뛰고, 라인을 넘은 뒤 침투 패스가 나옴 → 오프사이드
        // (오프사이드는 경기 기록에 남지 않으므로 저장된 결과와 상관없이 영상에서만 정함)
        readonly List<float> offsideMoments = new List<float>();
        int stagedRunner = -1;

        enum Phase { None, After }   // After: 골 뒤 세리머니
        const int KindPass = 0, KindGoal = 1, KindSaved = 2, KindWide = 3, KindOut = 4;
        const int KindLoose = 5;        // 빼앗긴 공이 가로챈 선수 쪽으로 굴러감 (끝나면 그 선수의 공)
        const float BallRoll = 16f;     // 공 주인이 바뀌면 공이 새 주인 발밑으로 이 속도(m/s)로 굴러감 (순간이동하지 않게)
        const float KeeperDive = 8.5f;  // 슈팅이 날아올 때 골키퍼가 몸을 날리는 속도
        float gkHoldT;                  // 공을 잡은 골키퍼가 안고 앞으로 나오는 남은 시간
        // 골 세리머니: 득점자가 코너 쪽으로 달려 나가고, 가까운 동료들이 모여 함께 기뻐한 뒤 킥오프
        public const float CelebrateTime = 4f;
        int celebScorer = -1;
        public bool CelebrateSolo;      // 이번 세리머니는 득점자 혼자 관중석 쪽으로 (확인용으로 공개)
        float celebX, celebY;
        readonly List<int> celebMates = new List<int>();
        public bool Celebrating { get { return phase == Phase.After && script != null; } }

        public readonly ReplayDot[] dots = new ReplayDot[22];
        public float ballX = W / 2f, ballY = L / 2f, ballZ;
        public int youSlot = -1;
        public Action<ReplayEvent> GoalScored, ShotResolved, TackleWon, ShotTaken;   // TackleWon: 내 수비 (태클·가로채기·블록·걷어내기)
        public Action<bool> YouPassed;   // 내 선수가 패스함 (true면 동료가 받음)
        bool pendingYouPass, youPassFlight;
        // 팀 기록 (나만의 팀 경기 화면): 슈팅(팀, 결과 KindGoal/KindSaved/KindWide), 패스(팀, 성공), 태클(팀, 성공)
        public Action<int, bool> TeamPassed, TeamTackled;
        public Action<int, bool> TeamShot;   // (팀, 골문으로 간 슛인지)
        public Action<int> KeeperSaved;      // 이 팀 골키퍼가 막음
        int pendingPassTeam = -1, passFlightTeam = -1, pendingPasser = -1, passFlightFrom = -1;
        // 선수 22명의 경기 기록 (자리 순서: 0~10 우리 팀, 11~21 상대). 경기 결과의 팀 기록·MVP에 씀
        public readonly int[] PGoals = new int[22], PAssists = new int[22], PShotsOn = new int[22], PShotsOff = new int[22],
                              PPassAtt = new int[22], PPassComp = new int[22], PTackleAtt = new int[22], PTackleWon = new int[22], PSaves = new int[22];
        void Tackled(int idx, bool won, int kind = DefTackle)
        {
            PTackleAtt[idx]++; if (won) PTackleWon[idx]++;
            if (won) DefAction(idx, kind);   // 내 수비를 화면에 알림
            if (TeamTackled != null) TeamTackled(dots[idx].team, won);
        }
        // 오프사이드 판정 때 화면에 보여 줄 선: 패스 순간의 오프사이드 라인(엔진 y)과 그때 받는 선수 자리
        public float OffsideLineY, OffsideX, OffsideY; public int OffsideShown;
        public float OffsideDefX = -1f, OffsideDefY;   // 패스 순간 라인을 만든 수비의 자리 (없으면 x가 -1)
        float offDefX = -1f, offDefY, offAhead;
        readonly float[] offSnapX = new float[22], offSnapY = new float[22]; float offSnapBX, offSnapBY;
        public readonly float[] OffsideSnapX = new float[22], OffsideSnapY = new float[22]; public float OffsideSnapBX, OffsideSnapBY, OffsideAhead; public int OffsideTeam;   // 판정된 오프사이드의 패스 순간 장면
        float offLine; int offTeam;
        Restart execKind;   // 지금 차고 있는 재개 종류 (프리킥 패스는 오프사이드가 있음)
        public ReplayStats stats = new ReplayStats();
        // 선수 22명의 능력치 (0~1, 자리 순서: 0~10 우리 팀, 11~21 상대). 슈팅은 유효 슈팅·슛 속도, 패스는 정확도, 드리블은 공 지키기, 수비는 태클
        public readonly float[] SkillShoot = new float[22], SkillPass = new float[22], SkillDribble = new float[22], SkillDefend = new float[22];
        // 한 팀의 능력치를 넣음: attrs[자리] = 세부 능력치 6개 (슈팅, 패스, 드리블, 수비, 체력, GK 능력), cap = 능력치 최대값
        public void SetSkills(int team, float[][] attrs, float cap)
        {
            if (attrs == null || cap <= 0f) return;
            for (int s = 0; s < 11 && s < attrs.Length; s++)
            {
                var a = attrs[s]; if (a == null || a.Length < 4) continue;
                int i = Idx(team, s);
                SkillShoot[i] = Mathf.Clamp01(a[0] / cap); SkillPass[i] = Mathf.Clamp01(a[1] / cap);
                SkillDribble[i] = Mathf.Clamp01(a[2] / cap); SkillDefend[i] = Mathf.Clamp01(a[3] / cap);
                if (a.Length >= 5) SkillStamina[i] = Mathf.Clamp01(a[4] / cap);
                if (a.Length >= 6) SkillKeep[i] = Mathf.Clamp01(a[5] / cap);
                Style[i] = (int)SquadSystem.StyleOf(dots[i].def.role, a);   // 선수 정보에 보이는 것과 같은 플레이 유형
            }
        }

        // ---------- 플레이 유형 ----------
        // 선수마다 플레이 유형(-1이면 없음). 능력치를 조금 올려 주고, 판단과 움직임도 조금 바꿈:
        //  피니셔: 슈팅↑, 슈팅 자리에서 더 과감하게 슛 / 플레이메이커: 패스↑, 침투 패스를 더 자주
        //  드리블러: 드리블↑, 1대1 돌파 시도 더 자주 / 볼 위너·스토퍼: 수비↑ / 압박형 공격수: 수비·체력↑, 수비 때 더 높이서 압박
        //  박스 투 박스: 체력↑, 공격 때 상자 앞까지 더 올라가고 더 자주 침투 / 빌드업 수비수: 패스↑
        //  공격형 풀백: 체력·드리블↑, 더 높이·더 자주 오버래핑 / 샷 스토퍼: GK 능력↑ / 스위퍼 키퍼: 패스↑, 골문 앞으로 더 나와 섬
        public readonly int[] Style = new int[22];
        const float StyleSkill = 0.04f;

        bool Is(int i, Trait t) { return i >= 0 && i < 22 && Style[i] == (int)t; }

        public void ApplyStyles()
        {
            for (int i = 0; i < 22; i++)
            {
                if (Style[i] < 0) continue;
                switch ((Trait)Style[i])
                {
                    case Trait.Finisher: Up(SkillShoot, i, 1f); break;
                    case Trait.Playmaker: case Trait.BallPlaying: case Trait.SweeperKeeper: Up(SkillPass, i, 1f); break;
                    case Trait.Dribbler: Up(SkillDribble, i, 1f); break;
                    case Trait.BallWinner: case Trait.Stopper: Up(SkillDefend, i, 1f); break;
                    case Trait.Pressing: Up(SkillDefend, i, .5f); Up(SkillStamina, i, .5f); break;
                    case Trait.BoxToBox: Up(SkillStamina, i, 1f); break;
                    case Trait.Overlapping: Up(SkillStamina, i, .5f); Up(SkillDribble, i, .5f); break;
                    case Trait.ShotStopper: Up(SkillKeep, i, 1f); break;
                }
            }
            int y = YouIdx;   // 내 선수는 따로 쓰는 값(stats)에도 같은 만큼
            if (y < 0 || stats == null || Style[y] < 0) return;
            switch ((Trait)Style[y])
            {
                case Trait.Finisher: stats.shootN = Mathf.Clamp01(stats.shootN + StyleSkill); break;
                case Trait.Playmaker: case Trait.BallPlaying: case Trait.SweeperKeeper: stats.passAccuracy = Mathf.Min(0.98f, stats.passAccuracy + StyleSkill * 0.75f); break;
                case Trait.Dribbler: stats.dribbleN = Mathf.Clamp01(stats.dribbleN + StyleSkill); break;
                case Trait.Pressing: stats.staminaN = Mathf.Clamp01(stats.staminaN + StyleSkill * .5f); break;
                case Trait.BoxToBox: stats.staminaN = Mathf.Clamp01(stats.staminaN + StyleSkill); break;
                case Trait.Overlapping: stats.staminaN = Mathf.Clamp01(stats.staminaN + StyleSkill * .5f); stats.dribbleN = Mathf.Clamp01(stats.dribbleN + StyleSkill * .5f); break;
                case Trait.ShotStopper: stats.keepN = Mathf.Clamp01(stats.keepN + StyleSkill); break;
            }
        }

        static void Up(float[] a, int i, float share) { a[i] = Mathf.Clamp01(a[i] + StyleSkill * share); }
        float ShootN(int i) { return i == YouIdx ? stats.shootN : SkillShoot[i]; }
        float PassN(int i) { return i == YouIdx ? stats.passAccuracy : SkillPass[i]; }
        float DribbleN(int i) { return i == YouIdx ? stats.dribbleN : SkillDribble[i]; }

        readonly System.Random rng;
        ReplayEvent script;   // 골 세리머니 중인 골 (없으면 null)
        Phase phase = Phase.None;
        float phaseT, decideT = 1f, time, boost, clockNow;
        bool badPass;   // 내 선수의 패스가 빗나가는 중
        int carrier = -1, lastPoss, scriptTeam;
        float shotSide, shotGx;

        // 공이 날아가는 중일 때
        bool flying;
        float fFx, fFy, fTx, fTy, fT, fDur, fZ;
        int fKind, fRecv;

        int YouIdx { get { return youSlot >= 0 ? Idx(0, youSlot) : -1; } }

        public MatchReplayEngine(int youSlot, System.Random rng, TeamTactic ours, TeamTactic theirs)
        {
            this.rng = rng; this.youSlot = youSlot;
            for (int i = 0; i < 22; i++) { SkillShoot[i] = SkillPass[i] = SkillDribble[i] = SkillDefend[i] = SkillKeep[i] = SkillStamina[i] = 0.5f; Style[i] = -1; }   // 능력치를 모르면 보통, 플레이 유형 없음
            int offsides = rng.NextDouble() < 0.5 ? 2 : 3;
            for (int k = 0; k < offsides; k++) offsideMoments.Add(Rand(5f, 80f));
            offsideMoments.Sort();
            var tactics = new[] { ours ?? new TeamTactic(), theirs ?? new TeamTactic() };
            for (int t = 0; t < 2; t++)
            {
                lay[t] = TacticSystem.Layout(tactics[t].formation);
                sp[t] = StyleParams.For(tactics[t].style);
                kickSlot[t] = 10;
                for (int s = 10; s >= 1; s--) if (lay[t][s].kind == SlotKind.ST) kickSlot[t] = s;
            }
            for (int t = 0; t < 2; t++)
                for (int s = 0; s < 11; s++)
                    dots[t * 11 + s] = new ReplayDot
                    {
                        team = t, slot = s, def = lay[t][s],
                        ox = s == 0 ? 0f : Rand(-3f, 3f), oy = s == 0 ? 0f : Rand(-0.025f, 0.025f), noise = Rand(0f, 100f)
                    };
            lastPoss = 0; boost = 2f;
            foreach (var d in dots) { FormationTarget(d, 0f); d.x = d.tx; d.y = d.ty; }
            // 경기 시작: 두 팀이 중앙선 기준 자기 진영의 킥오프 자리에 선 채로 시작합니다.
            StartRestart(Restart.Kickoff, 0, W / 2f, L / 2f);
            rStage = 2; ballX = rX; ballY = rY;
            RestartTargets();
            foreach (var d in dots) { d.x = d.tx; d.y = d.ty; d.ax = d.tx; d.ay = d.ty; }
        }

        static int Idx(int team, int slot) { return team * 11 + slot; }
        static float DepthY(int team, float depth) { return team == 0 ? L * (1f - depth) : L * depth; }
        float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        float BallDepth(int team) { return team == 0 ? 1f - ballY / L : ballY / L; }
        public float OurBallDepth { get { return BallDepth(0); } }   // 공이 우리 팀 기준 어디쯤인지 (0 우리 골라인 ~ 1 상대 골라인)

        // ---------- 한 걸음 ----------
        // dt: 경기 속의 초, clockMinute: 화면에 보이는 시계(분)
        public void Step(float dt, float clockMinute)
        {
            time += dt;
            clockNow = clockMinute;
            ReadyAverages();
            if (CoastStep(dt)) return;
            if (beatenT > 0f) { beatenT -= dt; if (beatenT <= 0f) beaten = -1; }   // 휘슬 뒤 선수들이 서서히 멈추는 중
            if (carrier >= 0 && carrier != assistTo) assistTo = -1;   // 패스를 받은 선수가 공을 잃으면 도움이 아님
            setPieceT += dt;
            if (!halfDone && clockMinute >= 45f) halfWait += dt;
            if (clockMinute >= 90f) fullWait += dt;
            boost = Mathf.Max(0f, boost - dt);
            counterT[0] = Mathf.Max(0f, counterT[0] - dt); counterT[1] = Mathf.Max(0f, counterT[1] - dt);
            // 공을 가진 팀이 바뀌면(태클·가로채기·선방) 역습 팀은 빠르게 앞으로
            int owner = carrier >= 0 ? dots[carrier].team : -1;
            if (owner >= 0 && owner != lastOwner)
            {
                if (lastOwner >= 0 && sp[owner].counter && script == null) { counterT[owner] = 4f; decideT = Mathf.Min(decideT, 0.35f); }
                lastOwner = owner; finalPasses = 0;
            }
            // 후반 시작: 전반에 킥오프하지 않은 팀이 킥오프
            if (!halfDone && clockMinute >= 45f && CanBlow(halfWait))
            {
                halfDone = true;
                BeginCoast(1);   // 전반 종료 휘슬: 선수들이 서서히 멈춘 뒤 진영을 바꿈
                return;
            }
            // 오프사이드 장면 시작: 우리 진영을 넘어 공을 가진 팀의, 라인 위 공격수가 너무 일찍 뛰어듦
            if (offsideMoments.Count > 0 && clockMinute >= offsideMoments[0] && stagedRunner < 0 && script == null && restart == Restart.None
                && !flying && carrier >= 0 && dots[carrier].slot != 0 && BallDepth(dots[carrier].team) > 0.25f && BallDepth(dots[carrier].team) < 0.8f)
            {
                int team = dots[carrier].team, best = -1; float bd = -1f;
                for (int s = 1; s <= 10; s++)
                {
                    int i = Idx(team, s); var d = dots[i];
                    if (i == carrier || d.def.role == SquadRole.DF) continue;
                    float dd = Dp(team, d.y);
                    if (dd > bd) { bd = dd; best = i; }
                }
                if (best >= 0 && SafeDepth(team) - bd < 0.14f)   // 라인에서 15m 안에 있는 공격수가 있을 때만
                {
                    var r = dots[best];
                    r.runT = 5f; r.runAge = 0f; r.earlyRun = true; r.runDx = Rand(-5f, 5f);
                    stagedRunner = best;
                    offsideMoments.RemoveAt(0);
                }
            }
            if (restart != Restart.None) UpdateRestart(dt);
            UpdateBall(dt);
            UpdateRuns(dt);
            ComputeTargets(dt);
            for (int i = 0; i < dots.Length; i++) MoveDot(dots[i], dt);
            if (script != null) UpdateScript(dt);
        }

        // 전반 종료 휘슬 뒤 멈춤이 끝나면: 진영을 바꾸고 후반 킥오프 준비
        void StartSecondHalf()
        {
            SecondHalf = true;
            Kickoff(1);
            rT = 0.6f;   // 화면은 '후반 시작' 안내가 닫힌 뒤 이어서 보여 주므로, 곧바로 킥오프
            secondHalfKick = true;
            // 쉬는 시간 뒤 선수들은 바뀐 진영의 킥오프 자리에 서서 나옵니다.
            rStage = 2; ballX = rX; ballY = rY; ballZ = 0f;
            RestartTargets();
            foreach (var d in dots) { d.x = d.tx; d.y = d.ty; d.ax = d.tx; d.ay = d.ty; d.vx = 0f; d.vy = 0f; }
            if (HalfTime != null) HalfTime();
        }
    }
}
