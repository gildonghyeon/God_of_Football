using System;
using System.Collections.Generic;
namespace MyFootballCareer
{
    public enum Position { Forward, Midfielder, Defender, Goalkeeper }
    // 특성: 앞의 셋은 예전 저장과 같은 번호. 포지션마다 고를 수 있는 특성이 다릅니다 (Ko.TraitsFor)
    public enum Trait { Finisher, Playmaker, BallWinner, Dribbler, Pressing, BoxToBox, Stopper, BallPlaying, Overlapping, ShotStopper, SweeperKeeper }
    public enum AttributeKind { Shooting, Passing, Dribbling, Defending, Stamina, Goalkeeping }   // Goalkeeping: 골키퍼의 다이빙·위치 선정 등을 합친 'GK 능력'
    public enum TrophyKind { LeagueTitle, Promotion, TopScorer, TopAssists, TopDefender, BestEleven, PlayerOfTheYear }

    // 받은 트로피 하나. 은퇴해도 지우지 않습니다.
    [Serializable] public class TrophyRecord
    {
        public TrophyKind kind;
        public int career;          // 몇 번째 커리어에서 받았는지 (1부터)
        public int season, division;
        public string teamName;
        public string detail;       // 예: "15 goals"
    }

    [Serializable] public class PlayerData
    {
        public string playerName;
        public Position position;
        public Trait trait;
        // 능력치 (메모리에서 바로 고치지 못하게 가려 둠. 저장할 때는 SaveData.secure로 옮겨 씀)
        GuardedFloat gShooting, gPassing, gDribbling, gDefending, gStamina, gGoalkeeping;
        public float shooting { get { return gShooting.Value; } set { gShooting.Value = value; } }
        public float passing { get { return gPassing.Value; } set { gPassing.Value = value; } }
        public float dribbling { get { return gDribbling.Value; } set { gDribbling.Value = value; } }
        public float defending { get { return gDefending.Value; } set { gDefending.Value = value; } }
        public float stamina { get { return gStamina.Value; } set { gStamina.Value = value; } }
        public float goalkeeping { get { return gGoalkeeping.Value; } set { gGoalkeeping.Value = value; } }   // GK 능력 (모든 선수가 강화할 수 있음. 골키퍼 평점에만 크게 반영)
        public int hairColor, skinTone, kitColor;   // 외형: PlayerLook의 머리색·피부색·유니폼 번호 (0이 원래 모습)
        public int bootColor;                       // 축구화 색 (PlayerLook.BootNames, 0이 원래 검정)
        public int number;                          // 등번호 1~99 (0이면 아직 없음: 포지션에 맞는 번호로 정함)

        public float Get(AttributeKind kind)
        {
            switch (kind)
            {
                case AttributeKind.Shooting: return shooting;
                case AttributeKind.Passing: return passing;
                case AttributeKind.Dribbling: return dribbling;
                case AttributeKind.Defending: return defending;
                case AttributeKind.Goalkeeping: return goalkeeping;
                default: return stamina;
            }
        }

        public void Set(AttributeKind kind, float value)
        {
            switch (kind)
            {
                case AttributeKind.Shooting: shooting = value; break;
                case AttributeKind.Passing: passing = value; break;
                case AttributeKind.Dribbling: dribbling = value; break;
                case AttributeKind.Defending: defending = value; break;
                case AttributeKind.Goalkeeping: goalkeeping = value; break;
                default: stamina = value; break;
            }
        }
    }

    // 가려 둔 값의 저장용 모습. 파일에 쓰는 순간에만 채우고 바로 지움
    [Serializable] public class SecureValues
    {
        public long money;
        public float effortPoints;
        public int effortRateLevel, weeklyWage;
        public float[] attributes = new float[0];   // AttributeKind 순서
    }

    // v20까지의 저장에서 같은 값을 읽기 위한 모습
    [Serializable] public class LegacyValues
    {
        [Serializable] public class LegacyPlayer { public float shooting, passing, dribbling, defending, stamina, goalkeeping; }
        public long money;
        public float effortPoints;
        public int effortRateLevel, weeklyWage;
        public LegacyPlayer player;
    }

    [Serializable] public class SaveData
    {
        public int version = 21;
        public SecureValues secure = new SecureValues();
        public long clockMark;              // 지금까지 본 가장 늦은 시각 (GameClock: 시계를 되돌려 보상을 다시 받지 못하게)
        public float clockBehindSeconds;    // 시계가 과거인 채로 플레이한 시간
        GuardedLong gMoney; GuardedFloat gEffort; GuardedInt gRate, gWage;

        // 파일에 쓰기 직전: 가려 둔 값을 secure로
        public void PackSecure()
        {
            secure = new SecureValues { money = money, effortPoints = effortPoints,
                                        effortRateLevel = effortRateLevel, weeklyWage = weeklyWage };
            if (player != null) secure.attributes = new[] { player.shooting, player.passing, player.dribbling, player.defending, player.stamina, player.goalkeeping };
        }
        // 파일에서 읽은 직후: secure의 값을 가려 둔 곳으로
        public void UnpackSecure()
        {
            if (secure == null) secure = new SecureValues();
            money = secure.money; effortPoints = secure.effortPoints;
            effortRateLevel = secure.effortRateLevel; weeklyWage = secure.weeklyWage;
            var a = secure.attributes;
            if (player != null && a != null && a.Length >= 6)
            { player.shooting = a[0]; player.passing = a[1]; player.dribbling = a[2]; player.defending = a[3]; player.stamina = a[4]; player.goalkeeping = a[5]; }
            ClearSecure();
        }
        public void ClearSecure() { secure = new SecureValues(); }
        public void UnpackLegacy(LegacyValues v)
        {
            if (v == null) return;
            money = v.money; effortPoints = v.effortPoints;
            effortRateLevel = v.effortRateLevel; weeklyWage = v.weeklyWage;
            if (player != null && v.player != null)
            {
                player.shooting = v.player.shooting; player.passing = v.player.passing; player.dribbling = v.player.dribbling;
                player.defending = v.player.defending; player.stamina = v.player.stamina; player.goalkeeping = v.player.goalkeeping;
            }
            ClearSecure();
        }
        public PlayerData player;
        public string trainingId = "";      // v11 이전의 훈련 선택 (지금은 쓰지 않음)
        public float trainingCarrySeconds;  // v12의 지급 대기 시간 (지금은 쓰지 않음: 포인트는 1초마다 계속 늘어남)
        public float effortPoints { get { return gEffort.Value; } set { gEffort.Value = value; } }          // 가진 노력 포인트
        public int effortRateLevel { get { return gRate.Value; } set { gRate.Value = value; } }              // 노력 포인트 증가량 업그레이드 레벨
        public long lastWinBonusTicks;      // v14의 승리 보너스 시각 (지금은 쓰지 않음)
        public int friendlyCount;           // 다음 친선 경기 보상까지 치른 친선 경기 수
        public int friendliesPlayed;        // 지금까지 치른 친선 경기 수
        public long lastFriendlyTicks;      // 마지막 친선 경기의 UTC 시각
        public int staminaUsed;             // 경기 체력을 쓴 만큼 (0이면 가득, StaminaSystem)
        public long staminaTicks;           // 경기 체력 회복을 센 기준 시각
        public int lastUpgraded = -1;       // 마지막으로 강화한 능력치 (훈련장 장면용, -1이면 없음)
        public long lastSeenUtcTicks;   // 마지막으로 저장한 UTC 시각 (오프라인 보상 계산용)
        public string teamId = "";      // 소속 팀 ID
        public SeasonData season = new SeasonData();
        public List<SeasonSummary> seasonHistory = new List<SeasonSummary>();
        public List<TransferOffer> offers = new List<TransferOffer>();   // 시즌 종료 후 받은 이적 제안
        public int offersSeason;                                         // 제안을 받은 시즌 번호
        public int offersScore = -1;                                     // 그 시즌의 성적 점수 (0~100, -1이면 없음)
        public string pendingTeamId = "";                                // 다음 시즌에 합류하기로 한 팀
        public bool transferDecided;                                     // 이번 제안에 대한 선택(이적 또는 잔류)을 확정했는지. 확정하면 바꿀 수 없음
        // 감독 룸 (ManagerRoom). 어느 시즌 것인지는 시즌 번호 대신 season.seed로 구분 (은퇴 뒤 새 커리어의 같은 시즌 번호와 섞이지 않게)
        public int wageTalkSeed;                                         // 연봉협상을 마친 시즌의 seed
        public int wageTalkWage;                                         // 협상으로 정한 다음 시즌 주급 (잔류할 때)
        public int wageTalkAsk;                                          // 고른 요구 (0 제시액 수락, 1 10% 추가 요구, 2 25% 추가 요구)
        public bool wageTalkWon;                                         // 요구가 받아들여졌는지
        public int wageOfferSeed;                                        // 감독 제시액을 정한 시즌의 seed
        public int wageOffer;                                            // 감독이 제시한 다음 시즌 주급 (시즌이 끝날 때 한 번 정함)
        public int consultSeed;                                          // 감독이 포지션 상담을 요청한 시즌의 seed
        public int consultPosition = -1;                                 // 감독이 제안한 자리 (Position, -1이면 없음)
        public int consultState;                                         // 0 답을 기다림, 1 수락 (그 시즌 남은 경기를 그 자리에서), 2 거절
        public List<TransferRecord> transfers = new List<TransferRecord>();
        public List<CareerSummary> careers = new List<CareerSummary>();    // 지난 커리어 기록 (은퇴로 마친 커리어)
        public List<TeamDivision> league = new List<TeamDivision>();       // 지금 각 팀이 속한 부 (승강제로 바뀜)
        public int leagueSeason;                                           // 승강을 마지막으로 반영한 시즌 번호
        public long money { get { return gMoney.Value; } set { gMoney.Value = value; } }                   // 가진 돈
        public int weeklyWage { get { return gWage.Value; } set { gWage.Value = value; } }                                             // 지금 계약의 주급 (경기 한 번에 1주치)
        public List<int> facilityLevels = new List<int>();                 // 시설 레벨 (FacilityKind 순서)
        public List<int> failStacks = new List<int>();                     // 능력치별 연속 실패 횟수 (강화 천장, AttributeKind 순서)
        public List<TrophyRecord> trophies = new List<TrophyRecord>();     // 받은 트로피 (은퇴해도 남음)
        public int awardsSeason;                                           // 시상을 마친 시즌 번호
        public List<string> awardLines = new List<string>();               // 그 시즌 시상 결과 안내
        public string dailyDate = "";                                      // 일일 미션을 뽑은 날짜 (yyyyMMdd, 현지)
        public List<DailyMission> dailyMissions = new List<DailyMission>(); // 오늘의 미션 3개
        public bool dailyBonusClaimed;                                     // 오늘 미션 보너스를 받았는지
        public int attendanceCount;                                        // 지금까지 출석한 날 수 (7일마다 보상 순환)
        public string attendanceLastDate = "";                             // 마지막 출석 날짜 (yyyyMMdd, 현지)
        public List<TeamSquad> squads = new List<TeamSquad>();             // 모든 팀의 선수단 (은퇴해도 이어짐)
        public int squadSeason;                                            // 선수단이 나이를 먹은 횟수
        public int nextSquadPlayerId;                                      // 새 선수 번호
        public int multiTrainingLevel;                                     // v11의 동시 훈련 레벨 (변환할 때 돈으로 돌려줌)
        public List<string> extraTrainingIds = new List<string>();         // v11의 함께 하던 훈련 (지금은 쓰지 않음)
        public bool noActivePlayer;                                        // 은퇴한 뒤 아직 새 선수를 만들지 않음 (player는 은퇴한 선수 그대로, 쓰지 않음)
        public bool teamMode;                                              // 나만의 팀 모드의 저장 (내 선수 없이 팀으로 경기)
        public int retireCount;                                            // 은퇴한 횟수 (커리어를 끝냄)
        public List<RetiredPlayer> legends = new List<RetiredPlayer>();    // 내가 키운 선수 (은퇴한 선수들)
        public bool secretLegendsClaimed;
        public List<TeamRank> lastRanks = new List<TeamRank>();          // 끝난 시즌 모든 팀의 최종 순위 (이적 제안 카드에 보여 줌)
        public int lastRanksSeason;                                        // lastRanks가 몇 시즌 것인지
        public bool hasClub;                                               // 나만의 팀을 창단했는지
        public MyClubData myClub = new MyClubData();
        public List<string> droppedTeams = new List<string>();             // 나만의 팀에 자리를 넘기고 리그에서 빠진 팀
        public List<FriendEntry> friends = new List<FriendEntry>();        // 나만의 팀: 온라인 친구 대전의 친구와 전적
    }

    // 한 팀의 소속 부 (1부가 가장 높음)
    [Serializable] public class TeamDivision
    {
        public string teamId;
        public int division;
    }

    // 경기 한 번의 일정과 결과. 결과는 한 번 저장하면 다시 계산하지 않습니다.
    [Serializable] public class MatchRecord
    {
        public int round;
        public string opponentId, opponentName;
        public bool home;
        public int seed;
        public bool played;
        public int goalsFor, goalsAgainst;
        public int playerGoals, playerAssists, playerShots, playerShotsOn;   // playerShotsOn: 유효슈팅
        public int passesAttempted, passesCompleted, defensiveActions;
        public float rating;
        public bool playerPlayed = true;   // false면 벤치에서 경기를 지켜봄
        public int wage;                   // 이 경기로 받은 주급 (벤치여도 계약대로 받음)
        public List<LeagueGame> others = new List<LeagueGame>();   // 같은 라운드에 열린 다른 팀끼리의 경기
        public List<GoalNote> goalNotes = new List<GoalNote>();     // 이 경기의 골 (시간, 득점자, 도움)
        public MatchBox box;                                          // 우리 팀 기록(슈팅·유효슈팅·패스·태클·선방)과 경기 MVP
        [NonSerialized] public LiveInputs liveInputs;                 // 실제 경기로 계산한 입력 (경기 영상이 같은 경기를 다시 재생. 저장하지 않음)
    }

    // 골 하나: 몇 분에 누가 넣고 누가 도왔는지 (경기 영상과 같은 장면)
    [Serializable] public class GoalNote
    {
        public int minute;
        public bool ours;
        public string how = "";      // 세트피스 골이면 PK, 프리킥, 코너킥
        public string scorer, assist;
    }

    [Serializable] public class LeagueGame
    {
        public int round;                  // 시즌 일정(fixtures)에서만 씀
        public string homeId, awayId;
        public int homeGoals, awayGoals;
    }

    [Serializable] public class SeasonData
    {
        public int seasonNumber = 1;
        public int nextMatchIndex;
        public List<MatchRecord> matches = new List<MatchRecord>();
        public int division;                                            // 이번 시즌 내 팀의 부 (0이면 부가 생기기 전의 시즌)
        public List<string> teamIds = new List<string>();               // 이번 시즌 같은 부의 팀들
        public List<LeagueGame> fixtures = new List<LeagueGame>();      // 같은 부 전체 일정 (다른 팀끼리 경기의 대진)
        public int seed;                                                // 다른 부 결과를 계산할 때 쓰는 값
        public int nextDivision;                                        // 승강 반영 뒤 내 팀의 부 (0이면 아직)
        public List<string> topTeamIds = new List<string>();            // 이번 시즌 1부 팀들 (올해의 축구선수 계산용)
    }

    [Serializable] public class SeasonSummary
    {
        public int seasonNumber, played, wins, draws, losses;
        public int goalsFor, goalsAgainst, playerGoals, playerAssists;
        public float averageRating;
        public int finalPosition, points;   // 최종 순위와 승점
        public string champion;
        public string teamName;     // 그 시즌에 뛴 팀
        public int appearances;     // 출전 경기 수
        public int division;        // 그 시즌의 부 (0이면 부가 생기기 전)
        public bool keeper;         // 골키퍼로 뛴 시즌 (기록을 선방률·클린시트로 보여 줌)
        public int saves, cleanSheets, conceded;   // 골키퍼: 선방, 무실점 경기, 뛴 경기의 실점
        public float SaveRate => saves + conceded > 0 ? saves / (float)(saves + conceded) : 0f;
    }

    // 다른 팀이 보낸 이적 제안. 계약·연봉 같은 조건은 이후 이 클래스에 추가합니다.
    [Serializable] public class TransferOffer
    {
        public string teamId, teamName;
        public float teamStrength;
        public float startChance;        // 이 팀에서 선발로 뛸 가능성 (0~1)
        public AttributeKind focus;      // 팀이 중요하게 보는 능력치
        public int division;             // 다음 시즌 이 팀의 부
        public int weeklyWage;           // 이 팀이 주는 주급
        public int lastPosition;         // 이번 시즌 이 팀의 최종 순위 (0이면 모름: 예전 저장)
        public int lastTeams;            // 그 부의 팀 수
        public int lastDivision;         // 이번 시즌 이 팀이 뛴 부 (division은 승강 뒤 다음 시즌의 부)
    }

    // 지난 시즌 한 팀의 최종 순위 (시즌이 끝나 승강을 정할 때 기록)
    [Serializable] public class TeamRank { public string teamId; public int division, position, teams; }

    [Serializable] public class TransferRecord
    {
        public int afterSeason;
        public string fromTeamName, toTeamName;
    }

    // 끝난 커리어 하나의 대표 기록
    [Serializable] public class CareerSummary
    {
        public int careerNumber, seasons, goals, assists;
        public int bestPosition;            // 최고 순위 (0이면 기록 없음). bestDivision에서의 순위
        public int bestDivision;            // 가장 높이 올라간 부 (0이면 기록 없음)
        public string teamName;             // 마지막 소속 팀
    }
}
