using System;
using System.Collections.Generic;
using UnityEngine;
namespace MyFootballCareer
{
    // 경기 영상의 사건(득점·슈팅·태클·선방)과 그 재료가 되는 값들
    public enum ReplayEventType { GoalOurs, GoalTheirs, ShotYou, TackleYou, SaveYou, ShotOurs, ShotTheirs }   // SaveYou: 골키퍼인 내가 막는 상대 슈팅. ShotOurs·ShotTheirs: 동료·상대의 골이 아닌 슈팅
    public enum SetPiece { None, Corner, FreeKick, Penalty }   // 세트피스로 나온 골

    // 경기 영상에서 일어난 한 사건 (골, 내 슈팅·태클·선방). 엔진이 그 순간 만들어 화면에 알림
    public class ReplayEvent
    {
        public float minute;
        public ReplayEventType type;
        public int scorerSlot = -1, assisterSlot = -1;   // 0=골키퍼, 1~4 수비, 5~8 미드필더, 9~10 공격수
        public bool youScore, youAssist;
        public bool post;
        public int assistKind;                            // 골: 도움이 된 공 (MatchReplayEngine.AssistPass / AssistCross / AssistCorner)                                 // ShotYou: 골대를 맞고 나옴
        public bool saved;                                // ShotYou: 골키퍼가 막았는지(true) 빗나갔는지(false)
        public bool onTarget;                             // ShotYou: 골문으로 향한 슛인지 (골·선방 = 유효슈팅)
        public SetPiece setPiece;                         // 골이 나온 세트피스 (None이면 경기 중 골)
        public bool header;                               // 헤딩 슈팅이었는지 (영상이 정함: 코너킥·측면 크로스)
        public bool longShot;                             // 상자 밖에서 때린 중거리 슛인지 (영상이 정함)
        public int defense = -1;                          // TackleYou: 실제 경기에서 한 수비 종류 (TrainingStageDrills.DefenseScene: 0 태클, 1 슈팅 블록, 2 걷어내기, 3 가로채기). -1이면 장면이 고름
    }

    // 경기 장면 이름
    public static class MatchReplayPlan
    {
        public static string SetPieceName(SetPiece s)
        {
            return s == SetPiece.Penalty ? "PK" : s == SetPiece.FreeKick ? "프리킥" : s == SetPiece.Corner ? "코너킥" : "";
        }
    }

    // 내 선수의 능력치가 영상 속 움직임에 미치는 영향
    public class ReplayStats
    {
        public float speedFactor = 1f;     // 이동 속도 배율: 체력과 드리블이 높을수록 빠름
        public float staminaN = 0.5f;      // 체력(0~1): 낮으면 경기 후반에 느려짐
        public float passAccuracy = 0.7f;  // 패스 성공률: 경기 기록의 성공률을 그대로 씀
        public float dribbleN = 0.2f;      // 드리블(0~1): 높을수록 공을 잘 빼앗기지 않음
        public float shootN = 0.2f;        // 슈팅(0~1): 높을수록 슛이 빠르고 유효 슈팅이 많음
        public float keepN = 0.2f;         // GK 능력(0~1): 골키퍼일 때 선방

        public static ReplayStats From(PlayerData p, float cap)
        {
            cap = Mathf.Max(1f, cap);
            var s = new ReplayStats();
            s.staminaN = Mathf.Clamp01(p.stamina / cap);
            s.dribbleN = Mathf.Clamp01(p.dribbling / cap);
            s.shootN = Mathf.Clamp01(p.shooting / cap);
            s.keepN = Mathf.Clamp01(p.goalkeeping / cap);
            float passN = Mathf.Clamp01(p.passing / cap);
            s.speedFactor = 0.8f + 0.5f * (s.staminaN * 0.6f + s.dribbleN * 0.4f);
            s.passAccuracy = 0.55f + 0.40f * passN;   // 패스 능력만큼 정확함 (경기 기록에서 가져오지 않음: 기록은 영상이 만듦)
            return s;
        }
    }

    public class ReplayDot
    {
        public int team, slot;                 // team 0=내 팀(위쪽 골대로 공격), 1=상대
        public float x, y, tx, ty, vx, vy, maxSpeed = 7f;
        public float ax, ay;                   // 대형 위치를 천천히 따라가는 기준점 (목표가 툭툭 바뀌지 않게)
        public float ox, oy;                   // 선수마다 다른 위치 버릇 (줄이 반듯하게 서지 않게)
        public float noise;                    // 제자리에서 어슬렁거리는 움직임의 씨앗
        public float runT, runDx;              // 공 없이 앞으로 뛰어드는 중이면 남은 시간과 옆 방향
        public bool earlyRun;                  // 침투 타이밍을 놓쳐 너무 일찍 라인을 넘음 (오프사이드가 될 수 있음)
        public float runAge;                   // 뛰어들기 시작한 뒤 흐른 시간
        public bool started;                   // 기준점을 처음 위치로 잡았는가
        public SlotDef def;                    // 포메이션 속 자리 (기본 위치와 역할)
    }

    // 팀 스타일이 경기 영상 움직임에 주는 값
    public class StyleParams
    {
        public float attackPush, defendDrop;          // 공격·수비할 때 대형 높이 조정 (깊이)
        public float attackWidth, defendWidth, slide; // 대형 폭, 수비 때 공 쪽으로 쏠리는 정도
        public float overlap;                         // 풀백·윙백 오버래핑 정도
        public float support = 1f;                    // 공이 앞으로 갈 때 수비·미드필더가 따라 올라서는 정도 (팀 전체가 같이 공격)
        public float pressFrom;                       // 공이 우리 골에서 이 깊이 안쪽이면 압박 (1이면 어디서든)
        public bool doublePress;                      // 둘이서 공을 압박
        public float passProb, decideMin, decideMax;  // 공을 잡으면 패스할 확률, 다음 결정까지 시간
        public float fwdWeight, distPenalty, maxPass; // 패스 고르기: 앞으로 보내는 정도, 짧은 패스 선호, 최대 거리
        public float shotDepth;                       // 이 깊이보다 앞이면 슈팅을 노림
        public float runForward, runMid;              // 공 없이 뒷공간으로 뛰어드는 빈도
        public bool wing, counter;                    // 측면으로 벌려 크로스 / 공을 뺏으면 빠른 역습

        public static StyleParams For(TacticStyle s)
        {
            switch (s)
            {
                case TacticStyle.Counter: return new StyleParams { attackPush = .03f, defendDrop = -.08f, attackWidth = .9f, defendWidth = .66f, slide = .38f, overlap = .6f, support = .75f,
                    pressFrom = .5f, passProb = .8f, decideMin = .5f, decideMax = 1.1f, fwdWeight = .07f, distPenalty = .008f, maxPass = 48f, shotDepth = .76f, runForward = .12f, runMid = .05f, counter = true };
                case TacticStyle.HighPress: return new StyleParams { attackPush = .06f, defendDrop = .06f, attackWidth = .95f, defendWidth = .72f, slide = .32f, overlap = 1f, support = 1.1f,
                    pressFrom = 1f, doublePress = true, passProb = .82f, decideMin = .5f, decideMax = 1.1f, fwdWeight = .045f, distPenalty = .012f, maxPass = 38f, shotDepth = .78f, runForward = .09f, runMid = .04f };
                case TacticStyle.LowBlock: return new StyleParams { attackPush = 0f, defendDrop = -.12f, attackWidth = .9f, defendWidth = .58f, slide = .42f, overlap = .5f, support = .65f,
                    pressFrom = .42f, passProb = .72f, decideMin = .7f, decideMax = 1.5f, fwdWeight = .06f, distPenalty = .006f, maxPass = 46f, shotDepth = .78f, runForward = .07f, runMid = .02f };
                case TacticStyle.Wing: return new StyleParams { attackPush = .05f, defendDrop = -.04f, attackWidth = 1.12f, defendWidth = .68f, slide = .36f, overlap = 1.4f, support = 1f,
                    pressFrom = .7f, passProb = .85f, decideMin = .6f, decideMax = 1.2f, fwdWeight = .035f, distPenalty = .012f, maxPass = 40f, shotDepth = .80f, runForward = .09f, runMid = .04f, wing = true };
                default: return new StyleParams { attackPush = .06f, defendDrop = -.02f, attackWidth = 1f, defendWidth = .7f, slide = .38f, overlap = 1f, support = 1.1f,
                    pressFrom = .75f, passProb = .92f, decideMin = .5f, decideMax = 1f, fwdWeight = .02f, distPenalty = .02f, maxPass = 30f, shotDepth = .82f, runForward = .06f, runMid = .05f };
            }
        }
    }

    // 점 22개와 공이 실제 축구처럼 움직이는 간단한 경기 엔진입니다. 화면과는 무관하게 위치만 계산합니다.
    // 좌표는 미터이고 가로 0~68, 세로 0~105 (세로 0이 위쪽 골대)입니다.
}
