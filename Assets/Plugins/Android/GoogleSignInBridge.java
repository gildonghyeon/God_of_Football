package com.godoffootball.login;

import android.app.Activity;
import android.os.CancellationSignal;
import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.NoCredentialException;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import androidx.core.content.ContextCompat;
import java.util.concurrent.Executor;

// 휴대폰 구글 로그인 (안드로이드 Credential Manager)
// 구글 계정 고르는 창을 띄우고, 구글이 서명한 신분 확인 글(id token)만 게임에 돌려줍니다. 이메일·비밀번호는 받지 않습니다.
// 웹 클라이언트 ID는 빌드할 때 strings.xml의 gof_web_client_id 에 넣습니다 (TestBuild).
public class GoogleSignInBridge {
    public interface Callback { void onResult(String idToken, String error); }

    static CancellationSignal running;

    public static void signIn(final Activity activity, final Callback callback) {
        activity.runOnUiThread(new Runnable() { public void run() { start(activity, callback); } });
    }

    public static void cancel() {
        CancellationSignal c = running; running = null;
        if (c != null) c.cancel();
    }

    // 다음 로그인 때 계정을 다시 고를 수 있게
    public static void signOut(final Activity activity) {
        activity.runOnUiThread(new Runnable() { public void run() {
            try {
                CredentialManager.create(activity).clearCredentialStateAsync(new ClearCredentialStateRequest(), null, ContextCompat.getMainExecutor(activity),
                    new CredentialManagerCallback<Void, ClearCredentialException>() {
                        public void onResult(Void r) { }
                        public void onError(ClearCredentialException e) { }
                    });
            } catch (Throwable t) { }
        } });
    }

    static void start(final Activity activity, final Callback callback) {
        try {
            int id = activity.getResources().getIdentifier("gof_web_client_id", "string", activity.getPackageName());
            String clientId = id != 0 ? activity.getString(id) : "";
            if (clientId == null || clientId.length() == 0) { callback.onResult(null, "setup:no client id"); return; }

            GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(clientId).build();
            GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
            final CancellationSignal signal = new CancellationSignal();
            running = signal;
            Executor main = ContextCompat.getMainExecutor(activity);
            CredentialManager.create(activity).getCredentialAsync(activity, request, signal, main,
                new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                    public void onResult(GetCredentialResponse response) {
                        if (running == signal) running = null;
                        Credential c = response.getCredential();
                        if (c instanceof CustomCredential && GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(c.getType())) {
                            try { callback.onResult(GoogleIdTokenCredential.createFrom(c.getData()).getIdToken(), null); }
                            catch (Throwable t) { callback.onResult(null, "other:" + t.getClass().getSimpleName() + " " + t.getMessage()); }
                        } else callback.onResult(null, "other:unexpected credential " + c.getType());
                    }

                    public void onError(GetCredentialException e) {
                        if (running == signal) running = null;
                        String kind = e instanceof GetCredentialCancellationException ? "cancel" : e instanceof NoCredentialException ? "nocredential" : "other";
                        callback.onResult(null, kind + ":" + e.getType() + " " + e.getMessage());
                    }
                });
        } catch (Throwable t) {
            callback.onResult(null, "other:" + t.getClass().getSimpleName() + " " + t.getMessage());
        }
    }
}
