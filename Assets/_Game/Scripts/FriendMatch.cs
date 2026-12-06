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
    }

    [Serializable] public class PublicTeam
    {
        public int v = 1;
        public string name;
        public int kit;                 // TeamKits.ClubDesigns 번호
        public int formation, style;    // Formation, TacticStyle
        public float level;             // 주전 평균 (보여 주기용)
        public string division;         // 지금 리그 (보여 주기용)
        public long updated;            // 올린 때 (UTC ticks)
        public List<PublicPlayer> xi = new List<PublicPlayer>();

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

        // 내 팀을 공개용으로 (지금 주전 11명과 전술)
        public static PublicTeam Build(SaveData club, MatchSettings ms)
        {
            var t = new PublicTeam
            {
                name = club.myClub.name, kit = club.myClub.kit, formation = (int)club.myClub.formation, style = (int)club.myClub.style,
                level = Mathf.Round(ClubSystem.TeamLevel(club)), division = club.season != null && club.season.division > 0 ? ms.DivisionName(club.season.division) : "",
                updated = DateTime.UtcNow.Ticks
            };
            var xi = ClubSystem.Lineup(club);
            for (int i = 0; i < xi.Length; i++)
            {
                var p = xi[i];
                if (p == null) { t.xi.Add(null); continue; }
                var a = ClubSystem.Attrs(club, p);
                var copy = new float[6];
                for (int k = 0; k < 6; k++) copy[k] = Mathf.Round(Mathf.Clamp(k < a.Length ? a[k] : 50f, MinAttr, MaxAttr));
                t.xi.Add(new PublicPlayer { name = p.name, role = (int)p.role, number = p.number, a = copy });
            }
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
            if (string.IsNullOrEmpty(json) || json.Length > 20000) return null;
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
            if (t.xi == null) t.xi = new List<PublicPlayer>();
            var layout = TacticSystem.Layout((Formation)t.formation);
            var fixedXi = new List<PublicPlayer>();
            for (int i = 0; i < layout.Length; i++)
            {
                var p = i < t.xi.Count ? t.xi[i] : null;
                if (p == null || p.a == null) p = new PublicPlayer { name = "선수 " + (i + 1), role = (int)layout[i].role, number = i + 1, a = new float[6] };
                var a = new float[6];
                for (int k = 0; k < 6; k++)
                {
                    float x = p.a != null && k < p.a.Length ? p.a[k] : 50f;
                    a[k] = float.IsNaN(x) || float.IsInfinity(x) ? 50f : Mathf.Clamp(x, MinAttr, MaxAttr);
                }
                int roles = Enum.GetValues(typeof(SquadRole)).Length;
                fixedXi.Add(new PublicPlayer
                {
                    name = CleanText(p.name, PlayerNameLimit).Length > 0 ? CleanText(p.name, PlayerNameLimit) : "선수 " + (i + 1),
                    role = p.role >= 0 && p.role < roles ? p.role : (int)layout[i].role, number = Mathf.Clamp(p.number, 1, 99), a = a
                });
            }
            t.xi = fixedXi;
            return t;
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
            var own = ms.FindTeam(ClubSystem.ClubId);
            if (own == null || friend == null) return null;
            var ownT = TacticSystem.Of(own); var oppT = friend.Tactic;
            float cap = career.attributeCap;
            var oppAttrs = new float[friend.xi.Count][];
            for (int i = 0; i < oppAttrs.Length; i++) oppAttrs[i] = (float[])friend.xi[i].a.Clone();
            float open = Mathf.Sqrt(TacticSystem.Openness(ownT.style) * TacticSystem.Openness(oppT.style));
            var li = new LiveInputs
            {
                seed = seed, cap = cap, you = LiveInputs.Copy(club.player), youSlot = -1, own = ownT, opp = oppT,
                ownAttrs = LiveInputs.Copy(SquadSystem.TeamAttrs(club, ms, ClubSystem.ClubId)), oppAttrs = oppAttrs,
                powerFor = TacticSystem.Matchup(ownT.style, oppT.style) * open, powerAgainst = TacticSystem.Matchup(oppT.style, ownT.style) * open
            };
            var m = new MatchRecord { round = 0, opponentId = "friend", opponentName = friend.name, home = true, seed = seed };
            var e = MatchReplayEngine.CreateLive(li);
            var goals = new List<ReplayEvent>();
            e.GoalScored = ev => goals.Add(ev);
            e.RunToEnd();

            var ours = SquadSystem.Starters(club, ms, ClubSystem.ClubId);
            var ownNames = new string[ours.Length];
            for (int i = 0; i < ours.Length; i++) ownNames[i] = ours[i] != null ? ours[i].name : null;
            var oppNames = Names(friend);
            m.goalNotes = new List<GoalNote>();
            foreach (var g in goals)
            {
                bool us = g.type == ReplayEventType.GoalOurs;
                if (us) m.goalsFor++; else m.goalsAgainst++;
                var names = us ? ownNames : oppNames;
                m.goalNotes.Add(new GoalNote
                {
                    minute = Mathf.Clamp((int)g.minute, 1, 90), ours = us, how = MatchReplayPlan.SetPieceName(g.setPiece),
                    scorer = NameAt(names, g.scorerSlot), assist = g.assisterSlot >= 0 ? NameAt(names, g.assisterSlot) : ""
                });
            }
            m.played = true;
            m.liveInputs = li;
            m.box = e.BuildBox(m, club.player != null ? club.player.playerName : "", ownNames, oppNames, club.myClub.name, friend.name);
            return m;
        }

        static string NameAt(string[] names, int slot) { return names != null && slot >= 0 && slot < names.Length && names[slot] != null ? names[slot] : "?"; }

        // 친구별 전적에 한 경기 더하기
        public static void Record(FriendEntry f, MatchRecord m)
        {
            if (m.goalsFor > m.goalsAgainst) f.w++; else if (m.goalsFor == m.goalsAgainst) f.d++; else f.l++;
            f.gf += m.goalsFor; f.ga += m.goalsAgainst;
            f.lastPlayed = DateTime.UtcNow.Ticks;
            if (f.recent == null) f.recent = new List<string>();
            f.recent.Insert(0, (m.goalsFor > m.goalsAgainst ? "승 " : m.goalsFor == m.goalsAgainst ? "무 " : "패 ") + m.goalsFor + "-" + m.goalsAgainst);
            if (f.recent.Count > 5) f.recent.RemoveRange(5, f.recent.Count - 5);
        }
    }
}
