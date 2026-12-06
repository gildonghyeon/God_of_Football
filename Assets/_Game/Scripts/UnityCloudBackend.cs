using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
#if GOF_CLOUD
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
#endif
namespace MyFootballCareer
{
    // 실제 서버: 구글 로그인 + Unity Cloud Save
    public static class CloudBackends
    {
        // 패키지가 없거나 지원하지 않는 기기(PC·안드로이드 말고)면 null: 로그인 버튼을 숨기고 지금처럼 플레이
        public static ICloudBackend Create()
        {
#if GOF_CLOUD && (UNITY_EDITOR || UNITY_STANDALONE || UNITY_ANDROID)
            return new UnityCloudBackend();
#else
            return null;
#endif
        }
    }

#if GOF_CLOUD
    class UnityCloudBackend : ICloudBackend, IOnlineBackend
    {
        const string Key = "football-save";
        const string Flag = "gof.cloud.google";
        CancellationTokenSource waiting;   // 브라우저 로그인을 기다리는 중

        public UnityCloudBackend()
        {
            if (Application.isMobilePlatform) CloudSync.SigningInText = "구글 계정을 골라 로그인을 마쳐 주세요.";
        }

        static IAuthenticationService Auth { get { return AuthenticationService.Instance; } }
        static bool Ready { get { return UnityServices.State == ServicesInitializationState.Initialized; } }
        public string PlayerId { get { return Ready ? Auth.PlayerId ?? "" : ""; } }
        public bool HasSession { get { return PlayerPrefs.GetInt(Flag, 0) == 1; } }

        static void Remember(bool on)
        {
            if (on) PlayerPrefs.SetInt(Flag, 1); else PlayerPrefs.DeleteKey(Flag);
            PlayerPrefs.Save();
        }

        static Task Init() { return Ready ? Task.CompletedTask : UnityServices.InitializeAsync(); }

        public Task EnsureAsync()
        {
            return Guard(async () =>
            {
                await Init();
                if (Auth.IsAuthorized) return;
                if (!HasSession || !Auth.SessionTokenExists) throw new CloudException(CloudErrorKind.Auth, "다시 로그인해 주세요.");
                await Auth.SignInAnonymouslyAsync(new SignInOptions { CreateAccount = false });   // 저장된 로그인으로 이어 감 (새 계정을 만들지 않음)
            });
        }

        public Task SignInAsync()
        {
            var mine = waiting = new CancellationTokenSource();
            return Guard(async () =>
            {
                await Init();
                mine.Token.ThrowIfCancellationRequested();
#if UNITY_ANDROID && !UNITY_EDITOR
                string idToken = await AndroidGoogleLogin.SignInAsync(mine.Token);   // 휴대폰: 구글 계정 고르는 창
#else
                string idToken = await GoogleLogin.SignInAsync(mine.Token);          // PC: 브라우저
#endif
                if (Auth.State != AuthenticationState.SignedOut) Auth.SignOut(true);
                await Auth.SignInWithGoogleAsync(idToken);
                if (mine.IsCancellationRequested) { Auth.SignOut(true); throw new OperationCanceledException(); }   // 그사이 취소함
                waiting = null;
                Remember(true);
            });
        }

        public void CancelSignIn()
        {
            var mine = waiting; waiting = null;
            if (mine != null) mine.Cancel();
        }

        public void SignOut()
        {
            CancelSignIn();
            Remember(false);
            if (Ready) Auth.SignOut(true);
            AndroidGoogleLogin.SignOut();   // 다음에 계정을 다시 고를 수 있게 (휴대폰만)
        }

        public async Task<CloudMeta> MetaAsync()
        {
            CloudMeta meta = null;
            await Guard(async () =>
            {
                try
                {
                    var f = await CloudSaveService.Instance.Files.Player.GetMetadataAsync(Key);
                    meta = new CloudMeta { writeLock = f.WriteLock, size = f.Size };
                }
                catch (CloudSaveException e) when (e.Reason == CloudSaveExceptionReason.NotFound) { }   // 아직 올린 적 없음
            });
            return meta;
        }

        public async Task<byte[]> LoadAsync()
        {
            byte[] data = null;
            await Guard(async () => { data = await CloudSaveService.Instance.Files.Player.LoadBytesAsync(Key); });
            return data;
        }

        public Task SaveAsync(byte[] data, string writeLock)
        {
            return Guard(() => CloudSaveService.Instance.Files.Player.SaveAsync(Key, data, new SaveOptions { WriteLock = writeLock }));
        }

        // ---------- 온라인 친구 대전 (공개 칸) ----------
        public Task PublishTeamAsync(string code, string teamJson)
        {
            return Guard(async () =>
            {
                await EnsureAsync();
                var data = new System.Collections.Generic.Dictionary<string, object> { { FriendMatch.CodeKey, code }, { FriendMatch.TeamKey, teamJson } };
                await CloudSaveService.Instance.Data.Player.SaveAsync(data,
                    new Unity.Services.CloudSave.Models.Data.Player.SaveOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicWriteAccessClassOptions()));
            });
        }

        public async Task<OnlineTeam> FindByCodeAsync(string code)
        {
            OnlineTeam found = null;
            await Guard(async () =>
            {
                await EnsureAsync();
                var query = new Unity.Services.CloudSave.Models.Query(
                    new System.Collections.Generic.List<Unity.Services.CloudSave.Models.FieldFilter>
                        { new Unity.Services.CloudSave.Models.FieldFilter(FriendMatch.CodeKey, code, Unity.Services.CloudSave.Models.FieldFilter.OpOptions.EQ, true) },
                    new System.Collections.Generic.HashSet<string> { FriendMatch.TeamKey }, 0, 5);
                System.Collections.Generic.List<Unity.Services.CloudSave.Models.EntityData> rows;
                try { rows = await CloudSaveService.Instance.Data.Player.QueryAsync(query, new Unity.Services.CloudSave.Models.Data.Player.QueryOptions()); }
                catch (CloudSaveException e) when (e.Reason != CloudSaveExceptionReason.NoInternetConnection && e.Reason != CloudSaveExceptionReason.TooManyRequests
                                                   && e.Reason != CloudSaveExceptionReason.ServiceUnavailable && e.Reason != CloudSaveExceptionReason.Unauthorized)
                {
                    Debug.LogError("친구 찾기 실패 (" + e.Reason + "): " + e.Message);   // 대시보드에 검색 색인(gofCode)이 없으면 여기로
                    throw new CloudException(CloudErrorKind.Setup, "친구 찾기 설정이 아직 끝나지 않았습니다.", e);
                }
                if (rows == null) return;
                foreach (var row in rows)
                {
                    if (row == null || row.Data == null) continue;
                    foreach (var item in row.Data)
                        if (item != null && item.Key == FriendMatch.TeamKey) { found = new OnlineTeam { playerId = row.Id, json = item.Value.GetAs<string>() }; return; }
                }
            });
            return found;
        }

        public async Task<string> LoadTeamAsync(string playerId)
        {
            string json = null;
            await Guard(async () =>
            {
                await EnsureAsync();
                var got = await CloudSaveService.Instance.Data.Player.LoadAsync(new System.Collections.Generic.HashSet<string> { FriendMatch.TeamKey },
                    new Unity.Services.CloudSave.Models.Data.Player.LoadOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicReadAccessClassOptions(playerId)));
                if (got != null && got.TryGetValue(FriendMatch.TeamKey, out var item) && item != null) json = item.Value.GetAs<string>();
            });
            return json;
        }

        // ---------- 친구 관계 (Unity Friends) ----------
        public event Action FriendsChanged;
        public event Action<string, LiveMsg> MessageReceived;   // 친구가 보낸 실시간 대전 메시지 (보낸 계정, 내용)
        public event Action<string, FriendStatus> PresenceChanged;   // 친구의 접속 상태가 바뀜
        string friendsFor;   // 친구 서비스를 준비한 계정 (다른 계정으로 바뀌면 다시)

        async Task EnsureFriends()
        {
            await EnsureAsync();
#if GOF_FRIENDS
            if (friendsFor == Auth.PlayerId) return;
            if (friendsFor != null) { friendsFor = Auth.PlayerId; return; }   // 이미 준비함: 다른 계정으로 로그인해도 서비스가 따라감 (목록은 새로 받음)
            try
            {
                await Unity.Services.Friends.FriendsService.Instance.InitializeAsync();
                if (friendsFor == null)
                {
                    Unity.Services.Friends.FriendsService.Instance.RelationshipAdded += _ => { var h = FriendsChanged; if (h != null) h(); };
                    Unity.Services.Friends.FriendsService.Instance.RelationshipDeleted += _ => { var h = FriendsChanged; if (h != null) h(); };
                    Unity.Services.Friends.FriendsService.Instance.MessageReceived += ev =>
                    {
                        LiveMsg m;
                        try { m = ev.GetAs<LiveMsg>(); } catch (Exception e) { Debug.LogWarning("친구 메시지를 읽지 못함: " + e.Message); return; }
                        var h = MessageReceived; if (h != null && m != null) h(ev.UserId, m);
                    };
                    Unity.Services.Friends.FriendsService.Instance.PresenceUpdated += ev =>
                    {
                        if (ev == null || ev.Presence == null) return;
                        var h = PresenceChanged; if (h != null) h(ev.ID, new FriendStatus { availability = (int)ev.Presence.Availability, lastSeen = Ticks(ev.Presence.LastSeen) });
                    };
                }
                friendsFor = Auth.PlayerId;
            }
            catch (Exception e) when (!(e is CloudException))
            {
                Debug.LogError("친구 서비스 준비 실패: " + e.GetType().Name + " " + e.Message);   // 대시보드에서 Friends를 켜지 않았으면 여기로
                throw new CloudException(CloudErrorKind.Setup, "친구 기능 설정이 아직 끝나지 않았습니다.", e);
            }
#else
            throw new CloudException(CloudErrorKind.Setup, "친구 기능이 없는 버전입니다.");
#endif
        }

        // 친구 서비스 일: 오류는 기록하고 게임이 아는 오류로
        async Task Friends(string what, Func<Task> work)
        {
            await Guard(async () =>
            {
                await EnsureFriends();
                try { await work(); }
                catch (Exception e) when (!(e is CloudException) && !(e is RequestFailedException))
                {
                    Debug.LogError("친구 " + what + " 실패: " + e.GetType().Name + " " + e.Message);
                    throw new CloudException(CloudErrorKind.Other, "친구 서버와 주고받지 못했습니다. 잠시 뒤 다시 해 주세요.", e);
                }
            });
        }

        public async Task<FriendLists> FriendListsAsync()
        {
            var lists = new FriendLists();
#if GOF_FRIENDS
            await Friends("목록", async () =>
            {
                var f = Unity.Services.Friends.FriendsService.Instance;
                await f.ForceRelationshipsRefreshAsync();
                foreach (var r in f.Friends)
                {
                    if (r == null || r.Member == null) continue;
                    lists.friends.Add(r.Member.Id);
                    var p = r.Member.Presence;
                    if (p != null) lists.status[r.Member.Id] = new FriendStatus { availability = (int)p.Availability, lastSeen = Ticks(p.LastSeen) };
                }
                foreach (var r in f.IncomingFriendRequests) if (r != null && r.Member != null) lists.incoming.Add(r.Member.Id);
                foreach (var r in f.OutgoingFriendRequests) if (r != null && r.Member != null) lists.outgoing.Add(r.Member.Id);
            });
#else
            await EnsureFriends();
#endif
            return lists;
        }

#if GOF_FRIENDS
        public Task AddFriendAsync(string playerId) { return Friends("요청", () => Unity.Services.Friends.FriendsService.Instance.AddFriendAsync(playerId)); }
        public Task DeclineAsync(string playerId) { return Friends("거절", () => Unity.Services.Friends.FriendsService.Instance.DeleteIncomingFriendRequestAsync(playerId)); }
        public Task CancelRequestAsync(string playerId) { return Friends("요청 취소", () => Unity.Services.Friends.FriendsService.Instance.DeleteOutgoingFriendRequestAsync(playerId)); }
        public Task RemoveFriendAsync(string playerId) { return Friends("삭제", () => Unity.Services.Friends.FriendsService.Instance.DeleteFriendAsync(playerId)); }
        public Task SendAsync(string playerId, LiveMsg message) { return Friends("메시지", () => Unity.Services.Friends.FriendsService.Instance.MessageAsync(playerId, message)); }
        public Task StartListeningAsync() { return Guard(EnsureFriends); }
        public Task SetStatusAsync(int availability) { return Friends("상태", () => Unity.Services.Friends.FriendsService.Instance.SetPresenceAvailabilityAsync((Unity.Services.Friends.Models.Availability)availability)); }
        static long Ticks(DateTime t) { return t.Year < 2000 ? 0L : (t.Kind == DateTimeKind.Local ? t.ToUniversalTime() : t).Ticks; }
#else
        public Task SendAsync(string playerId, LiveMsg message) { return EnsureFriends(); }
        public Task StartListeningAsync() { return EnsureFriends(); }
        public Task SetStatusAsync(int availability) { return EnsureFriends(); }
        public Task AddFriendAsync(string playerId) { return EnsureFriends(); }
        public Task DeclineAsync(string playerId) { return EnsureFriends(); }
        public Task CancelRequestAsync(string playerId) { return EnsureFriends(); }
        public Task RemoveFriendAsync(string playerId) { return EnsureFriends(); }
#endif

        // Unity 오류를 게임이 아는 오류로
        static async Task Guard(Func<Task> work)
        {
            try { await work(); }
            catch (CloudException) { throw; }
            catch (CloudSaveException e)
            {
                switch (e.Reason)
                {
                    case CloudSaveExceptionReason.Conflict: throw new CloudException(CloudErrorKind.Conflict, "다른 기기에서 먼저 저장했습니다.", e);
                    case CloudSaveExceptionReason.NoInternetConnection: throw new CloudException(CloudErrorKind.Offline, "인터넷에 연결되지 않았습니다. 나중에 다시 시도합니다.", e);
                    case CloudSaveExceptionReason.TooManyRequests:
                    case CloudSaveExceptionReason.ServiceUnavailable: throw new CloudException(CloudErrorKind.Busy, "서버가 바쁩니다. 나중에 다시 시도합니다.", e);
                    case CloudSaveExceptionReason.Unauthorized:
                    case CloudSaveExceptionReason.AccessTokenMissing:
                    case CloudSaveExceptionReason.PlayerIdMissing: throw new CloudException(CloudErrorKind.Auth, "다시 로그인해 주세요.", e);
                    default: throw new CloudException(CloudErrorKind.Other, "클라우드 저장 오류 (" + e.Reason + ")", e);
                }
            }
            catch (ServicesInitializationException e) { throw new CloudException(CloudErrorKind.Setup, "온라인 설정이 아직 끝나지 않았습니다.", e); }
            catch (RequestFailedException e)
            {
                if (e.ErrorCode == AuthenticationErrorCodes.InvalidSessionToken || e.ErrorCode == AuthenticationErrorCodes.ClientNoActiveSession) throw new CloudException(CloudErrorKind.Auth, "다시 로그인해 주세요.", e);
                if (e.ErrorCode == AuthenticationErrorCodes.InvalidProvider) throw new CloudException(CloudErrorKind.Setup, "로그인 설정이 아직 끝나지 않았습니다.", e);
                if (e.ErrorCode == CommonErrorCodes.TransportError || e.ErrorCode == CommonErrorCodes.Timeout) throw new CloudException(CloudErrorKind.Offline, "인터넷에 연결되지 않았습니다. 나중에 다시 시도합니다.", e);
                throw new CloudException(CloudErrorKind.Other, "로그인 서버 오류 (" + e.ErrorCode + ")", e);
            }
        }
    }
#endif
}
