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
    class UnityCloudBackend : ICloudBackend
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
