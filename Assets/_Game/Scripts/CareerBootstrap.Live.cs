using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 친구와 실시간 대전
    //  초대 → 상대가 수락 → 초대한 쪽이 경기 입력을 보냄 → 두 기기가 같은 경기를 같은 속도로 함께 봄
    //  배속(기본 1배속)과 건너뛰기는 두 사람이 모두 눌러야 바뀜. 한쪽만 누르면 버튼 아래에 "투표 1/2"
    //  메시지는 Unity Friends 메시지로 주고받음 (서로 친구여야 함)
    public partial class CareerBootstrap
    {
        const float LiveAnswerWait = 30f;    // 초대·준비에 답이 없으면 그만두는 시간 (초)
        const float LiveBeat = 2f;           // 경기 중 내 상태를 보내는 간격 (연결 확인도 겸함). 초대한 쪽은 진행의 기준이라 더 자주
        const float HostBeat = 1f;
        const float ReadyWait = 25f;         // 상대가 이만큼 준비되지 않으면 혼자 시작
        const float LiveLost = 12f;          // 이만큼 아무 소식이 없으면 연결이 끊긴 것으로 봄

        enum LivePhase { Inviting, Invited, Accepted, Playing }

        class LiveSession
        {
            public string friendId, matchId, friendName;
            public bool host;               // 초대한 쪽 (엔진의 0번 팀)
            public LivePhase phase;
            public float since, lastHeard, lastSent;
            public GameObject dialog;       // 기다리는 중·초대 창
            public LiveLink link;
            // 킥오프·진행 맞추기
            public float playingSince, nextPingAt;
            public int pingSeq, pongs;
            public double offset, bestRtt = 1e9;   // (초대받은 쪽) 초대한 쪽 시계 - 내 시계, 그걸 잰 가장 빠른 왕복 시간
            public bool theyReady, readySent, goSent, lastHold;
            public List<LiveKey> pendingKeys;   // (초대한 쪽) 아직 보내지 않은 기준 상태
            public float nextKeyAt; public bool keysInFlight;
            public Action rebuildBox;           // (초대받은 쪽) 경기가 끝난 뒤 선수별 기록 다시 만들기
        }

        LiveSession live;
        readonly ConcurrentQueue<(string from, LiveMsg msg)> liveInbox = new ConcurrentQueue<(string, LiveMsg)>();
        IOnlineBackend liveHooked;
        bool liveListening;

        // 프레임마다 (TickOnline에서)
        void TickLive()
        {
            if (onlineBackend != null && liveHooked != onlineBackend)
            {
                liveHooked = onlineBackend;
                onlineBackend.MessageReceived += (from, m) => liveInbox.Enqueue((from, m));
                onlineBackend.PresenceChanged += (id, st) => presenceInbox.Enqueue((id, st));
                liveListening = false;
            }
            SyncStatus();
            TickPresence();
            // 나만의 팀 화면에 있으면 친구의 초대를 받을 수 있게 친구 서비스를 켜 둠
            if (!liveListening && inClub && OnlineReady) { liveListening = true; _ = Listen(); }
            while (liveInbox.TryDequeue(out var item)) OnLiveMessage(item.from, item.msg);
            if (live == null) return;

            float now = Time.unscaledTime;
            if (live.phase != LivePhase.Playing)
            {
                if (now - live.since > LiveAnswerWait) LiveGiveUp(live.phase == LivePhase.Invited ? null : "상대의 응답이 없습니다.", live.phase == LivePhase.Invited ? LiveMsg.Decline : LiveMsg.Cancel);
                return;
            }
            if (!ui.IsMatchPlaying) return;
            var s = live; var link = s.link;
            if (link.alone) return;
            if (now - s.lastHeard > LiveLost) { ui.LiveAlone("상대와 연결이 끊겨 혼자 진행합니다"); return; }
            if (s.host) SendLiveKeys(s, now);   // 미리 계산한 기준 상태를 먼저 보내 둠

            if (!s.host)
            {
                // 시계 차이 재기: 처음에는 0.4초마다 5번, 그 뒤로는 10초마다 (가장 빨리 돌아온 답을 씀)
                if (now >= s.nextPingAt)
                {
                    s.nextPingAt = now + (s.pongs < 5 ? 0.4f : 10f);
                    SendLive(s.friendId, new LiveMsg { t = LiveMsg.Ping, match = s.matchId, seq = ++s.pingSeq, at = LiveLink.Now });
                }
                // 화면 준비가 끝나고 시계 차이를 알면 "준비됨"
                //  기준 상태도 앞부분을 받아 둔 뒤 (못 받아도 12초가 지나면)
                bool keysOk = link.keys.Count >= 4 || link.finalKey != null || now - s.playingSince > 12f;
                if (link.localReady && !s.readySent && keysOk && (s.pongs >= 3 || (s.pongs >= 1 && now - s.playingSince > 6f)))
                {
                    s.readySent = true;
                    SendLive(s.friendId, new LiveMsg { t = LiveMsg.Ready, match = s.matchId, at = LiveLink.Now });
                }
            }
            else if (link.localReady && s.theyReady && !s.goSent)
            {
                // 둘 다 준비됨: 1초 뒤를 킥오프로 정해 알림 (상대는 시계 차이로 같은 순간을 셈)
                s.goSent = true;
                link.kickoffAt = LiveLink.Now + 1.0;
                SendLive(s.friendId, new LiveMsg { t = LiveMsg.Go, match = s.matchId, at = link.kickoffAt });
            }
            if (link.kickoffAt < 0 && now - s.playingSince > ReadyWait) { ui.LiveAlone("상대가 준비되지 않아 혼자 시작합니다"); return; }

            bool hold = ui.LiveHolding;
            if (s.host && hold != s.lastHold) { s.lastHold = hold; SendLiveState(); }   // 멈추고 풀리는 순간을 바로 알림
            if (now - s.lastSent > (s.host ? HostBeat : LiveBeat)) SendLiveState();
        }

        // ---------- 접속 상태 (친구 목록의 온라인 표시) ----------
        //  나만의 팀 화면: 온라인 / 경기 영상 중: 경기 중 / 커리어 모드: 다른 모드 / 앱을 내리거나 끔: 오프라인
        bool appPaused;
        int statusSent = -1;             // 서버에 알린 내 상태 (-1: 아직)
        string statusFor;                // 그 상태를 알린 계정
        bool statusSending;
        float statusRetryAt;
        float statusSentAt;
        public const float StatusBeat = 180f;   // 접속해 있는 동안 상태를 다시 알리는 간격 (초): 서버의 '마지막 접속'이 늘 최근이 되도록
        readonly ConcurrentQueue<(string id, FriendStatus st)> presenceInbox = new ConcurrentQueue<(string, FriendStatus)>();

        int WantedStatus()
        {
            if (appPaused) return FriendStatus.Offline;
            if (!inClub) return FriendStatus.Away;
            return ui.IsMatchPlaying ? FriendStatus.Busy : FriendStatus.Online;
        }

        // 내 상태가 바뀌었으면 알림 (프레임마다, 그리고 앱을 내릴 때 바로)
        void SyncStatus()
        {
            if (!OnlineReady) return;
            if (statusFor != cloudBackend.PlayerId) { statusFor = cloudBackend.PlayerId; statusSent = -1; }
            int want = WantedStatus();
            bool stale = want != FriendStatus.Offline && Time.unscaledTime - statusSentAt > StatusBeat;   // 같은 상태라도 가끔 다시 알림
            if ((want == statusSent && !stale) || statusSending || (!appPaused && Time.unscaledTime < statusRetryAt)) return;
            if (statusSent == -1 && want == FriendStatus.Offline) return;   // 한 번도 알리지 않았으면 오프라인을 따로 알릴 필요 없음
            _ = SendStatus(want);
        }

        async Task SendStatus(int want)
        {
            statusSending = true;
            try { await onlineBackend.SetStatusAsync(want); statusSent = want; statusSentAt = Time.unscaledTime; }
            catch (Exception e) { statusRetryAt = Time.unscaledTime + 30f; Debug.LogWarning("접속 상태를 알리지 못함: " + e.Message); }
            finally { statusSending = false; }
        }

        // 친구의 상태가 바뀌었다고 알려 옴
        void TickPresence()
        {
            bool changed = false;
            while (presenceInbox.TryDequeue(out var item))
            {
                if (friendLists == null || string.IsNullOrEmpty(item.id) || item.st == null) continue;
                // 다시 알린 것뿐이면(같은 상태) 화면은 그대로 (입력 중인 친구 코드가 지워지지 않게)
                if (!friendLists.status.TryGetValue(item.id, out var old) || old.availability != item.st.availability) changed = true;
                friendLists.status[item.id] = item.st;
            }
            if (changed) ui.RefreshOnline();
        }

        async Task Listen()
        {
            try { await onlineBackend.StartListeningAsync(); }
            catch (Exception e) { Debug.LogWarning("실시간 대전 초대를 받을 수 없음: " + e.Message); }
        }

        void SendLive(string to, LiveMsg m) { _ = SendLiveAsync(to, m); }

        async Task<string> SendLiveAsync(string to, LiveMsg m)
        {
            if (onlineBackend == null) return "온라인에 연결되어 있지 않습니다.";
            try { await onlineBackend.SendAsync(to, m); return null; }
            catch (Exception e) { return Why(e); }
        }

        void SendLiveState()
        {
            if (live == null || live.phase != LivePhase.Playing) return;
            live.lastSent = Time.unscaledTime;
            SendLive(live.friendId, new LiveMsg { t = LiveMsg.State, match = live.matchId, at = LiveLink.Now, hold = ui.LiveHolding, clock = ui.LiveClock, speed = live.link.mySpeed, skip = live.link.mySkip, tick = ui.LiveTick, checkTick = ui.LiveCheckTick, checkHash = ui.LiveCheckHash });
        }

        // 그만둠: 창을 닫고 상대에게 알림 (say가 있으면 안내)
        void LiveGiveUp(string say, string tell)
        {
            if (live == null) return;
            var s = live; live = null;
            ui.CloseDialogIf(s.dialog);
            if (tell != null) SendLive(s.friendId, new LiveMsg { t = tell, match = s.matchId });
            if (say != null && inClub) ui.ShowPopup("온라인 대전", say, 80f);
        }

        // ---------- 초대하기 ----------
        async Task InviteLive(string playerId)
        {
            if (!OnlineReady || club == null || onlineBusy || ui.IsMatchPlaying || live != null) return;
            if (friendLists != null && !friendLists.friends.Contains(playerId)) { ui.SetStatus("친구가 되어야 대전할 수 있습니다."); return; }
            onlineBusy = true; ui.RefreshOnline();
            await PublishTeam();
            var s = new LiveSession { friendId = playerId, matchId = Guid.NewGuid().ToString("N"), host = true, phase = LivePhase.Inviting, since = Time.unscaledTime, friendName = TeamNameOf(playerId) };
            live = s;
            string error = await SendLiveAsync(playerId, new LiveMsg { t = LiveMsg.Invite, match = s.matchId, name = club.myClub.name, kit = club.myClub.kit });
            onlineBusy = false; ui.RefreshOnline();
            if (live != s) return;
            if (error != null) { live = null; ui.ShowPopup("초대를 보내지 못했습니다", error, 80f); return; }
            s.since = Time.unscaledTime;
            s.dialog = ui.ShowChoice("온라인 대전", s.friendName + "에게 초대를 보냈습니다.\n상대가 수락하기를 기다리는 중...\n\n친구가 게임을 켜고 감독 커리어 화면에 있어야 받을 수 있습니다.", 170f,
                null, null, "취소", () => { if (live == s) LiveGiveUp(null, LiveMsg.Cancel); });
        }

        // ---------- 받은 메시지 ----------
        void OnLiveMessage(string from, LiveMsg m)
        {
            if (m == null || string.IsNullOrEmpty(m.t) || string.IsNullOrEmpty(from)) return;
            if (m.t == LiveMsg.Invite) { OnLiveInvite(from, m); return; }
            if (live == null || live.friendId != from || live.matchId != m.match) return;   // 지난 경기나 다른 사람의 메시지
            live.lastHeard = Time.unscaledTime;
            switch (m.t)
            {
                case LiveMsg.Accept: if (live.host && live.phase == LivePhase.Inviting) _ = StartLiveAsHost(); break;
                case LiveMsg.Decline: if (live.phase != LivePhase.Playing) LiveGiveUp(live.friendName + "이(가) 초대를 거절했습니다.", null); break;
                case LiveMsg.Busy: if (live.phase != LivePhase.Playing) LiveGiveUp(live.friendName + "은(는) 지금 대전할 수 없습니다.\n(경기 중이거나 감독 커리어 화면이 아님)", null); break;
                case LiveMsg.Cancel: if (live.phase != LivePhase.Playing) LiveGiveUp(live.host ? live.friendName + "이(가) 대전을 취소했습니다." : "상대가 초대를 취소했습니다.", null); break;
                case LiveMsg.Start: if (!live.host && live.phase == LivePhase.Accepted) StartLiveAsGuest(m); break;
                case LiveMsg.State: OnLiveState(m); break;
                case LiveMsg.Ping:   // 초대한 쪽: 바로 답함 (내 시계를 실어)
                    if (live.host && live.phase == LivePhase.Playing) SendLive(from, new LiveMsg { t = LiveMsg.Pong, match = live.matchId, seq = m.seq, echo = m.at, at = LiveLink.Now });
                    break;
                case LiveMsg.Pong:   // 초대받은 쪽: 왕복 시간이 가장 짧았던 답으로 시계 차이를 정함
                    if (!live.host && live.phase == LivePhase.Playing)
                    {
                        double rtt = LiveLink.Now - m.echo;
                        if (rtt >= 0 && rtt < 10)
                        {
                            live.pongs++;
                            if (rtt < live.bestRtt) { live.bestRtt = rtt; live.offset = m.at - (m.echo + rtt / 2); }
                        }
                    }
                    break;
                case LiveMsg.Ready: if (live.host) live.theyReady = true; break;
                case LiveMsg.Keys: OnLiveKeys(m); break;
                case LiveMsg.Go:     // 초대한 쪽 시계의 킥오프 시각 → 내 시계로
                    if (!live.host && live.phase == LivePhase.Playing && live.link != null) live.link.kickoffAt = m.at - live.offset;
                    break;
                case LiveMsg.Leave: if (live.phase == LivePhase.Playing) ui.LiveAlone("상대가 경기를 나가 혼자 진행합니다"); else LiveGiveUp("상대가 대전을 그만두었습니다.", null); break;
            }
        }

        void OnLiveInvite(string from, LiveMsg m)
        {
            bool free = live == null && inClub && club != null && OnlineReady && !ui.IsMatchPlaying && !ui.DialogOpen && (friendLists == null || friendLists.friends.Contains(from));
            if (!free) { if (live == null || live.friendId != from) SendLive(from, new LiveMsg { t = LiveMsg.Busy, match = m.match }); return; }
            string name = FriendMatch.CleanName(m.name);
            var s = new LiveSession { friendId = from, matchId = m.match, host = false, phase = LivePhase.Invited, since = Time.unscaledTime, lastHeard = Time.unscaledTime, friendName = name };
            live = s;
            s.dialog = ui.ShowChoice("온라인 대전 신청", name + "이(가) 온라인 대전을 신청했습니다.\n함께 같은 경기를 봅니다. 배속과 건너뛰기는 두 사람이 모두 눌러야 바뀝니다.", 150f,
                "수락", () => { if (live == s) _ = AcceptLive(s); },
                "거절", () => { if (live == s) LiveGiveUp(null, LiveMsg.Decline); });
        }

        // 수락: 내 최신 팀을 올린 뒤 알림 → 초대한 쪽이 경기를 시작
        async Task AcceptLive(LiveSession s)
        {
            s.phase = LivePhase.Accepted; s.since = Time.unscaledTime;
            s.dialog = ui.ShowChoice("온라인 대전", "경기를 준비하는 중...", 70f, null, null, "취소", () => { if (live == s) LiveGiveUp(null, LiveMsg.Cancel); });
            await PublishTeam();
            if (live != s) return;
            string error = await SendLiveAsync(s.friendId, new LiveMsg { t = LiveMsg.Accept, match = s.matchId });
            if (live != s) return;
            if (error != null) LiveGiveUp("상대에게 알리지 못했습니다. " + error, null);
            else s.since = Time.unscaledTime;
        }

        // 초대한 쪽: 상대 팀을 받아 경기를 계산하고, 같은 입력을 상대에게 보낸 뒤 함께 시작
        async Task StartLiveAsHost()
        {
            var s = live;
            s.phase = LivePhase.Accepted; s.since = Time.unscaledTime;   // 준비 중 (답 기다림 시계를 다시)
            var team = await LoadTeam(s.friendId);
            if (live != s) return;
            if (team == null || !inClub || club == null || ui.IsMatchPlaying) { LiveGiveUp("친구 팀을 불러오지 못했습니다.", LiveMsg.Cancel); return; }
            ClubSystem.ApplyRoster(club, clubMs, baseTeams);
            var li = FriendMatch.Inputs(club, clubMs, settings, team, new System.Random().Next());
            if (li == null) { LiveGiveUp("경기를 할 수 없습니다.", LiveMsg.Cancel); return; }
            var myNames = FriendMatch.OwnNames(club, clubMs);
            var keys = new List<LiveKey>();
            var record = FriendMatch.Simulate(li, 0, myNames, FriendMatch.Names(team), club.myClub.name, team.name, club.player != null ? club.player.playerName : "", keys);
            var start = FriendMatch.StartMessage(s.matchId, li, club.myClub.name, club.myClub.kit, myNames);
            start.hostFor = record.goalsFor; start.hostAgainst = record.goalsAgainst;
            start.division = club.season != null ? club.season.division : 0;   // 경기장은 초대한 쪽 리그 것으로 통일
            FriendMatch.PutNotes(start, record);   // 상대 기록도 이 결과로
            s.pendingKeys = keys; s.nextKeyAt = 0f;
            string error = await SendLiveAsync(s.friendId, start);
            if (live != s) return;
            if (error != null) { LiveGiveUp("상대에게 경기를 보내지 못했습니다. " + error, LiveMsg.Cancel); return; }
            PlayLive(s, record, team.name, TeamKits.Friend(team.kit), team.Tactic, TacticSystem.Of(clubMs.FindTeam(ClubSystem.ClubId)), false, start.division);
        }

        // 초대받은 쪽: 받은 입력으로 같은 경기를 계산 (내 팀은 엔진의 1번 팀)
        void StartLiveAsGuest(LiveMsg m)
        {
            var s = live;
            var li = FriendMatch.FromStart(m);
            if (li == null || !inClub || club == null || ui.IsMatchPlaying) { LiveGiveUp("경기를 시작하지 못했습니다.", LiveMsg.Cancel); return; }
            string hostName = FriendMatch.CleanName(m.name);
            var mine = FriendMatch.Build(club, clubMs, settings);   // 수락할 때 올린 팀 (상대가 이것으로 경기를 계산)
            string[] names0 = FriendMatch.CleanNames(m.names), names1 = FriendMatch.Names(mine);
            string playerName = club.player != null ? club.player.playerName : "";
            var record = FriendMatch.Simulate(li, 1, names0, names1, hostName, club.myClub.name, playerName);
            if (m.hostFor >= 0 && (record.goalsFor != m.hostAgainst || record.goalsAgainst != m.hostFor))
                Debug.Log("실시간 대전: 내 기기 계산 " + record.goalsAgainst + "-" + record.goalsFor + ", 초대한 쪽 " + m.hostFor + "-" + m.hostAgainst + " → 초대한 쪽 결과를 씀");
            FriendMatch.TakeHostNotes(record, m);   // 점수·골 기록은 초대한 쪽 계산 그대로 (두 사람의 결과가 늘 같음)
            s.friendName = hostName;
            int kit = Mathf.Clamp(m.kit, 0, Mathf.Max(0, TeamKits.ClubDesignCount - 1));
            // 경기가 끝나면 선수별 기록을 화면에서 본 경기(초대한 쪽 기준 상태로 맞춘 경기)로 다시 만듦
            s.rebuildBox = () =>
            {
                var e = ui.LiveEngine;
                if (e != null && e.Finished) record.box = e.BuildBox(record, playerName, names0, names1, hostName, club.myClub.name, 1);
            };
            PlayLive(s, record, hostName, TeamKits.Friend(kit), li.own, li.opp, true, Mathf.Clamp(m.division, 0, 9));
        }

        // division: 경기장 그림의 리그 등급 (초대한 쪽 팀 기준, 두 사람이 같은 경기장을 봄)
        void PlayLive(LiveSession s, MatchRecord record, string oppName, int oppKit, TeamTactic oppTactic, TeamTactic ownTactic, bool mirror, int division)
        {
            ui.CloseDialogIf(s.dialog); s.dialog = null;
            var friend = Entry(s.friendId, true);
            friend.teamName = oppName;
            FriendMatch.Record(friend, record, true);
            clubSaves.TrySave(club, out _);
            CloudSoon();

            s.phase = LivePhase.Playing; s.lastHeard = s.lastSent = Time.unscaledTime;
            s.link = new LiveLink { host = s.host };
            s.link.Changed = SendLiveState;
            s.playingSince = Time.unscaledTime; s.nextPingAt = 0f;
            ui.ReplayOwnTactic = ownTactic; ui.ReplayOppTactic = oppTactic;
            ui.ReplayOwnKit = TeamKits.Home(ClubSystem.ClubId); ui.ReplayOppKit = oppKit;
            ui.ReplayYouKit = 0; ui.ReplayTeamMode = true; ui.ReplayDivision = division;
            ui.ReplayOwnLabels = TeamLabels(club, clubMs, ClubSystem.ClubId, -1, null);
            ui.ReplayMirror = mirror; ui.ReplayLive = s.link;
            ui.ShowMatchReplay(record, club.player, club.myClub.name, () =>
            {
                if (live == s) { live = null; SendLive(s.friendId, new LiveMsg { t = LiveMsg.Leave, match = s.matchId }); }
                if (s.rebuildBox != null)
                {
                    try { s.rebuildBox(); clubSaves.TrySave(club, out _); CloudSoon(); }
                    catch (Exception e) { Debug.LogWarning("실시간 대전 기록 정리 실패: " + e.Message); }
                }
                ShowClubScreen();
                var data = SeasonSystem.ResultData(record, club, clubMs, null);
                data.label = "온라인 대전";
                ui.ShowMatchResult("온라인 대전 결과", data, null);
            });
        }

        // 상대의 상태: 투표를 반영하고, 시계가 벌어지면 조금 빠르게·느리게 해서 맞춤
        void OnLiveState(LiveMsg m)
        {
            if (live.phase != LivePhase.Playing || live.link == null || live.link.alone) return;
            live.link.theirSpeed = m.speed == 1 || m.speed == 2 ? m.speed : 0;
            live.link.theirSkip = m.skip;
            if (!live.host && m.at > 0 && live.pongs > 0)   // 초대한 쪽 엔진이 그 시각(내 시계로 바꿈)에 몇 걸음이었는지 → 경기 화면이 따라감
            { live.link.hostTick = m.tick; live.link.hostTickAt = m.at - live.offset; live.link.hostHolding = m.hold; }
            ui.LiveRemote(m.tick, m.checkTick, m.checkHash);   // 계산 비교 (기록만. 화면은 기준 상태로 맞춰짐)
            ui.LiveVotesChanged();
        }

        // 초대한 쪽: 미리 계산한 기준 상태를 경기 초반에 모두 보냄 (한 통에 두 개, 1초 간격). 실패한 것은 다시 보냄
        const float KeyGap = 1f;
        const int KeysPerMsg = 2;
        void SendLiveKeys(LiveSession s, float now)
        {
            if (s.pendingKeys == null || s.pendingKeys.Count == 0 || s.keysInFlight || now < s.nextKeyAt) return;
            int n = Mathf.Min(KeysPerMsg, s.pendingKeys.Count);
            if (n > 1 && FriendMatch.Pack(s.pendingKeys[0].state).Length > 4000) n = 1;   // 압축이 안 되면 한 통에 하나 (10KB 한도)
            var batch = s.pendingKeys.GetRange(0, n);
            s.pendingKeys.RemoveRange(0, n);
            var msg = new LiveMsg { t = LiveMsg.Keys, match = s.matchId, kt = new int[n], kg0 = new int[n], kg1 = new int[n], kd = new string[n], kend = new bool[n] };
            for (int i = 0; i < n; i++)
            {
                var k = batch[i];
                msg.kt[i] = k.tick; msg.kg0[i] = k.g0; msg.kg1[i] = k.g1; msg.kend[i] = k.end; msg.kd[i] = FriendMatch.Pack(k.state);
            }
            s.keysInFlight = true; s.nextKeyAt = now + KeyGap;
            _ = SendKeysAsync(s, msg, batch);
        }

        async Task SendKeysAsync(LiveSession s, LiveMsg msg, List<LiveKey> batch)
        {
            string error = await SendLiveAsync(s.friendId, msg);
            s.keysInFlight = false;
            if (error != null && live == s && s.pendingKeys != null) { s.pendingKeys.InsertRange(0, batch); s.nextKeyAt = Time.unscaledTime + 2f; }   // 잠시 뒤 다시
        }

        // 초대받은 쪽: 기준 상태를 받아 둠 (경기 화면이 그 걸음에 닿으면 덮어씀)
        void OnLiveKeys(LiveMsg m)
        {
            var s = live;
            if (s.host || s.link == null || m.kt == null || m.kd == null) return;
            for (int i = 0; i < m.kt.Length && i < m.kd.Length; i++)
            {
                var state = FriendMatch.Unpack(m.kd[i]);
                if (state == null) continue;
                var k = new LiveKey { tick = m.kt[i], g0 = m.kg0 != null && i < m.kg0.Length ? m.kg0[i] : 0, g1 = m.kg1 != null && i < m.kg1.Length ? m.kg1[i] : 0, state = state, end = m.kend != null && i < m.kend.Length && m.kend[i] };
                s.link.keys[k.tick] = k;
                if (k.end) s.link.finalKey = k;
            }
        }
    }
}
