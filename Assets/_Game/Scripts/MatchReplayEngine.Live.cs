using System;
using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 경기 영상 엔진: 실제 경기 (정해 둔 장면 없이, 화면 속 플레이가 그대로 결과가 됨)
    //  · 슈팅 결과(골·선방·빗나감)는 슈팅 자리(거리·각도), 헤딩 여부, 슈팅 능력, 상대 골키퍼 능력, 팀 전력으로 그 순간 정함
    //  · 시계는 엔진이 직접 셈: 같은 시드·같은 능력치면 화면으로 보든, 화면 없이 돌리든, 배속을 바꾸든 결과가 똑같음
    // 실제 경기의 입력: 결과를 계산할 때의 값을 그대로 기억해 두고, 경기 영상이 같은 경기를 다시 만듦 (저장하지 않음)
    public class LiveInputs
    {
        public int seed, youSlot = -1;
        public float cap = 100f, powerFor = 1f, powerAgainst = 1f;
        public PlayerData you;                         // 그 순간 내 능력치 (복사본)
        public TeamTactic own, opp;
        public float[][] ownAttrs, oppAttrs;           // 두 팀 주전 11명의 능력치 (복사본)

        public static PlayerData Copy(PlayerData p)
        {
            if (p == null) return null;
            return new PlayerData { playerName = p.playerName, position = p.position, trait = p.trait, shooting = p.shooting, passing = p.passing, dribbling = p.dribbling,
                                    defending = p.defending, stamina = p.stamina, goalkeeping = p.goalkeeping };
        }

        public static float[][] Copy(float[][] a)
        {
            if (a == null) return null;
            var c = new float[a.Length][];
            for (int i = 0; i < a.Length; i++) c[i] = a[i] == null ? null : (float[])a[i].Clone();
            return c;
        }
    }

    public partial class MatchReplayEngine
    {
        public const float FixedDt = 0.05f;                     // 한 걸음 (경기 속 초). 결과가 같도록 언제나 이 크기로만 진행
        public float MinutesPerSim = 0.375f;                    // 경기 속 1초 = 시계 0.375분 (90분 = 경기 속 4분: 팀당 슈팅 4~5개)
        const float LongShotReach = 0.06f;
        // 동료가 내 선수에게 패스를 더 자주 주는 정도 (내 공격 능력이 좋을수록)
        float YouFocus { get { int i = YouIdx; return i < 0 ? 0f : 0.1f + 0.5f * (SkillShoot[i] + SkillPass[i] + SkillDribble[i]) / 3f; } }
        // 내 수비 능력: 패스 길을 읽고(가로채기 자리), 태클을 더 자주 성공 (0.5~1.5배 더)
        float YouDefendBoost(int i) { return i == YouIdx ? 1f + SkillDefend[i] : 1f; }                      // 실제 경기: 슈팅을 노리는 거리를 조금 더 멀리 (중거리 슛)
        public float Clock { get; private set; }                // 경기 시계 (분)
        public bool Finished { get; private set; }              // 종료 휘슬
        // 추가 시간 (분): 45분·90분이 지나고도 경기가 이어진 만큼 (시계는 45·90에서 멈추고 이 값이 늘어남)
        public float HalfAddedMinutes { get { return halfWait * MinutesPerSim; } }   // 전반 추가 시간 (끝난 뒤에도)
        public float AddedMinutes { get { return !SecondHalf && Clock >= 45f ? halfWait * MinutesPerSim : Clock >= 90f ? fullWait * MinutesPerSim : 0f; } }
        public readonly float[] SkillKeep = new float[22];      // 골키퍼 능력 (0~1)
        readonly float[] goalMul = { 1f, 1f };                  // 팀 전력에 따른 득점 배율 (경기 계산과 같은 전력·홈·전술 상성)
        public float GoalScale = 6.8f;                          // 전체 득점 보정 (시뮬레이터로 리그 평균 골 수에 맞춤: 팀당 약 1.3골)

        // 팀 전력 배율: f0 우리 팀, f1 상대 (1이면 리그 평균)
        // 홈 이점·전술 상성 배율 (팀 전력 차이는 선수 능력치로 이미 플레이에 들어가므로 따로 곱하지 않음)
        public void SetPower(float f0, float f1) { goalMul[0] = Mathf.Max(0.05f, f0); goalMul[1] = Mathf.Max(0.05f, f1); }

        // 한 걸음 진행 (화면은 실제 시간에 맞춰 여러 번 부름)
        public void Tick()
        {
            if (Finished) return;
            float c = Clock;
            Step(FixedDt, c);
            if (c < 90f)
            {
                c = Mathf.Min(90f, c + FixedDt * MinutesPerSim);
                if (!SecondHalf) c = Mathf.Min(c, 45f);   // 전반 추가 시간: 진영을 바꿀 때까지 45분에서 기다림
            }
            Clock = c;
            CountPossession();
            if (Clock >= 90f && !fullBlown && coastKind == 0 && FullTimeReady) { fullBlown = true; BeginCoast(2); }   // 경기 종료 휘슬
        }

        // ---------- 점유율 ----------
        // 공을 가진 팀(패스가 날아가는 동안은 패스한 팀)의 시간. 재개 준비·세리머니·휘슬 뒤는 세지 않음
        readonly int[] possTicks = new int[2];
        void CountPossession()
        {
            if (coastKind != 0 || script != null || restart != Restart.None) return;
            int team = carrier >= 0 ? dots[carrier].team : flying && fKind == KindPass ? lastPoss : -1;
            if (team >= 0) possTicks[team]++;
        }
        // 우리 팀 점유율 (0~1). 아직 센 것이 없으면 0.5
        public float PossessionOurs { get { int t = possTicks[0] + possTicks[1]; return t > 0 ? possTicks[0] / (float)t : 0.5f; } }

        // ---------- 휘슬 뒤 멈춤 ----------
        // 휘슬이 울리면 선수들은 하던 동작을 서서히 늦추며 멈추고(공도 굴러가다 멈춤), 그 뒤 하프타임·경기 종료
        public Action<bool> Whistle;            // 휘슬이 울림 (true면 경기 종료)
        public Action SecondHalfStart;          // 후반 킥오프를 참
        bool secondHalfKick;                    // 다음 킥오프가 후반 시작
        const float CoastTime = 2.4f;           // 멈추는 데 걸리는 시간 (경기 속 초: 1배속 약 1초)
        int coastKind;                          // 0 없음, 1 전반 종료, 2 경기 종료
        float coastT, coastBVX, coastBVY;
        bool fullBlown;

        void BeginCoast(int kind)
        {
            coastKind = kind; coastT = CoastTime;
            coastBVX = 0f; coastBVY = 0f;
            if (flying && fDur > 0.01f) { coastBVX = (fTx - fFx) / fDur; coastBVY = (fTy - fFy) / fDur; }   // 날아가던 공은 그 방향으로 굴러가다 멈춤
            if (Whistle != null) Whistle(kind == 2);
        }

        bool CoastStep(float dt)
        {
            if (coastKind == 0) return false;
            coastT -= dt;
            float k = DExp(-2.2f * dt);
            foreach (var d in dots)
            {
                d.vx *= k; d.vy *= k;
                d.x = Mathf.Clamp(d.x + d.vx * dt, 0f, W); d.y = Mathf.Clamp(d.y + d.vy * dt, 0f, L);
            }
            if (carrier >= 0 && !flying) { var c = dots[carrier]; ballX = c.x; ballY = c.y + (c.team == 0 ? -0.9f : 0.9f); ballZ = 0f; }
            else
            {
                coastBVX *= k; coastBVY *= k;
                ballX = Mathf.Clamp(ballX + coastBVX * dt, -3f, W + 3f); ballY = Mathf.Clamp(ballY + coastBVY * dt, -3f, L + 3f);
                ballZ = Mathf.MoveTowards(ballZ, 0f, dt * 4f);
            }
            if (coastT <= 0f)
            {
                int kind = coastKind; coastKind = 0;
                if (kind == 1) StartSecondHalf(); else Finished = true;
            }
            return true;
        }

        // 화면 없이 끝까지
        public void RunToEnd()
        {
            for (int n = 0; n < 20000 && !Finished; n++) Tick();
            Finished = true;
        }

        // 이번 경기를 실제 경기로 만듦 (결과 계산과 경기 영상이 같은 입력으로 같은 경기를 만듦)
        public static MatchReplayEngine CreateLive(LiveInputs li)
        {
            var e = new MatchReplayEngine(li.youSlot, new System.Random(li.seed ^ 0x2f6e2b1), li.own, li.opp);
            if (li.you != null) e.stats = ReplayStats.From(li.you, li.cap);
            e.SetSkills(0, li.ownAttrs, li.cap); e.SetSkills(1, li.oppAttrs, li.cap);
            if (li.youSlot >= 0 && li.you != null)   // 내 자리는 내 능력치
            {
                float cap = Mathf.Max(1f, li.cap); int i = li.youSlot;
                e.SkillShoot[i] = Mathf.Clamp01(li.you.shooting / cap); e.SkillPass[i] = Mathf.Clamp01(li.you.passing / cap);
                e.SkillDribble[i] = Mathf.Clamp01(li.you.dribbling / cap); e.SkillDefend[i] = Mathf.Clamp01(li.you.defending / cap);
                e.SkillKeep[i] = Mathf.Clamp01(li.you.goalkeeping / cap); e.SkillStamina[i] = Mathf.Clamp01(li.you.stamina / cap);
                e.Style[i] = (int)li.you.trait;   // 내 선수는 고른 플레이 유형
            }
            e.ApplyStyles();
            e.SetPower(li.powerFor, li.powerAgainst);
            return e;
        }

        // 수비 종류 (TrainingStageDrills.DefenseScene과 같은 번호)
        public const int DefTackle = 0, DefBlock = 1, DefClear = 2, DefIntercept = 3;

        // 내 선수의 수비 (태클·슈팅 블록·걷어내기·가로채기): 경기 기록의 수비 횟수이자 화면 알림
        void DefAction(int idx, int kind)
        {
            if (idx != YouIdx || TackleWon == null) return;
            TackleWon(new ReplayEvent { minute = clockNow, type = ReplayEventType.TackleYou, defense = kind });
        }

        // 슈팅 블록: 슈팅 길목(슈터 앞 9m 안, 슛 방향 옆 1.6m 안)에 선 수비가 몸으로 막음
        bool TryBlock(ReplayDot c)
        {
            float gx = 34f, gy = GoalY(c.team);
            float dx = gx - c.x, dy = gy - c.y, len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 1f) return false;
            dx /= len; dy /= len;
            for (int s = 1; s <= 10; s++)
            {
                int i = Idx(1 - c.team, s); var d = dots[i];
                float px = d.x - c.x, py = d.y - c.y, along = px * dx + py * dy, side = Mathf.Abs(px * dy - py * dx);
                if (along < 0.8f || along > 9f || side > 1.6f) continue;
                if (rng.NextDouble() > Mathf.Clamp(0.32f + 0.9f * DefendRel(i), 0.1f, 0.65f) * (1f - Fatigue(i))) continue;   // 수비가 좋을수록 잘 막음 (지치면 덜)
                // 막힌 공: 절반은 골라인 밖(코너킥), 절반은 앞으로 튀어 가까운 선수가 잡음
                DefAction(i, DefBlock);
                int si = Idx(c.team, c.slot);
                PShotsOff[si]++;
                if (TeamShot != null) TeamShot(c.team, false);
                if (si == YouIdx)
                {
                    var e = new ReplayEvent { minute = clockNow, type = ReplayEventType.ShotYou, scorerSlot = c.slot, saved = false };
                    if (ShotTaken != null) ShotTaken(e);
                    if (ShotResolved != null) ShotResolved(e);
                }
                lastPoss = c.team;
                if (rng.NextDouble() < 0.5)
                    DeflectOut(i, Mathf.Clamp(c.x + Rand(-14f, 14f), 4f, W - 4f), c.team == 0 ? -1.5f : L + 1.5f, Restart.Corner, c.team, 0.5f, 1.8f, "슈팅 블록");
                else
                {
                    float rx = Mathf.Clamp(d.x + Rand(-7f, 7f), 3f, W - 3f), ry = Mathf.Clamp(d.y - dy * Rand(4f, 9f), 2f, L - 2f);
                    int recv = NearestOutfield(rx, ry);
                    StartFlight(rx, ry, Rand(0.4f, 0.6f), KindLoose, recv, 0.8f);
                    Call("슈팅 블록");
                }
                return true;
            }
            return false;
        }

        // 공을 가진 선수 앞(골문 쪽 25m, 앞으로 갈수록 넓어지는 길)에 상대 필드 선수가 없음 = 열린 역습 기회
        bool OpenAhead(ReplayDot c)
        {
            float cd = Dp(c.team, c.y);
            for (int s = 1; s <= 10; s++)
            {
                var o = dots[Idx(1 - c.team, s)];
                float ahead = (Dp(c.team, o.y) - cd) * L;
                if (ahead < -1f || ahead > 25f) continue;
                if (Mathf.Abs(o.x - c.x) < 8f + ahead * 0.4f) return false;
            }
            return true;
        }

        // 경기에서 센 기록으로 우리 팀 기록과 MVP(두 팀에서 평점이 가장 높은 선수)를 만듭니다. 결과를 계산할 때 경기 기록에 저장 (지난 경기 결과 창에서도 보임)
        // side: 이 기록을 볼 팀 (0 = 엔진의 우리 팀, 1 = 상대 팀. 실시간 대전에서 상대 기기). record의 득실점도 그 팀 기준
        public MatchBox BuildBox(MatchRecord record, string playerName, string[] OwnNames, string[] OppNames, string ownName, string oppName, int side = 0)
        {
            if (record == null) return null;
            var e = this;
            int shots = 0, on = 0, pa = 0, pc = 0, ta = 0, tw = 0;
            int b0 = side == 1 ? 11 : 0;
            for (int i = b0; i < b0 + 11; i++) { shots += e.PShotsOn[i] + e.PShotsOff[i]; on += e.PShotsOn[i]; pa += e.PPassAtt[i]; pc += e.PPassComp[i]; ta += e.PTackleAtt[i]; tw += e.PTackleWon[i]; }
            var box = new MatchBox
            {
                statNames = new[] { "점유율", "유효슈팅", "패스", "태클", "선방" },   // 유효슈팅은 유효/전체 (예: 5/6)
                statValues = new[] { Mathf.RoundToInt((side == 1 ? 1f - PossessionOurs : PossessionOurs) * 100f) + "%", on + "/" + shots, pc + "/" + pa, tw + "/" + ta, e.PSaves[b0].ToString() }   // 점유율은 이 기록을 보는 팀 기준
            };
            int best = -1; float bestR = -1f;
            for (int i = 0; i < 22; i++)
            {
                int team = i < 11 ? 0 : 1, s = i % 11;
                var names = team == 0 ? OwnNames : OppNames;
                bool me = team == 0 && s == youSlot && youSlot >= 0;
                if (!me && (names == null || s >= names.Length || string.IsNullOrEmpty(names[s]))) continue;
                float r = me && record.rating > 0f ? record.rating : PlayerRating(i, record, side);
                box.players.Add(new BoxPlayer { name = me ? playerName : names[s], team = team == side ? 0 : 1, role = (int)e.dots[i].def.role,
                                                goals = e.PGoals[i], assists = e.PAssists[i], rating = r, me = me && side == 0 });
                if (r > bestR || (r == bestR && best >= 0 && e.PGoals[i] > e.PGoals[best])) { bestR = r; best = i; }
            }
            if (best >= 0)
            {
                int team = best < 11 ? 0 : 1, s = best % 11;
                bool me = team == 0 && s == youSlot && youSlot >= 0;
                box.mvpName = me ? playerName : (team == 0 ? OwnNames : OppNames)[s];
                box.mvpOurs = team == side; box.mvpTeam = team == 0 ? ownName : oppName; box.mvpRating = bestR;
                string mvpName = box.mvpName;
                var mvpRow = box.players.Find(p => p.name == mvpName && p.team == (team == side ? 0 : 1));
                if (mvpRow != null) mvpRow.mvp = true;
                var parts = new List<string>();
                if (e.PGoals[best] > 0) parts.Add(e.PGoals[best] + "골");
                if (e.PAssists[best] > 0) parts.Add(e.PAssists[best] + "도움");
                if (e.PSaves[best] > 0) parts.Add("선방 " + e.PSaves[best]);
                if (e.PTackleWon[best] > 0) parts.Add("태클 " + e.PTackleWon[best]);
                if (parts.Count == 0 && e.PPassAtt[best] > 0) parts.Add("패스 " + e.PPassComp[best] + "/" + e.PPassAtt[best]);
                box.mvpLine = string.Join(" · ", parts);
            }
            return box;
        }

        // 경기 영상 속 기록으로 매긴 평점 (6.0 기준, 3~10)
        float PlayerRating(int i, MatchRecord record, int side = 0)
        {
            var e = this; var d = e.dots[i];
            int team = i < 11 ? 0 : 1;
            int gf = team == side ? record.goalsFor : record.goalsAgainst, ga = team == side ? record.goalsAgainst : record.goalsFor;
            float r = 6f + e.PGoals[i] * 1.0f + e.PAssists[i] * 0.7f + e.PShotsOn[i] * 0.2f - e.PShotsOff[i] * 0.05f
                    + e.PPassComp[i] * 0.04f - (e.PPassAtt[i] - e.PPassComp[i]) * 0.08f
                    + e.PTackleWon[i] * 0.2f - (e.PTackleAtt[i] - e.PTackleWon[i]) * 0.05f + e.PSaves[i] * 0.4f;
            r += gf > ga ? 0.4f : gf < ga ? -0.3f : 0f;
            bool back = d.slot == 0 || d.def.role == SquadRole.DF;
            if (back) r += ga == 0 ? 0.5f : -(d.slot == 0 ? 0.25f : 0.15f) * Mathf.Max(0, ga - 1);
            return Mathf.Round(Mathf.Clamp(r, 3f, 10f) * 10f) / 10f;
        }

        // ---------- 수비·체력 (모든 선수) ----------
        public readonly float[] SkillStamina = new float[22];   // 체력 (0~1)
        float avgDefend = 0.5f, avgStamina = 0.5f, avgDribble = 0.5f; bool avgReady;
        int beaten = -1; float beatenT;   // 방금 드리블에 제쳐진 수비와 남은 시간

        // 이 경기 필드 선수 20명의 평균 (능력치는 이 평균과 비교해 쓰므로, 낮은 부·높은 부 모두 같은 템포)
        void ReadyAverages()
        {
            if (avgReady) return;
            avgReady = true;
            float d = 0f, s = 0f, r = 0f;
            for (int t = 0; t < 2; t++) for (int k = 1; k <= 10; k++) { int i = Idx(t, k); d += SkillDefend[i]; s += SkillStamina[i]; r += SkillDribble[i]; }
            avgDefend = d / 20f; avgStamina = s / 20f; avgDribble = r / 20f;
        }

        // 선수의 속도 배율: 체력(과 드리블)이 좋을수록 빠르고, 체력이 낮을수록 경기 후반에 지침
        float SpeedMult(int i)
        {
            if (i == YouIdx) return stats.speedFactor * (1f - (1f - stats.staminaN) * 0.3f * clockNow / 90f);   // 내 선수 (예전 그대로)
            float sta = SkillStamina[i], rel = sta - avgStamina;
            float top = 1f + 0.18f * rel + 0.08f * (SkillDribble[i] - 0.5f) * (dots[i].slot == 0 ? 0f : 1f);
            float tired = Fatigue(i);   // 90분 무렵: 평균 12%, 체력이 낮으면 최대 30%
            return Mathf.Clamp(top, 0.85f, 1.15f) * (1f - tired);
        }

        // 지친 정도 (0~0.3): 후반으로 갈수록, 체력이 낮을수록. 속도뿐 아니라 태클·슛·패스·블록도 무뎌짐
        float Fatigue(int i)
        {
            float rel = (i == YouIdx ? stats.staminaN : SkillStamina[i]) - avgStamina;
            return Mathf.Clamp(0.12f - 0.6f * rel, 0f, 0.3f) * clockNow / 90f;
        }

        // 수비 능력의 영향 (이 경기 평균과 비교): 패스 길 읽기·가로채기
        float DefendRel(int i) { return SkillDefend[i] - avgDefend; }

        float KeepN(int i) { return i == YouIdx ? stats.keepN : SkillKeep[i]; }

        // ---------- 슈팅 ----------
        int shotBy = -1, assistFrom = -1, assistTo = -1, curPasser = -1, assistKind;
        public const int AssistPass = 0, AssistCross = 1, AssistCorner = 2;   // 도움이 된 공의 종류
        bool shotHeader, shotLong; SetPiece shotSet; ReplayEvent youShot;
        bool postShot;     // 지금 날아가는 슛이 골대를 맞음
        bool cornerBall;   // 지금 날아가는 공이 코너킥 크로스 (이 공을 바로 헤딩하면 코너킥 골)

        // 슈팅 자리에서의 기대 득점 (리그 평균 선수·골키퍼 기준)
        float ShotXg(ReplayDot c, bool header, SetPiece spc)
        {
            if (spc == SetPiece.Penalty) return 0.76f;
            float gy = GoalY(c.team);
            float dx = c.x - 34f, dy = Mathf.Max(0.5f, Mathf.Abs(c.y - gy));
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float xg = 0.5f * DExp(-Mathf.Max(0f, d - 7f) / 8f);
            float ang = Mathf.Abs(dx) / dy;
            xg /= 1f + 0.35f * ang * ang;                      // 각도가 좁으면 어려움
            if (header) xg *= 0.55f;
            if (spc == SetPiece.FreeKick) xg = Mathf.Min(xg, 0.09f);
            int nd = NearestOpponent(c.team, c.x, c.y, out float od);
            if (od < 4f && spc == SetPiece.None)   // 수비가 붙어 있으면 어려움 (가까울수록, 그 수비의 수비 능력이 좋을수록)
            {
                float close = Mathf.Clamp01((4f - od) / 2f);                                   // 2m 안이면 꽉 붙음
                float squeeze = Mathf.Clamp(0.32f + 1.3f * DefendRel(nd), 0.05f, 0.7f) * (1f - Fatigue(nd));
                xg *= 1f - squeeze * close;
            }
            return xg;
        }

        // 슈팅을 하고 결과를 정함
        void TakeShot(ReplayDot c, bool header, float z, SetPiece spc)
        {
            if (spc == SetPiece.None && !header && TryBlock(c)) return;   // 수비 몸에 막힘
            int si = Idx(c.team, c.slot);
            float xg = ShotXg(c, header, spc);
            float s = ShootN(si) - 0.5f * Fatigue(si), k = KeepN(Idx(1 - c.team, 0));   // 지친 선수는 슛이 무뎌짐
            float pGoal = Mathf.Clamp(xg * goalMul[c.team] * GoalScale * DExp(2.2f * (s - k)), 0.01f, 0.92f);   // 슈팅 능력이 골키퍼보다 높을수록 잘 들어감
            float pOn = Mathf.Clamp(Mathf.Max(header ? 0.15f + 0.55f * s : 0.2f + 0.65f * s, pGoal + 0.08f), 0f, 0.97f);
            if (spc == SetPiece.Penalty) pOn = Mathf.Max(pOn, 0.9f);
            double r = rng.NextDouble();
            int outcome = r < pGoal ? KindGoal : r < pOn ? KindSaved : KindWide;
            shotBy = si; shotHeader = header; shotSet = spc;
            float gd = Mathf.Abs(c.y - GoalY(c.team));
            shotLong = spc == SetPiece.None && !header && gd > 19f;
            youShot = null;
            if (si == YouIdx)
            {
                youShot = new ReplayEvent { minute = clockNow, type = ReplayEventType.ShotYou, scorerSlot = c.slot, setPiece = spc, header = header, longShot = shotLong, saved = outcome == KindSaved, onTarget = outcome != KindWide };
                if (ShotTaken != null) ShotTaken(youShot);
            }
            StartShot(c, outcome, z);
        }


        // 골이 들어간 순간: 그 골의 기록을 만들어 세리머니·킥오프를 이어 감
        void LiveGoal(int shooterTeam)
        {
            if (shotBy < 0) return;
            var sh = dots[shotBy];
            int assist = assistTo == shotBy && assistFrom >= 0 && assistFrom != shotBy && dots[assistFrom].team == sh.team ? assistFrom : -1;
            var ev = new ReplayEvent
            {
                minute = clockNow, type = shooterTeam == 0 ? ReplayEventType.GoalOurs : ReplayEventType.GoalTheirs,
                scorerSlot = sh.slot, assisterSlot = assist >= 0 ? dots[assist].slot : -1,
                setPiece = shotSet, header = shotHeader, longShot = shotLong,
                assistKind = assist >= 0 ? assistKind : AssistPass
            };
            ev.youScore = shotBy == YouIdx;
            ev.youAssist = assist >= 0 && assist == YouIdx;
            script = ev; scriptTeam = shooterTeam;
        }

        // 슈팅이 막히거나 빗나감: 내 슈팅·내 선방을 화면에 알림
        void LiveShotEnd(int kind, int shooterTeam)
        {
            if (youShot != null) { var e = youShot; youShot = null; e.saved = kind == KindSaved; e.post = kind == KindWide && postShot; if (ShotResolved != null) ShotResolved(e); }
            if (kind == KindSaved && YouIdx >= 0 && Idx(1 - shooterTeam, 0) == YouIdx && ShotResolved != null)
                ShotResolved(new ReplayEvent { minute = clockNow, type = ReplayEventType.SaveYou, setPiece = shotSet, saved = true });
            shotBy = -1;
        }
    }
}
