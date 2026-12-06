using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 나만의 팀 '온라인' 탭
    //  친구 코드로 팀을 찾아 팀 전체(포메이션·선수·전술·유니폼·리그 성적)를 보고 친구 요청 → 상대가 수락하면 서로 친구 → 친구 대전
    public partial class CareerBootstrap
    {
        ICloudBackend cloudBackend;     // 로그인한 계정 번호
        IOnlineBackend onlineBackend;   // 공개 팀·친구 (지원하지 않으면 null)
        bool onlineBusy;                // 서버와 주고받는 중 (버튼을 막음)
        bool publishing;
        bool onlineShown;               // 온라인 탭이 마지막으로 로그인 상태로 그려졌는지
        string onlineMessage = "";
        FriendLists friendLists;        // 서버의 친구 관계 (null: 아직 모름)
        string friendListsText = "";
        bool friendsLoading;
        volatile bool friendsDirty;     // 서버에서 친구 관계가 바뀌었다고 알려 옴
        readonly Dictionary<string, PublicTeam> onlineTeams = new Dictionary<string, PublicTeam>();   // 받아 온 팀 (계정 번호별)
        readonly HashSet<string> teamsLoading = new HashSet<string>();
        IOnlineBackend friendsHooked;

        void WireOnline()
        {
            ui.OnlineViewSource = OnlineViewNow;
            ui.OnOnlineOpen = () => { _ = PublishTeam(); _ = RefreshFriends(); };
            ui.OnFriendFind = code => { _ = FindFriend(code); };
            ui.OnFriendView = id => { _ = ViewTeam(id); };
            ui.OnFriendPlay = id => { _ = PlayFriend(id); };
            ui.OnFriendRemove = id => { _ = FriendOp(id, "remove"); };
            ui.OnFriendAccept = id => { _ = FriendOp(id, "accept"); };
            ui.OnFriendDecline = id => { _ = FriendOp(id, "decline"); };
            ui.OnFriendCancel = id => { _ = FriendOp(id, "cancel"); };
            ui.OnFriendLive = id => { _ = InviteLive(id); };
            ui.OnFriendRecord = ShowFriendRecord;
        }

        bool OnlineReady { get { return cloud != null && cloud.Connected && onlineBackend != null && cloudBackend != null && !string.IsNullOrEmpty(cloudBackend.PlayerId); } }
        string MyFriendCode { get { return cloudBackend != null ? FriendMatch.CodeFor(cloudBackend.PlayerId) : ""; } }

        // 프레임마다 (TickCloud에서): 친구 요청이 오는 등 서버가 알려 오면 목록을 새로
        void TickOnline()
        {
            if (onlineBackend != null && friendsHooked != onlineBackend) { friendsHooked = onlineBackend; onlineBackend.FriendsChanged += () => friendsDirty = true; }
            if (friendsDirty && inClub && OnlineReady && !friendsLoading) { friendsDirty = false; _ = RefreshFriends(); }
            TickLive();
        }

        FriendEntry Entry(string playerId, bool create)
        {
            if (club == null) return null;
            if (club.friends == null) club.friends = new List<FriendEntry>();
            var f = club.friends.Find(x => x.playerId == playerId);
            if (f == null && create) { f = new FriendEntry { playerId = playerId, code = FriendMatch.CodeFor(playerId) }; club.friends.Add(f); }
            return f;
        }

        string TeamNameOf(string playerId)
        {
            if (onlineTeams.TryGetValue(playerId, out var t)) return t.name;
            var f = Entry(playerId, false);
            return f != null && !string.IsNullOrEmpty(f.teamName) ? f.teamName : "불러오는 중...";
        }

        int KitOf(string playerId)
        {
            if (onlineTeams.TryGetValue(playerId, out var t)) return TeamKits.Friend(t.kit);
            var f = Entry(playerId, false);
            return f != null ? TeamKits.Friend(f.kit) : 0;
        }

        static string LeagueLine(PublicTeam t)
        {
            if (t == null) return "";
            if (t.teams <= 0) return string.IsNullOrEmpty(t.division) ? "" : t.division;
            return t.division + " " + t.position + "위 / " + t.teams + "팀 · " + t.w + "승 " + t.d + "무 " + t.l + "패";
        }

        OnlineView OnlineViewNow()
        {
            var v = new OnlineView { available = cloud != null && onlineBackend != null, signedIn = OnlineReady, busy = onlineBusy, message = onlineMessage, listsText = friendListsText };
            if (!v.signedIn || club == null) return v;
            v.code = MyFriendCode;
            if (friendLists == null) { if (v.listsText.Length == 0) v.listsText = "친구 목록을 불러오는 중..."; return v; }
            var friends = new List<string>(friendLists.friends);
            // 접속한 친구(온라인 > 경기 중 > 다른 모드)부터, 같으면 최근에 겨룬 친구부터
            friends.Sort((a, b) =>
            {
                int ra = StatusRank(a), rb = StatusRank(b);
                if (ra != rb) return ra.CompareTo(rb);
                var fa = Entry(a, false); var fb = Entry(b, false);
                return (fb != null ? fb.lastPlayed : 0L).CompareTo(fa != null ? fa.lastPlayed : 0L);
            });
            foreach (var id in friends)
            {
                var row = new FriendRowView   // 전적은 '전적' 버튼의 창에서
                {
                    playerId = id, teamName = TeamNameOf(id), kitIndex = KitOf(id),
                    record = onlineTeams.TryGetValue(id, out var t) ? LeagueLine(t) : "", recent = ""
                };
                StatusText(id, out row.status, out row.statusColor);
                v.friends.Add(row);
            }
            foreach (var id in friendLists.incoming)
                v.incoming.Add(new FriendRowView { playerId = id, teamName = TeamNameOf(id), kitIndex = KitOf(id), record = "친구 요청을 보냈습니다", recent = onlineTeams.TryGetValue(id, out var t) ? LeagueLine(t) : "" });
            foreach (var id in friendLists.outgoing)
                v.outgoing.Add(new FriendRowView { playerId = id, teamName = TeamNameOf(id), kitIndex = KitOf(id), record = "수락을 기다리는 중", recent = onlineTeams.TryGetValue(id, out var t) ? LeagueLine(t) : "" });
            return v;
        }

        FriendStatus StatusOf(string id)
        {
            return friendLists != null && friendLists.status.TryGetValue(id, out var s) ? s : null;
        }

        // 접속 중이라는데 마지막 소식이 오래됐으면(앱이 갑자기 꺼짐) 오프라인으로 봄. 접속 중인 기기는 3분마다 다시 알림
        static int Availability(FriendStatus s)
        {
            if (s == null) return FriendStatus.Unknown;
            bool on = s.availability == FriendStatus.Online || s.availability == FriendStatus.Busy || s.availability == FriendStatus.Away;
            if (on && s.lastSeen > 0 && (DateTime.UtcNow - new DateTime(s.lastSeen, DateTimeKind.Utc)).TotalSeconds > StatusBeat * 2.5f) return FriendStatus.Offline;
            return s.availability;
        }

        int StatusRank(string id)
        {
            var s = StatusOf(id);
            int a = Availability(s);
            return a == FriendStatus.Online ? 0 : a == FriendStatus.Busy ? 1 : a == FriendStatus.Away ? 2 : 3;
        }

        static readonly Color OnlineColor = new Color(.40f, .88f, .50f, 1f), BusyColor = new Color(.98f, .75f, .30f, 1f), AwayColor = new Color(.55f, .75f, 1f, 1f);

        // 친구 목록의 접속 상태 글자와 색
        void StatusText(string id, out string text, out Color color)
        {
            var s = StatusOf(id);
            int a = Availability(s);
            if (a == FriendStatus.Online) { text = "온라인"; color = OnlineColor; return; }
            if (a == FriendStatus.Busy) { text = "경기 중"; color = BusyColor; return; }
            if (a == FriendStatus.Away) { text = "다른 모드 (초대를 받을 수 없음)"; color = AwayColor; return; }
            color = PixelTheme.TextDim;
            text = s != null && s.lastSeen > 0 ? Ago(s.lastSeen) + " 접속" : "오프라인";
        }

        static string Ago(long ticks)
        {
            var span = DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);
            if (span.TotalMinutes < 1) return "방금 전";
            if (span.TotalHours < 1) return (int)span.TotalMinutes + "분 전";
            if (span.TotalDays < 1) return (int)span.TotalHours + "시간 전";
            if (span.TotalDays < 30) return (int)span.TotalDays + "일 전";
            return "오래 전";
        }

        static string Why(Exception e)
        {
            if (e is CloudException) return e.Message;
            Debug.LogException(e);
            return "알 수 없는 오류가 났습니다.";
        }

        static string Hash(string s)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }

        // 내 팀(선수단·전술·유니폼·리그 성적)을 공개로 올림. 지난번과 같으면 올리지 않음
        async Task PublishTeam(bool force = false)
        {
            if (!OnlineReady || club == null || publishing) return;
            var team = FriendMatch.Build(club, clubMs, settings);
            string key = "gof.pubteam." + cloudBackend.PlayerId, hash = Hash(FriendMatch.Fingerprint(team));
            if (!force && PlayerPrefs.GetString(key, "") == hash) { if (onlineMessage.Length == 0) onlineMessage = "친구가 내 코드로 내 팀을 보고 겨룰 수 있습니다."; return; }
            publishing = true;
            onlineMessage = "내 팀 정보를 올리는 중...";
            ui.RefreshOnline();
            try
            {
                await onlineBackend.PublishTeamAsync(MyFriendCode, FriendMatch.ToJson(team));
                PlayerPrefs.SetString(key, hash); PlayerPrefs.Save();
                onlineMessage = "친구가 내 코드로 내 팀을 보고 겨룰 수 있습니다.";
            }
            catch (Exception e) { onlineMessage = "내 팀 정보를 올리지 못했습니다. " + Why(e); }
            finally { publishing = false; }
            ui.RefreshOnline();
        }

        // 친구 관계를 서버에서 새로 받고, 이름을 모르는 팀은 받아 옴
        async Task RefreshFriends()
        {
            if (!OnlineReady || friendsLoading) return;
            friendsLoading = true;
            try
            {
                friendLists = await onlineBackend.FriendListsAsync();
                friendListsText = "";
                if (club != null)
                    foreach (var id in friendLists.friends) Entry(id, true);   // 친구가 되면 전적 칸을 만듦
            }
            catch (Exception e) { friendListsText = "친구 목록을 불러오지 못했습니다. " + Why(e); }
            finally { friendsLoading = false; }
            ui.RefreshOnline();
            if (friendLists == null) return;
            var need = new List<string>();
            foreach (var list in new[] { friendLists.friends, friendLists.incoming, friendLists.outgoing })
                foreach (var id in list) if (!onlineTeams.ContainsKey(id) && !teamsLoading.Contains(id)) need.Add(id);
            foreach (var id in need) await LoadTeam(id);
            if (need.Count > 0) ui.RefreshOnline();
        }

        // 그 사람의 지금 팀을 받아 둠 (못 받으면 null)
        async Task<PublicTeam> LoadTeam(string playerId)
        {
            if (!OnlineReady) return null;
            teamsLoading.Add(playerId);
            try
            {
                var team = FriendMatch.Parse(await onlineBackend.LoadTeamAsync(playerId));
                if (team != null)
                {
                    onlineTeams[playerId] = team;
                    var f = Entry(playerId, false);
                    if (f != null) { f.teamName = team.name; f.kit = team.kit; }
                }
                return team;
            }
            catch (Exception e) { Why(e); return null; }
            finally { teamsLoading.Remove(playerId); }
        }

        async Task FindFriend(string input)
        {
            if (!OnlineReady || club == null || onlineBusy) return;
            string code = FriendMatch.Normalize(input);
            if (code == null) { ui.SetStatus("친구 코드 8글자를 확인해 주세요."); return; }
            if (code == MyFriendCode) { ui.SetStatus("내 친구 코드입니다."); return; }
            onlineBusy = true; ui.RefreshOnline();
            OnlineTeam found = null; PublicTeam team = null; string error = null;
            try
            {
                found = await onlineBackend.FindByCodeAsync(code);
                if (found != null) team = FriendMatch.Parse(found.json);
            }
            catch (Exception e) { error = Why(e); }
            onlineBusy = false;
            if (!inClub) return;
            ui.RefreshOnline();
            if (error != null) { ui.ShowPopup("친구를 찾지 못했습니다", error, 80f); return; }
            if (found == null || team == null) { ui.ShowPopup("친구를 찾지 못했습니다", "코드를 다시 확인해 주세요.\n친구가 나만의 팀의 온라인 탭을 한 번 열어야 코드가 등록됩니다.", 110f); return; }
            if (found.playerId == cloudBackend.PlayerId) { ui.SetStatus("내 친구 코드입니다."); return; }
            onlineTeams[found.playerId] = team;
            ShowFriendTeam(found.playerId);
        }

        // 팀 보기: 최신 팀을 받아 팀관리/전술 화면 모양으로
        async Task ViewTeam(string playerId)
        {
            if (!OnlineReady || onlineBusy) return;
            onlineBusy = true; ui.RefreshOnline();
            var team = await LoadTeam(playerId);
            onlineBusy = false;
            if (!inClub) return;
            ui.RefreshOnline();
            if (team == null && !onlineTeams.ContainsKey(playerId)) { ui.ShowPopup("팀을 불러오지 못했습니다", "상대가 아직 팀을 올리지 않았거나, 인터넷 연결을 확인해 주세요.", 80f); return; }
            ShowFriendTeam(playerId);
        }

        void ShowFriendTeam(string playerId)
        {
            if (!onlineTeams.TryGetValue(playerId, out var t)) return;
            var layout = TacticSystem.Layout((Formation)t.formation);
            var v = new ClubTeamView
            {
                readOnly = true, title = t.name, name = t.name, formation = (Formation)t.formation, style = (TacticStyle)t.style, strength = t.strength, level = t.level,
                summary = new SquadView { division = t.division, strength = t.strength, rank = t.position, starterAvg = t.level, avgAge = t.avgAge, kitDesign = t.kit },
                onInfo = id => FriendPlayerInfo(t, id), back = ShowClubScreen, info = new List<string>(), actions = new List<(string, Action, bool)>()
            };
            if (t.teams > 0) v.info.Add("시즌 " + t.season + " · " + t.division + " " + t.position + "위 / " + t.teams + "팀");
            if (t.teams > 0) v.info.Add(t.w + "승 " + t.d + "무 " + t.l + "패 · 승점 " + t.pts + " · 득점 " + t.gf + " · 실점 " + t.ga);
            if (t.v < 2) v.info.Add("게임 버전이 달라 1군 선수만 볼 수 있습니다.");
            v.info.Add("트로피 " + t.trophies + "개 · 친구 코드 " + FriendMatch.Pretty(FriendMatch.CodeFor(playerId)));
            var rec = Entry(playerId, false);
            if (rec != null && rec.w + rec.d + rec.l > 0) v.info.Add("나와의 전적 " + rec.w + "승 " + rec.d + "무 " + rec.l + "패");
            for (int i = 0; i < t.xi.Count; i++)
            {
                var p = t.xi[i];
                var slot = i < layout.Length ? layout[i] : layout[layout.Length - 1];
                var pv = FriendPlayerView(p, i);
                pv.slotRole = slot.role; pv.kind = slot.kind; pv.x = slot.x; pv.depth = slot.depth;
                pv.effective = pv.role == slot.role ? pv.rating : Mathf.Round(ClubSystem.SlotRating(p.a, slot.role));
                v.starters.Add(pv);
            }
            for (int i = 0; i < t.bench.Count; i++) v.bench.Add(FriendPlayerView(t.bench[i], 100 + i));
            v.bench.Sort((a, b) => a.role != b.role ? b.role.CompareTo(a.role) : b.rating.CompareTo(a.rating));

            string id_ = playerId;
            var lists = friendLists;
            if (lists != null && lists.friends.Contains(playerId))
            {
                v.actions.Add(("친구 대전", () => { _ = PlayFriend(id_); }, true));
                v.actions.Add(("실시간 대전", () => { _ = InviteLive(id_); }, true));
                string name_ = t.name;
                v.actions.Add(("친구 삭제", () => ui.ShowConfirm("친구 삭제", name_ + "을(를) 친구에서 뺄까요?\n상대의 친구 목록에서도 빠지고, 전적도 지워집니다.", 90f, "삭제", () => { _ = FriendOp(id_, "remove"); }), false));
            }
            else if (lists != null && lists.incoming.Contains(playerId))
            {
                v.actions.Add(("친구 요청 수락", () => { _ = FriendOp(id_, "accept"); }, true));
                v.actions.Add(("거절", () => { _ = FriendOp(id_, "decline"); }, false));
            }
            else if (lists != null && lists.outgoing.Contains(playerId)) v.actions.Add(("친구 요청 취소", () => { _ = FriendOp(id_, "cancel"); }, false));
            else v.actions.Add(("친구 요청 보내기", () => { _ = FriendOp(id_, "request"); }, true));
            ui.ShowClubTeam(v);
        }

        static ClubPlayerView FriendPlayerView(PublicPlayer p, int id)
        {
            float rating = p.rating > 0f ? p.rating : Mathf.Round(ClubSystem.SlotRating(p.a, (SquadRole)p.role));   // 예전 버전이 올린 팀은 능력치로
            return new ClubPlayerView { id = id, name = p.name, role = (SquadRole)p.role, slotRole = (SquadRole)p.role, rating = rating, effective = rating, legend = p.legend, number = p.number };
        }

        // 친구 팀 선수의 세부 능력치와 이번 시즌 기록
        void FriendPlayerInfo(PublicTeam t, int id)
        {
            var p = id >= 100 ? (id - 100 < t.bench.Count ? t.bench[id - 100] : null) : (id < t.xi.Count ? t.xi[id] : null);
            if (p == null) return;
            var view = FriendPlayerView(p, id);
            var row = new SquadRowView { id = id + 1, name = p.name, role = (SquadRole)p.role, age = p.age, rating = view.rating, attrs = (float[])p.a.Clone(), legend = p.legend, number = p.number };
            if (p.apps > 0) row.line = new SeasonLine { goals = p.goals, assists = p.assists, apps = p.apps, defense = p.defense, saves = p.saves, avg = p.avg };
            string division = t.division;
            ui.ShowCards(p.name, (b, f) => PopupCards.PlayerDetail(b, f, row, division), null, "닫기");
        }

        // 친구 요청 보내기·수락·거절·취소·삭제
        async Task FriendOp(string playerId, string op)
        {
            if (!OnlineReady || club == null || onlineBusy) return;
            if ((op == "request" || op == "accept") && friendLists != null && friendLists.friends.Count >= FriendMatch.MaxFriends)
            { ui.ShowPopup("친구 목록이 가득 찼습니다", "친구는 " + FriendMatch.MaxFriends + "명까지입니다. 한 명을 삭제한 뒤 다시 해 주세요.", 80f); return; }
            bool wasIncoming = friendLists != null && friendLists.incoming.Contains(playerId);
            onlineBusy = true; ui.RefreshOnline();
            string error = null;
            try
            {
                switch (op)
                {
                    case "request": case "accept": await onlineBackend.AddFriendAsync(playerId); break;
                    case "decline": await onlineBackend.DeclineAsync(playerId); break;
                    case "cancel": await onlineBackend.CancelRequestAsync(playerId); break;
                    case "remove": await onlineBackend.RemoveFriendAsync(playerId); break;
                }
            }
            catch (Exception e) { error = Why(e); }
            onlineBusy = false;
            if (error == null && op == "remove" && club != null) { club.friends.RemoveAll(f => f.playerId == playerId); clubSaves.TrySave(club, out _); CloudSoon(); }
            if (error == null && (op == "accept" || (op == "request" && wasIncoming))) { Entry(playerId, true); clubSaves.TrySave(club, out _); CloudSoon(); }
            await RefreshFriends();
            if (!inClub) return;
            ShowClubScreen();   // 온라인 탭으로
            string name = onlineTeams.TryGetValue(playerId, out var t) ? t.name : "상대";
            if (error != null) { ui.ShowPopup("처리하지 못했습니다", error, 80f); return; }
            bool friendsNow = friendLists != null && friendLists.friends.Contains(playerId);
            switch (op)
            {
                case "request": ui.ShowPopup(friendsNow ? "친구가 되었습니다" : "친구 요청을 보냈습니다", friendsNow ? name + "과(와) 친구가 되었습니다. 이제 대전할 수 있습니다." : name + "에게 요청을 보냈습니다.\n상대가 수락하면 서로의 친구 목록에 추가됩니다.", 90f); break;
                case "accept": ui.ShowPopup("친구가 되었습니다", name + "과(와) 친구가 되었습니다. 이제 대전할 수 있습니다.", 80f); break;
                case "decline": ui.SetStatus("친구 요청을 거절했습니다."); break;
                case "cancel": ui.SetStatus("친구 요청을 취소했습니다."); break;
                case "remove": ui.SetStatus(name + "을(를) 친구에서 뺐습니다."); break;
            }
        }

        // 전적 창: 이 친구와의 전적 (친구 대전·실시간 대전 모두)
        void ShowFriendRecord(string playerId)
        {
            var f = Entry(playerId, false);
            string name = TeamNameOf(playerId);
            var list = new List<ClubResultLine>();
            var logs = f != null && f.matches != null ? f.matches : new List<FriendMatchLog>();
            for (int i = 0; i < logs.Count; i++)
            {
                var m = logs[i].m;
                if (m == null) continue;
                var goals = new List<string>();
                if (m.goalNotes != null)
                    foreach (var g in m.goalNotes)
                        if (g.ours) goals.Add(g.minute + "' " + g.scorer + (string.IsNullOrEmpty(g.how) ? "" : "(" + g.how + ")"));
                string when = logs[i].at > 0 ? new DateTime(logs[i].at, DateTimeKind.Utc).ToLocalTime().ToString("MM/dd HH:mm") : "";
                list.Add(new ClubResultLine { index = i, label = (logs[i].live ? "실시간" : "친선") + (when.Length > 0 ? " · " + when : ""), opponent = name, gf = m.goalsFor, ga = m.goalsAgainst, goals = string.Join(", ", goals) });
            }
            // 위쪽 줄: 지금까지 모든 경기 (목록은 최근 경기까지만 남음)
            string summary = f == null || f.w + f.d + f.l == 0 ? "아직 겨루지 않았습니다"
                : "통산 " + (f.w + f.d + f.l) + "경기  " + f.w + "승 " + f.d + "무 " + f.l + "패  ·  득점 " + f.gf + "  ·  실점 " + f.ga;
            if (f != null && f.w + f.d + f.l > list.Count && list.Count > 0) summary += "\n아래는 최근 " + list.Count + "경기";
            ui.ShowSeasonResults(name + " 전적", list, i =>
            {
                var e = Entry(playerId, false);
                if (e == null || e.matches == null || i < 0 || i >= e.matches.Count || e.matches[i].m == null) return;
                var data = SeasonSystem.ResultData(e.matches[i].m, club, clubMs, null);
                data.label = e.matches[i].live ? "실시간 대전" : "친구 대전";
                ui.ShowMatchResult(data.label + " 결과", data, () => ShowFriendRecord(playerId));   // 닫으면 전적 창으로
            }, summary);
        }

        // 친구 대전: 친구의 지금 팀을 받아 내 기기에서 경기 (보상 없음, 친구별 전적만)
        async Task PlayFriend(string playerId)
        {
            if (!OnlineReady || club == null || onlineBusy || ui.IsMatchPlaying) return;
            if (friendLists != null && !friendLists.friends.Contains(playerId)) { ui.SetStatus("친구가 되어야 대전할 수 있습니다."); return; }
            var friend = Entry(playerId, true);
            onlineBusy = true; ui.RefreshOnline();
            await PublishTeam();   // 친구도 내 최신 팀과 겨루도록 (실패해도 경기는 함)
            var team = await LoadTeam(playerId);
            onlineBusy = false;
            if (!inClub || club == null || ui.IsMatchPlaying) return;
            if (team == null)
            {
                ShowClubScreen();
                ui.ShowPopup("친구 팀을 불러오지 못했습니다", "친구가 아직 팀을 올리지 않았거나, 인터넷 연결을 확인해 주세요.", 80f);
                return;
            }
            ClubSystem.ApplyRoster(club, clubMs, baseTeams);
            int seed = new System.Random().Next();
            var record = FriendMatch.Play(club, clubMs, settings, team, seed);
            if (record == null) { ShowClubScreen(); ui.SetStatus("경기를 할 수 없습니다."); return; }
            FriendMatch.Record(friend, record);
            clubSaves.TrySave(club, out _);
            CloudSoon();

            var own = clubMs.FindTeam(ClubSystem.ClubId);
            ui.ReplayOwnTactic = TacticSystem.Of(own); ui.ReplayOppTactic = team.Tactic;
            ui.ReplayOwnKit = TeamKits.Home(ClubSystem.ClubId); ui.ReplayOppKit = TeamKits.Friend(team.kit);
            ui.ReplayYouKit = 0; ui.ReplayTeamMode = true;
            ui.ReplayOwnLabels = TeamLabels(club, clubMs, ClubSystem.ClubId, -1, null);
            ui.ReplayOwnNames = TeamNames(club, clubMs, ClubSystem.ClubId); ui.ReplayOppNames = FriendMatch.Names(team);
            ui.ShowMatchReplay(record, club.player, club.myClub.name, () =>
            {
                ShowClubScreen();
                var data = SeasonSystem.ResultData(record, club, clubMs, null);
                data.label = "친구 대전";
                ui.ShowMatchResult("친구 대전 결과", data, null);
            });
        }
    }
}
