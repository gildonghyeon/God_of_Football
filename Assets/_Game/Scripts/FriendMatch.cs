using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace MyFootballCareer
{
    // ---------- 온라인 친구 대전 ----------
    // 내 팀(주전 11명·전술·유니폼)을 서버에 공개로 올려 두면, 친구가 친구 코드로 찾아 그 팀과 친선 경기를 합니다.
    // 경기는 내 기기에서 경기 엔진으로 돌립니다 (상대가 접속해 있지 않아도 됨). 보상·순위는 없고 친구별 전적만 남습니다.
    // 공개되는 것: 팀 이름, 유니폼, 전술, 주전 이름·등번호·능력치. 계정·이메일은 올리지 않습니다.

    [Serializable] public class PublicPlayer
    {
        public string name;
        public int role;        // SquadRole
        public int number;
        public float[] a;       // 슈팅·패스·드리블·수비·체력·골키퍼 (10~100)
        public int age;
        public float rating;    // 포지션 능력
        public bool legend;     // 내가 키운 선수 (★)
        public int goals, assists, apps, defense, saves;   // 이번 시즌 기록
        public float avg;       // 이번 시즌 평균 평점
    }

    [Serializable] public class PublicTeam
    {
        public int v;                   // 2: 교체·팀 전력·리그 성적까지 올린 버전 (0·1은 예전 버전)
        public string name;
        public int kit;                 // TeamKits.ClubDesigns 번호
        public int formation, style;    // Formation, TacticStyle
        public float level;             // 주전 평균 (보여 주기용)
        public string division;         // 지금 리그 (보여 주기용)
        public long updated;            // 올린 때 (UTC ticks)
        public List<PublicPlayer> xi = new List<PublicPlayer>();       // 주전 11명 (포메이션 자리 순서). 경기에 씀
        // v2: 팀관리/전술 화면에 보이는 내용
        public List<PublicPlayer> bench = new List<PublicPlayer>();    // 교체 선수
        public float strength, required, avgAge;                       // 팀 전력, 요구 평점, 평균 나이
        public int season, position, teams, w, d, l, gf, ga, pts;      // 이번 시즌 리그: 몇 시즌째, 순위 / 팀 수, 전적, 승점
        public int trophies;                                           // 받은 트로피 수

        public TeamTactic Tactic { get { return new TeamTactic { formation = (Formation)formation, style = (TacticStyle)style }; } }
    }

    // 친구 한 명 (나만의 팀 저장에 남음)
    [Serializable] public class FriendEntry
    {
        public string playerId;     // 서버의 계정 번호 (팀을 다시 읽을 때)
        public string code;
        public string teamName;
        public int kit;
        public int w, d, l, gf, ga;
        public long lastPlayed;     // UTC ticks
        public List<string> recent = new List<string>();   // 최근 경기 (예: "승 2-1"), 최신이 앞
        public List<FriendMatchLog> matches = new List<FriendMatchLog>();   // 이 친구와 치른 경기 (최신이 앞, 20경기까지). 전적 창에서 눌러 결과를 봄
    }

    // 친구와 치른 한 경기 (전적 창)
    [Serializable] public class FriendMatchLog { public long at; public bool live; public MatchRecord m; }

    // 실시간 대전 메시지 (Unity Friends 메시지로 친구에게 보냄. JSON으로 오가므로 공개 칸만, 10KB 이하)
    [UnityEngine.Scripting.Preserve] public class LiveMsg
    {
        // t: 종류
        //  invite  초대 (name = 내 팀 이름, kit)      accept / decline / busy / cancel  초대에 대한 답·초대 취소
        //  start   경기 시작 (초대한 쪽이 경기 입력을 보냄)
        //  state   경기 중 내 상태: 시계, 배속 투표, 건너뛰기 투표 (투표가 바뀔 때와 2초마다 — 연결 확인도 겸함)
        //  leave   경기를 나감
        //  ping / pong  두 기기의 시계 차이 재기 (초대받은 쪽이 보내고 초대한 쪽이 바로 답함)
        //  ready   경기 화면 준비 끝      go  킥오프 시각 (초대한 쪽 시계)
        public const string Invite = "invite", Accept = "accept", Decline = "decline", Busy = "busy", Cancel = "cancel", Start = "start", State = "state", Leave = "leave",
                            Ping = "ping", Pong = "pong", Ready = "ready", Go = "go",
                            Keys = "keys";   // keys: 초대한 쪽이 미리 계산한 경기의 기준 상태들 (정해진 걸음마다)
        // keys: 걸음, 그때까지 0번·1번 팀 골 수, 엔진 상태(압축, base64), 마지막(종료) 상태인지
        public int[] kt, kg0, kg1; public string[] kd; public bool[] kend;
        // start: 초대한 쪽이 계산한 골 기록 (초대한 쪽 기준). 초대받은 쪽 기록도 이것으로 (두 사람의 결과가 늘 같게)
        public int[] nMin, nOurs; public string[] nHow, nScorer, nAssist;
        public double at;              // 보낸 기기의 시계 (초). go: 킥오프 시각
        public double echo;            // pong: 받은 ping의 at
        public int seq;
        public string t, match, name;
        public int kit;
        public float clock;            // state: 내 경기 시계 (분)
        public int speed;              // state: 바꾸자고 투표한 배속 (0 = 투표 없음)
        public bool skip;              // state: 건너뛰기 투표
        public bool hold;              // state: 화면이 멈춰 있음 (판독 창·후반 시작 안내)
        public int tick, checkTick, checkHash;   // state: 엔진 걸음 수, 마지막 지문을 남긴 걸음과 그 지문 (두 기기 맞추기·계산 비교)
        // start: 경기 입력
        public int seed;
        public int cap, powerFor, powerAgainst;   // 실수의 비트 그대로 (두 기기가 똑같은 값을 쓰도록)
        public int[] tactic;           // 0번 팀 포메이션·스타일, 1번 팀 포메이션·스타일
        public int[] a0, a1;           // 두 팀 주전 11명 × 능력치 6개 (실수의 비트, 빈 칸은 Missing)
        public string[] names;         // 초대한 쪽 주전 이름
        public string youName; public int youPos; public int[] you;   // 실수의 비트
        public int hostFor = -1, hostAgainst = -1;   // 초대한 쪽이 계산한 결과 (받는 쪽 계산과 같은지 확인)
        public int division;           // start: 초대한 쪽 팀의 리그 등급 (두 사람 모두 이 등급의 경기장을 봄, 0이면 동네 구장)

        [UnityEngine.Scripting.Preserve] public LiveMsg() { }
    }

    // 실시간 대전 중인 경기 영상과 게임 흐름이 함께 쓰는 상태: 두 사람의 배속·건너뛰기 투표
    // 미리 계산한 경기의 한 순간: 그 걸음의 엔진 상태와 그때까지의 골 수 (0번·1번 팀)
    public class LiveKey
    {
        public int tick, g0, g1;
        public byte[] state;
        public bool end;
    }

    public class LiveLink
    {
        public int mySpeed, theirSpeed;   // 바꾸자고 투표한 배속 (0 = 투표 없음)
        public bool mySkip, theirSkip;    // 건너뛰기 투표
        public bool alone;                // 상대가 나가거나 연결이 끊김: 투표 없이 혼자 정함
        public float pace = 1f;           // (초대받은 쪽) 초대한 쪽 화면과 같은 걸음이 되도록 조금 빠르게·느리게
        public Action Changed;            // 내 투표가 바뀜 (상대에게 보냄)
        public void Send() { var h = Changed; if (h != null) h(); }

        public bool host;                 // 초대한 쪽: 진행의 기준 (초대받은 쪽이 따라감)
        // 킥오프: 두 기기가 다 준비되면 정한 같은 순간에 시작
        public bool localReady;           // 이 기기의 경기 화면 준비가 끝남
        public Action Ready;              // 준비가 끝난 순간 (게임 흐름이 상대에게 알림)
        public double kickoffAt = -1;     // 킥오프할 이 기기의 시각 (Now 기준, -1 = 아직 모름)
        // (초대받은 쪽) 초대한 쪽 엔진이 hostTickAt(이 기기 시각)에 hostTick 걸음이었음
        public int hostTick = -1;
        public bool hostHolding;          // 초대한 쪽 화면이 멈춰 있음 (판독 창 등)
        public double hostTickAt;
        // 초대받은 쪽: 초대한 쪽이 미리 계산해 보낸 기준 상태 (걸음 → 상태). 그 걸음에 닿으면 그대로 덮어써 같은 경기를 유지
        public readonly Dictionary<int, LiveKey> keys = new Dictionary<int, LiveKey>();
        public LiveKey finalKey;          // 종료 휘슬 뒤 상태

        // 이 기기의 시계 (초). 두 기기의 차이는 핑으로 재서 맞춤
        public static double Now { get { return UnityEngine.Time.realtimeSinceStartupAsDouble; } }
    }

    public static class FriendMatch
    {
        public const string CodeKey = "gofCode", TeamKey = "gofTeam";   // 서버에 공개로 올리는 두 값
        public const int MaxFriends = 30, NameLimit = 24, PlayerNameLimit = 16;
        const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // 헷갈리는 0·O·1·I 빼고 32글자
        public const float MinAttr = 10f, MaxAttr = 100f;

        // 친구 코드: 계정 번호에서 늘 같은 8글자가 나옴 (따로 저장할 필요 없음)
        public static string CodeFor(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return "";
            byte[] h;
            using (var sha = SHA256.Create()) h = sha.ComputeHash(Encoding.UTF8.GetBytes("gof-friend:" + playerId));
            ulong bits = 0;
            for (int i = 0; i < 5; i++) bits = (bits << 8) | h[i];   // 40비트 = 8글자
            var sb = new StringBuilder(8);
            for (int i = 0; i < 8; i++) { sb.Insert(0, Alphabet[(int)(bits & 31)]); bits >>= 5; }
            return sb.ToString();
        }

        public static string Pretty(string code) { return code != null && code.Length == 8 ? code.Substring(0, 4) + "-" + code.Substring(4) : code ?? ""; }

        // 입력한 코드를 정리: 대문자, 글자·숫자만. 8글자가 아니면 null
        public static string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input)) return null;
            var sb = new StringBuilder();
            foreach (char ch in input.ToUpperInvariant())
            {
                if (Alphabet.IndexOf(ch) >= 0) sb.Append(ch);
                else if (ch != '-' && ch != ' ') return null;   // 코드에 없는 글자 (0·O·1·I 등)
            }
            return sb.Length == 8 ? sb.ToString() : null;
        }

        // 내 팀을 공개용으로: 주전·교체 선수(능력치·이번 시즌 기록), 전술, 유니폼, 리그 성적 (팀관리/전술 화면에 보이는 내용)
        public static PublicTeam Build(SaveData club, MatchSettings ms, CareerSettings career)
        {
            var own = ms.FindTeam(ClubSystem.ClubId);
            var s = club.season;
            var t = new PublicTeam
            {
                v = 2, name = club.myClub.name, kit = club.myClub.kit, formation = (int)club.myClub.formation, style = (int)club.myClub.style,
                level = Mathf.Round(ClubSystem.TeamLevel(club)), division = s != null && s.division > 0 ? ms.DivisionName(s.division) : "",
                updated = DateTime.UtcNow.Ticks, strength = own != null ? Mathf.Round(own.strength) : 0f, required = own != null ? Mathf.Round(own.requiredRating) : 0f,
                season = s != null ? s.seasonNumber : 0, trophies = club.trophies != null ? club.trophies.Count : 0
            };
            if (s != null)
            {
                foreach (var m in s.matches) if (m.played && m.round > 0) { t.gf += m.goalsFor; t.ga += m.goalsAgainst; }
                var table = SeasonSystem.TableView(club, ms);
                t.teams = table.Count;
                foreach (var r in table) if (r.me) { t.position = r.pos; t.w = r.w; t.d = r.d; t.l = r.l; t.pts = r.pts; }
            }
            var lines = ClubSystem.SeasonLines(club, ms, career);
            PublicPlayer Make(SquadPlayer p)
            {
                var a = ClubSystem.Attrs(club, p);
                var copy = new float[6];
                for (int k = 0; k < 6; k++) copy[k] = Mathf.Round(Mathf.Clamp(k < a.Length ? a[k] : 50f, MinAttr, MaxAttr));
                var pp = new PublicPlayer { name = p.name, role = (int)p.role, number = p.number, a = copy, age = p.age, rating = Mathf.Round(p.rating), legend = ClubSystem.IsLegend(p) };
                if (lines.TryGetValue(p.name, out var line) && line != null)
                { pp.goals = line.goals; pp.assists = line.assists; pp.apps = line.apps; pp.defense = line.defense; pp.saves = line.saves; pp.avg = Mathf.Round(line.avg * 10f) / 10f; }
                return pp;
            }
            var xi = ClubSystem.Lineup(club);
            var inXi = new HashSet<int>();
            for (int i = 0; i < xi.Length; i++)
            {
                if (xi[i] == null) { t.xi.Add(null); continue; }
                inXi.Add(xi[i].id);
                t.xi.Add(Make(xi[i]));
            }
            float ages = 0f; int count = 0;
            foreach (var p in ClubSystem.Squad(club).players)
            {
                ages += p.age; count++;
                if (!inXi.Contains(p.id)) t.bench.Add(Make(p));
            }
            t.avgAge = count > 0 ? Mathf.Round(ages / count * 10f) / 10f : 0f;
            return Sanitize(t);
        }

        // 같은 팀이면 같은 글 (올린 시각은 빼고): 바뀌었을 때만 다시 올림
        public static string Fingerprint(PublicTeam t)
        {
            long keep = t.updated; t.updated = 0;
            string s = JsonUtility.ToJson(t);
            t.updated = keep;
            return s;
        }

        public static string ToJson(PublicTeam t) { return JsonUtility.ToJson(t); }

        // 서버에서 받은 팀: 누가 고쳐 올렸을 수도 있으므로 범위를 모두 바로잡음. 읽을 수 없으면 null
        public static PublicTeam Parse(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length > 60000) return null;
            PublicTeam t;
            try { t = JsonUtility.FromJson<PublicTeam>(json); } catch (ArgumentException) { return null; }
            return t == null ? null : Sanitize(t);
        }

        static PublicTeam Sanitize(PublicTeam t)
        {
            t.name = CleanText(t.name, NameLimit); if (t.name.Length == 0) t.name = "친구 팀";
            t.division = CleanText(t.division, 16);
            t.kit = Mathf.Clamp(t.kit, 0, Mathf.Max(0, TeamKits.ClubDesignCount - 1));
            int formations = Enum.GetValues(typeof(Formation)).Length, styles = Enum.GetValues(typeof(TacticStyle)).Length;
            if (t.formation < 0 || t.formation >= formations) t.formation = 0;
            if (t.style < 0 || t.style >= styles) t.style = 0;
            if (float.IsNaN(t.level) || float.IsInfinity(t.level)) t.level = 0f;
            t.level = Mathf.Clamp(t.level, 0f, MaxAttr);
            t.strength = Num(t.strength, 0f, 200f); t.required = Num(t.required, 0f, 200f); t.avgAge = Num(t.avgAge, 0f, 60f);
            t.season = Mathf.Clamp(t.season, 0, 9999); t.teams = Mathf.Clamp(t.teams, 0, 99); t.position = Mathf.Clamp(t.position, 0, t.teams);
            t.w = Mathf.Clamp(t.w, 0, 999); t.d = Mathf.Clamp(t.d, 0, 999); t.l = Mathf.Clamp(t.l, 0, 999);
            t.gf = Mathf.Clamp(t.gf, 0, 9999); t.ga = Mathf.Clamp(t.ga, 0, 9999); t.pts = Mathf.Clamp(t.pts, 0, 9999); t.trophies = Mathf.Clamp(t.trophies, 0, 9999);
            if (t.xi == null) t.xi = new List<PublicPlayer>();
            var layout = TacticSystem.Layout((Formation)t.formation);
            var fixedXi = new List<PublicPlayer>();
            for (int i = 0; i < layout.Length; i++) fixedXi.Add(CleanPlayer(i < t.xi.Count ? t.xi[i] : null, i, layout[i].role));
            t.xi = fixedXi;
            var bench = new List<PublicPlayer>();
            if (t.bench != null) for (int i = 0; i < t.bench.Count && bench.Count < 20; i++) if (t.bench[i] != null) bench.Add(CleanPlayer(t.bench[i], 11 + i, SquadRole.MF));
            t.bench = bench;
            return t;
        }

        static float Num(float x, float lo, float hi) { return float.IsNaN(x) || float.IsInfinity(x) ? lo : Mathf.Clamp(x, lo, hi); }

        static PublicPlayer CleanPlayer(PublicPlayer p, int i, SquadRole fallback)
        {
            if (p == null || p.a == null) p = new PublicPlayer { name = "선수 " + (i + 1), role = (int)fallback, number = i + 1, a = new float[6] };
            var a = new float[6];
            for (int k = 0; k < 6; k++) a[k] = Num(p.a != null && k < p.a.Length ? p.a[k] : 50f, MinAttr, MaxAttr);
            int roles = Enum.GetValues(typeof(SquadRole)).Length;
            string name = CleanText(p.name, PlayerNameLimit);
            return new PublicPlayer
            {
                name = name.Length > 0 ? name : "선수 " + (i + 1), role = p.role >= 0 && p.role < roles ? p.role : (int)fallback, number = Mathf.Clamp(p.number, 1, 99), a = a,
                age = Mathf.Clamp(p.age, 0, 60), rating = Num(p.rating, 0f, MaxAttr), legend = p.legend,
                goals = Mathf.Clamp(p.goals, 0, 999), assists = Mathf.Clamp(p.assists, 0, 999), apps = Mathf.Clamp(p.apps, 0, 999),
                defense = Mathf.Clamp(p.defense, 0, 9999), saves = Mathf.Clamp(p.saves, 0, 9999), avg = Num(p.avg, 0f, 10f)
            };
        }

        // 화면에 그대로 쓰는 글: 줄바꿈·제어 문자와 서식 기호(<>)를 빼고 길이 제한
        static string CleanText(string s, int limit)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder();
            foreach (char ch in s) if (!char.IsControl(ch) && ch != '<' && ch != '>') sb.Append(ch);
            string r = sb.ToString().Trim();
            return r.Length > limit ? r.Substring(0, limit) : r;
        }

        public static string[] Names(PublicTeam t)
        {
            var n = new string[t.xi.Count];
            for (int i = 0; i < n.Length; i++) n[i] = t.xi[i] != null ? t.xi[i].name : null;
            return n;
        }

        // 친구 팀과 경기 (중립 경기장: 홈 이점 없음). 결과는 경기 영상이 같은 경기를 다시 재생할 수 있게 입력을 붙여 둠
        public static MatchRecord Play(SaveData club, MatchSettings ms, CareerSettings career, PublicTeam friend, int seed)
        {
            var li = Inputs(club, ms, career, friend, seed);
            if (li == null) return null;
            return Simulate(li, 0, OwnNames(club, ms), Names(friend), club.myClub.name, friend.name, club.player != null ? club.player.playerName : "");
        }

        // 내 팀(엔진의 0번 팀)과 친구 팀(1번 팀)의 경기 입력
        public static LiveInputs Inputs(SaveData club, MatchSettings ms, CareerSettings career, PublicTeam friend, int seed)
        {
            var own = ms.FindTeam(ClubSystem.ClubId);
            if (own == null || friend == null) return null;
            var ownT = TacticSystem.Of(own); var oppT = friend.Tactic;
            var oppAttrs = new float[friend.xi.Count][];
            for (int i = 0; i < oppAttrs.Length; i++) oppAttrs[i] = (float[])friend.xi[i].a.Clone();
            float open = Mathf.Sqrt(TacticSystem.Openness(ownT.style) * TacticSystem.Openness(oppT.style));
            return new LiveInputs
            {
                seed = seed, cap = career.attributeCap, you = LiveInputs.Copy(club.player), youSlot = -1, own = ownT, opp = oppT,
                ownAttrs = LiveInputs.Copy(SquadSystem.TeamAttrs(club, ms, ClubSystem.ClubId)), oppAttrs = oppAttrs,
                powerFor = TacticSystem.Matchup(ownT.style, oppT.style) * open, powerAgainst = TacticSystem.Matchup(oppT.style, ownT.style) * open
            };
        }

        public static string[] OwnNames(SaveData club, MatchSettings ms)
        {
            var ours = SquadSystem.Starters(club, ms, ClubSystem.ClubId);
            var n = new string[ours.Length];
            for (int i = 0; i < ours.Length; i++) n[i] = ours[i] != null ? ours[i].name : null;
            return n;
        }

        // 경기를 끝까지 계산. side: 이 기록을 가질 팀 (0 = 엔진의 0번 팀, 1 = 1번 팀 — 실시간 대전에서 초대받은 쪽)
        // names0·name0은 0번 팀, names1·name1은 1번 팀. 기록의 득실점·골 기록·경기 기록은 side 팀 기준
        // keys: (실시간 대전 초대한 쪽) KeyEvery 걸음마다와 종료 순간의 엔진 상태를 모음 → 상대 기기가 같은 경기를 유지하는 기준
        public const int KeyEvery = 100;   // 경기 속 5초
        public static MatchRecord Simulate(LiveInputs li, int side, string[] names0, string[] names1, string name0, string name1, string playerName, List<LiveKey> keys = null)
        {
            var m = new MatchRecord { round = 0, opponentId = "friend", opponentName = side == 0 ? name1 : name0, home = side == 0, seed = li.seed };
            var e = MatchReplayEngine.CreateLive(li);
            var goals = new List<ReplayEvent>();
            int g0 = 0, g1 = 0;
            e.GoalScored = ev => { goals.Add(ev); if (ev.type == ReplayEventType.GoalOurs) g0++; else g1++; };
            if (keys == null) e.RunToEnd();
            else
            {
                int tick = 0;
                while (!e.Finished && tick < 20000)
                {
                    e.Tick(); tick++;
                    if (e.Finished) keys.Add(new LiveKey { tick = tick, g0 = g0, g1 = g1, state = e.SaveState(), end = true });
                    else if (tick % KeyEvery == 0) keys.Add(new LiveKey { tick = tick, g0 = g0, g1 = g1, state = e.SaveState() });
                }
            }
            m.goalNotes = new List<GoalNote>();
            foreach (var g in goals)
            {
                bool team0 = g.type == ReplayEventType.GoalOurs, us = team0 == (side == 0);
                if (us) m.goalsFor++; else m.goalsAgainst++;
                var names = team0 ? names0 : names1;
                m.goalNotes.Add(new GoalNote
                {
                    minute = Mathf.Clamp((int)g.minute, 1, 90), ours = us, how = MatchReplayPlan.SetPieceName(g.setPiece),
                    scorer = NameAt(names, g.scorerSlot), assist = g.assisterSlot >= 0 ? NameAt(names, g.assisterSlot) : ""
                });
            }
            m.played = true;
            m.liveInputs = li;
            m.box = e.BuildBox(m, playerName, names0, names1, name0, name1, side);
            return m;
        }

        // 엔진 상태를 압축해 글자로 (메시지 한 통 10KB 안에 두 개씩)
        public static string Pack(byte[] raw)
        {
            try
            {
                var ms = new System.IO.MemoryStream();
                using (var z = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
                return "z" + Convert.ToBase64String(ms.ToArray());
            }
            catch { return "r" + Convert.ToBase64String(raw); }   // 압축을 못 하면 그대로
        }
        public static byte[] Unpack(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return null;
                var b = Convert.FromBase64String(s.Substring(1));
                if (s[0] != 'z') return b;
                using (var z = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(b), System.IO.Compression.CompressionMode.Decompress))
                {
                    var o = new System.IO.MemoryStream(); z.CopyTo(o); return o.ToArray();
                }
            }
            catch (Exception e) { Debug.LogWarning("실시간 대전: 기준 상태를 풀지 못함 " + e.Message); return null; }
        }

        // 초대한 쪽 골 기록을 start 메시지에 (초대한 쪽 기준)
        public static void PutNotes(LiveMsg msg, MatchRecord r)
        {
            int n = r.goalNotes != null ? r.goalNotes.Count : 0;
            msg.nMin = new int[n]; msg.nOurs = new int[n]; msg.nHow = new string[n]; msg.nScorer = new string[n]; msg.nAssist = new string[n];
            for (int i = 0; i < n; i++)
            {
                var g = r.goalNotes[i];
                msg.nMin[i] = g.minute; msg.nOurs[i] = g.ours ? 1 : 0; msg.nHow[i] = g.how ?? ""; msg.nScorer[i] = g.scorer ?? ""; msg.nAssist[i] = g.assist ?? "";
            }
        }

        // 초대받은 쪽: 내 기록의 점수·골 기록을 초대한 쪽 계산으로 (우리·상대를 바꿔서). 받은 것이 없으면 false
        public static bool TakeHostNotes(MatchRecord m, LiveMsg msg)
        {
            if (msg.nMin == null || msg.nOurs == null || msg.nOurs.Length != msg.nMin.Length) return false;
            int n = msg.nMin.Length;
            m.goalNotes = new List<GoalNote>(); m.goalsFor = 0; m.goalsAgainst = 0;
            for (int i = 0; i < n; i++)
            {
                bool us = msg.nOurs[i] == 0;   // 초대한 쪽의 '상대 골'이 내 골
                if (us) m.goalsFor++; else m.goalsAgainst++;
                m.goalNotes.Add(new GoalNote
                {
                    minute = Mathf.Clamp(msg.nMin[i], 1, 90), ours = us,
                    how = At(msg.nHow, i), scorer = CleanText(At(msg.nScorer, i), NameLimit), assist = CleanText(At(msg.nAssist, i), NameLimit)
                });
            }
            return true;
        }
        static string At(string[] a, int i) { return a != null && i < a.Length && a[i] != null ? a[i] : ""; }

        // ---------- 실시간 대전 메시지 ----------
        // 초대한 쪽(엔진의 0번 팀)이 경기 입력을 보내면, 두 기기가 같은 경기를 같은 속도로 함께 봅니다.
        public static LiveMsg StartMessage(string matchId, LiveInputs li, string teamName, int kit, string[] names)
        {
            var m = new LiveMsg { t = LiveMsg.Start, match = matchId, name = teamName, kit = kit, names = names, seed = li.seed, cap = Bits(li.cap), powerFor = Bits(li.powerFor), powerAgainst = Bits(li.powerAgainst) };
            m.tactic = new[] { (int)li.own.formation, (int)li.own.style, (int)li.opp.formation, (int)li.opp.style };
            m.a0 = Flat(li.ownAttrs); m.a1 = Flat(li.oppAttrs);
            if (li.you != null) { m.youName = li.you.playerName; m.youPos = (int)li.you.position; m.you = new[] { Bits(li.you.shooting), Bits(li.you.passing), Bits(li.you.dribbling), Bits(li.you.defending), Bits(li.you.stamina), Bits(li.you.goalkeeping) }; }
            return m;
        }

        // 받은 시작 메시지를 경기 입력으로. 모양이 이상하면 null. 값은 받은 비트 그대로 (초대한 쪽 기기와 똑같은 경기가 되도록)
        public static LiveInputs FromStart(LiveMsg m)
        {
            if (m == null || m.tactic == null || m.tactic.Length != 4 || m.a0 == null || m.a1 == null || m.a0.Length != 66 || m.a1.Length != 66) return null;
            int formations = Enum.GetValues(typeof(Formation)).Length, styles = Enum.GetValues(typeof(TacticStyle)).Length;
            for (int i = 0; i < 4; i++) if (m.tactic[i] < 0 || m.tactic[i] >= (i % 2 == 0 ? formations : styles)) return null;
            float cap = Float(m.cap), pf = Float(m.powerFor), pa = Float(m.powerAgainst);
            if (!(cap >= 1f && cap <= 1000f) || !(pf > 0f && pf < 100f) || !(pa > 0f && pa < 100f)) return null;
            var a0 = Unflat(m.a0); var a1 = Unflat(m.a1);
            if (a0 == null || a1 == null) return null;
            var li = new LiveInputs
            {
                seed = m.seed, cap = cap, youSlot = -1, powerFor = pf, powerAgainst = pa,
                own = new TeamTactic { formation = (Formation)m.tactic[0], style = (TacticStyle)m.tactic[1] },
                opp = new TeamTactic { formation = (Formation)m.tactic[2], style = (TacticStyle)m.tactic[3] },
                ownAttrs = a0, oppAttrs = a1
            };
            if (m.you != null && m.you.Length == 6)
                li.you = new PlayerData { playerName = CleanText(m.youName, PlayerNameLimit), position = (Position)Mathf.Clamp(m.youPos, 0, Enum.GetValues(typeof(Position)).Length - 1),
                                          shooting = Float(m.you[0]), passing = Float(m.you[1]), dribbling = Float(m.you[2]), defending = Float(m.you[3]), stamina = Float(m.you[4]), goalkeeping = Float(m.you[5]) };
            return li;
        }

        // 상대가 보낸 주전 이름 11개 (정리해서)
        public static string[] CleanNames(string[] names)
        {
            var n = new string[11];
            for (int i = 0; i < 11; i++) { string s = names != null && i < names.Length ? CleanText(names[i], PlayerNameLimit) : ""; n[i] = s.Length > 0 ? s : "선수 " + (i + 1); }
            return n;
        }

        public static string CleanName(string s) { s = CleanText(s, NameLimit); return s.Length > 0 ? s : "친구 팀"; }

        // 실수 ↔ 비트 (JSON을 거쳐도 마지막 자리까지 같게)
        static int Bits(float f) { return BitConverter.SingleToInt32Bits(f); }
        static float Float(int bits) { return BitConverter.Int32BitsToSingle(bits); }
        const int Missing = unchecked((int)0x7FC0BEEF);   // 빈 칸 (없는 선수·능력치): 초대한 쪽 엔진에도 없던 값

        // 11명 × 6칸. 빈 선수·짧은 능력치 줄도 그대로 (받는 쪽 엔진이 똑같이 기본값을 쓰도록)
        static int[] Flat(float[][] a)
        {
            var f = new int[66];
            for (int i = 0; i < 11; i++) for (int k = 0; k < 6; k++) f[i * 6 + k] = a != null && i < a.Length && a[i] != null && k < a[i].Length ? Bits(a[i][k]) : Missing;
            return f;
        }

        static float[][] Unflat(int[] f)
        {
            var a = new float[11][];
            for (int i = 0; i < 11; i++)
            {
                int n = 0;
                while (n < 6 && f[i * 6 + n] != Missing) n++;
                if (n == 0) continue;   // 빈 선수
                a[i] = new float[n];
                for (int k = 0; k < n; k++)
                {
                    float x = Float(f[i * 6 + k]);
                    if (!(x >= 0f && x <= 1000f)) return null;   // 이상한 값
                    a[i][k] = x;
                }
            }
            return a;
        }

        static string NameAt(string[] names, int slot) { return names != null && slot >= 0 && slot < names.Length && names[slot] != null ? names[slot] : "?"; }

        // 친구별 전적에 한 경기 더하기
        public const int KeepMatches = 20;   // 저장 크기를 생각해 친구마다 최근 20경기
        public static void Record(FriendEntry f, MatchRecord m, bool live = false)
        {
            if (m.goalsFor > m.goalsAgainst) f.w++; else if (m.goalsFor == m.goalsAgainst) f.d++; else f.l++;
            f.gf += m.goalsFor; f.ga += m.goalsAgainst;
            f.lastPlayed = DateTime.UtcNow.Ticks;
            if (f.recent == null) f.recent = new List<string>();
            f.recent.Insert(0, (m.goalsFor > m.goalsAgainst ? "승 " : m.goalsFor == m.goalsAgainst ? "무 " : "패 ") + m.goalsFor + "-" + m.goalsAgainst);
            if (f.recent.Count > 5) f.recent.RemoveRange(5, f.recent.Count - 5);
            if (f.matches == null) f.matches = new List<FriendMatchLog>();
            f.matches.Insert(0, new FriendMatchLog { at = f.lastPlayed, live = live, m = m });
            if (f.matches.Count > KeepMatches) f.matches.RemoveRange(KeepMatches, f.matches.Count - KeepMatches);
        }
    }
}
