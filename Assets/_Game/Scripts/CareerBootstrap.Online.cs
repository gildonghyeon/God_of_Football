using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
namespace MyFootballCareer
{
    // 게임 흐름: 나만의 팀 '온라인' 탭 (친구 코드, 친구 추가, 친구 대전)
    public partial class CareerBootstrap
    {
        ICloudBackend cloudBackend;     // 로그인한 계정 번호
        IOnlineBackend onlineBackend;   // 공개 팀 올리기·친구 찾기 (지원하지 않으면 null)
        bool onlineBusy;                // 친구 찾기·대전 준비 중 (버튼을 막음)
        bool publishing;
        bool onlineShown;               // 온라인 탭이 마지막으로 로그인 상태로 그려졌는지
        string onlineMessage = "";

        void WireOnline()
        {
            ui.OnlineViewSource = OnlineViewNow;
            ui.OnOnlineOpen = () => { _ = PublishTeam(); };
            ui.OnFriendFind = code => { _ = FindFriend(code); };
            ui.OnFriendPlay = id => { _ = PlayFriend(id); };
            ui.OnFriendRemove = RemoveFriend;
        }

        bool OnlineReady { get { return cloud != null && cloud.Connected && onlineBackend != null && cloudBackend != null && !string.IsNullOrEmpty(cloudBackend.PlayerId); } }
        string MyFriendCode { get { return cloudBackend != null ? FriendMatch.CodeFor(cloudBackend.PlayerId) : ""; } }

        OnlineView OnlineViewNow()
        {
            var v = new OnlineView { available = cloud != null && onlineBackend != null, signedIn = OnlineReady, busy = onlineBusy, message = onlineMessage };
            if (!v.signedIn || club == null) return v;
            v.code = MyFriendCode;
            if (club.friends == null) club.friends = new System.Collections.Generic.List<FriendEntry>();
            var list = new System.Collections.Generic.List<FriendEntry>(club.friends);
            list.Sort((a, b) => b.lastPlayed.CompareTo(a.lastPlayed));   // 최근에 겨룬 친구부터
            foreach (var f in list)
                v.friends.Add(new FriendRowView
                {
                    playerId = f.playerId, teamName = f.teamName, kitIndex = TeamKits.Friend(f.kit),
                    record = f.w + "승 " + f.d + "무 " + f.l + "패 · 득점 " + f.gf + " · 실점 " + f.ga,
                    recent = f.recent != null && f.recent.Count > 0 ? "최근 " + string.Join(", ", f.recent) : "아직 겨루지 않았습니다"
                });
            return v;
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

        // 내 팀(주전 11명·전술·유니폼)을 공개로 올림. 지난번과 같으면 올리지 않음
        async Task PublishTeam(bool force = false)
        {
            if (!OnlineReady || club == null || publishing) return;
            var team = FriendMatch.Build(club, clubMs);
            string key = "gof.pubteam." + cloudBackend.PlayerId, hash = Hash(FriendMatch.Fingerprint(team));
            if (!force && PlayerPrefs.GetString(key, "") == hash) { if (onlineMessage.Length == 0) onlineMessage = "친구가 내 코드로 지금 팀과 겨룰 수 있습니다."; return; }
            publishing = true;
            onlineMessage = "내 팀 정보를 올리는 중...";
            ui.RefreshOnline();
            try
            {
                await onlineBackend.PublishTeamAsync(MyFriendCode, FriendMatch.ToJson(team));
                PlayerPrefs.SetString(key, hash); PlayerPrefs.Save();
                onlineMessage = "친구가 내 코드로 지금 팀과 겨룰 수 있습니다.";
            }
            catch (Exception e) { onlineMessage = "내 팀 정보를 올리지 못했습니다. " + Why(e); }
            finally { publishing = false; }
            ui.RefreshOnline();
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
            bool already = club.friends.Exists(f => f.playerId == found.playerId);
            if (!already && club.friends.Count >= FriendMatch.MaxFriends) { ui.ShowPopup("친구 목록이 가득 찼습니다", "친구는 " + FriendMatch.MaxFriends + "명까지입니다. 한 명을 삭제한 뒤 추가해 주세요.", 80f); return; }
            string id = found.playerId;
            ui.ShowFriendFound(team, TeamKits.Friend(team.kit), already, () => AddFriend(id, code, team));
        }

        void AddFriend(string playerId, string code, PublicTeam team)
        {
            if (club == null || club.friends.Exists(f => f.playerId == playerId)) return;
            club.friends.Add(new FriendEntry { playerId = playerId, code = code, teamName = team.name, kit = team.kit, lastPlayed = DateTime.UtcNow.Ticks });
            clubSaves.TrySave(club, out _);
            CloudSoon();
            ui.RefreshOnline();
            ui.SetStatus(team.name + "을(를) 친구로 추가했습니다.");
        }

        void RemoveFriend(string playerId)
        {
            if (club == null) return;
            club.friends.RemoveAll(f => f.playerId == playerId);
            clubSaves.TrySave(club, out _);
            CloudSoon();
            ui.RefreshOnline();
        }

        // 친구 대전: 친구의 지금 팀을 받아 내 기기에서 경기 (보상 없음, 친구별 전적만)
        async Task PlayFriend(string playerId)
        {
            if (!OnlineReady || club == null || onlineBusy || ui.IsMatchPlaying) return;
            var friend = club.friends.Find(f => f.playerId == playerId);
            if (friend == null) return;
            onlineBusy = true; ui.RefreshOnline();
            await PublishTeam();   // 친구도 내 최신 팀과 겨루도록 (실패해도 경기는 함)
            PublicTeam team = null; string error = null;
            try { team = FriendMatch.Parse(await onlineBackend.LoadTeamAsync(playerId)); }
            catch (Exception e) { error = Why(e); }
            onlineBusy = false;
            if (!inClub || club == null || ui.IsMatchPlaying) return;
            if (error != null || team == null)
            {
                ui.RefreshOnline();
                ui.ShowPopup("친구 팀을 불러오지 못했습니다", error ?? "친구가 아직 팀을 올리지 않았거나 지웠습니다.", 80f);
                return;
            }
            friend.teamName = team.name; friend.kit = team.kit;
            ClubSystem.ApplyRoster(club, clubMs, baseTeams);
            int seed = new System.Random().Next();
            var record = FriendMatch.Play(club, clubMs, settings, team, seed);
            if (record == null) { ui.RefreshOnline(); ui.SetStatus("경기를 할 수 없습니다."); return; }
            FriendMatch.Record(friend, record);
            clubSaves.TrySave(club, out _);
            CloudSoon();

            var own = clubMs.FindTeam(ClubSystem.ClubId);
            ui.ReplayOwnTactic = TacticSystem.Of(own); ui.ReplayOppTactic = team.Tactic;
            ui.ReplayOwnKit = TeamKits.Home(ClubSystem.ClubId); ui.ReplayOppKit = TeamKits.Friend(team.kit);
            ui.ReplayYouKit = 0; ui.ReplayTeamMode = true;
            ui.ReplayOwnLabels = TeamLabels(club, clubMs, ClubSystem.ClubId, -1, null);
            ui.ReplayOwnNames = TeamNames(club, clubMs, ClubSystem.ClubId); ui.ReplayOppNames = FriendMatch.Names(team);
            string friendName = team.name;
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
