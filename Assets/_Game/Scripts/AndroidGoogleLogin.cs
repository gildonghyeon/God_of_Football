using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace MyFootballCareer
{
    // 휴대폰용 구글 로그인: Plugins/Android/GoogleSignInBridge.java 를 불러 구글 계정 고르는 창을 띄우고 id token만 받습니다.
    // 실패 이유는 오류 기록(설정 탭)에 남겨 개발자가 볼 수 있게 합니다. 토큰 자체는 기록하지 않습니다.
    public static class AndroidGoogleLogin
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const string Bridge = "com.godoffootball.login.GoogleSignInBridge";

        class Reply : AndroidJavaProxy
        {
            readonly TaskCompletionSource<string> done;
            public Reply(TaskCompletionSource<string> done) : base(Bridge + "$Callback") { this.done = done; }

            // 자바에서 부름 (안드로이드 화면 스레드)
            void onResult(string idToken, string error)
            {
                if (!string.IsNullOrEmpty(idToken)) { done.TrySetResult(idToken); return; }
                error = error ?? "other:";
                if (error.StartsWith("cancel", StringComparison.Ordinal)) { done.TrySetCanceled(); return; }
                Debug.LogError("구글 로그인 실패: " + error);
                if (error.StartsWith("setup", StringComparison.Ordinal)) done.TrySetException(new CloudException(CloudErrorKind.Setup, "구글 로그인 설정이 아직 끝나지 않았습니다."));
                else if (error.StartsWith("nocredential", StringComparison.Ordinal)) done.TrySetException(new CloudException(CloudErrorKind.Other, "이 휴대폰에 구글 계정이 없거나 로그인을 쓸 수 없습니다."));
                else done.TrySetException(new CloudException(CloudErrorKind.Other, "구글 로그인을 마치지 못했습니다."));
            }
        }

        static AndroidJavaObject Activity()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        public static async Task<string> SignInAsync(CancellationToken cancel)
        {
            var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (var bridge = new AndroidJavaClass(Bridge))
            using (var activity = Activity())
                bridge.CallStatic("signIn", activity, new Reply(done));
            using (cancel.Register(() => { using (var b = new AndroidJavaClass(Bridge)) b.CallStatic("cancel"); done.TrySetCanceled(); }))
                return await done.Task;
        }

        public static void SignOut()
        {
            try
            {
                using (var bridge = new AndroidJavaClass(Bridge))
                using (var activity = Activity())
                    bridge.CallStatic("signOut", activity);
            }
            catch (Exception e) { Debug.LogWarning("구글 로그아웃 정리 실패: " + e.Message); }
        }
#else
        public static Task<string> SignInAsync(CancellationToken cancel) { throw new CloudException(CloudErrorKind.Setup, "휴대폰에서만 쓰는 로그인입니다."); }
        public static void SignOut() { }
#endif
    }
}
