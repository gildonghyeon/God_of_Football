using System;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 계정 창에 보여 줄 데이터 (null인 동작은 버튼을 만들지 않음)
    public class AccountView
    {
        public string title, message, last;
        public bool signedIn, working;
        public Action signIn, cancel, upload, choose, signOut;
    }

    // 저장 고르기 창의 한쪽
    public class CloudSideView { public string title, saved, career = "-", club = "-"; public bool exists; }

    // 로그인·클라우드 저장 창
    public partial class CareerPrototypeUI
    {
        GameObject accountOverlay; RectTransform accountBody;
        public bool DialogOpen { get { return overlay != null; } }
        public bool AccountOpen { get { return overlay != null && overlay == accountOverlay; } }

        public Action OnSettingsAccount;               // 시작 화면과 설정 탭의 버튼 (로그인했으면 로그아웃, 아니면 로그인)
        public Func<string> SettingsAccountText;
        public Func<bool> IsSignedIn;
        public Func<bool> NeedsChoice;
        Text settingsAccountText; Button settingsAccountButton, chooseButton; string signInLabel = "로그인";

        // 시작 화면과 설정 탭의 로그인/로그아웃 버튼을 지금 상태로
        public void RefreshSettingsAccount()
        {
            if (settingsAccountText != null && SettingsAccountText != null) settingsAccountText.text = SettingsAccountText();
            if (settingsAccountButton != null && IsSignedIn != null) settingsAccountButton.GetComponentInChildren<Text>(true).text = IsSignedIn() ? "로그아웃" : signInLabel;
            if (chooseButton != null) chooseButton.gameObject.SetActive(NeedsChoice != null && NeedsChoice());
        }

        void AccountButton(Transform parent)
        {
            if (OnAccount == null) return;
            chooseButton = PixelButton("저장 고르기", () => { if (OnAccount != null) OnAccount(); }, parent, 68f);   // 이 기기와 클라우드가 다를 때만 보임
            SignButton(parent);
        }

        // 로그인/로그아웃 버튼 (처음 화면, 시작 화면)
        void SignButton(Transform parent)
        {
            if (OnAccount == null) return;
            settingsAccountText = null; signInLabel = "로그인";
            settingsAccountButton = PixelButton("", () => { if (OnSettingsAccount != null) OnSettingsAccount(); }, parent, 64f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
            RefreshSettingsAccount();
        }

        void CloudLine(Transform parent, string text, int size, float height, Color color)
        {
            var t = TextNode(text, parent, size); Height(t.gameObject, height); t.color = color;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 12; t.resizeTextMaxSize = size;
        }

        public void ShowAccount(AccountView v)
        {
            if (AccountOpen)   // 열려 있으면 내용만 바꿈 (창이 번쩍이지 않게)
                foreach (Transform child in accountBody) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            else
            {
                var dialog = BuildDialog("계정 · 클라우드 저장", "", 0f);
                accountOverlay = overlay;
                accountBody = NewRect("AccountBody", dialog);
                ConfigureStack(accountBody.gameObject, 0, 0, 0, 0, 8);
            }
            Transform inner = accountBody;
            CloudLine(inner, v.title, 26, 40f, PixelTheme.Accent);
            if (!string.IsNullOrEmpty(v.message)) CloudLine(inner, v.message, 20, 64f, PixelTheme.Text);
            if (!string.IsNullOrEmpty(v.last)) CloudLine(inner, v.last, 18, 30f, PixelTheme.TextDim);
            if (v.signIn != null)
            {
                CloudLine(inner, "로그인하면 선수 키우기와 나만의 팀 저장을 클라우드에도 올립니다. 로그인하지 않아도 지금처럼 할 수 있습니다.", 19, 84f, PixelTheme.TextDim);
                CloudLine(inner, (Application.isMobilePlatform ? "구글 계정 고르는 창이 뜨면" : "브라우저가 열리면") + " 구글 계정을 고르세요. 게임은 이메일이나 비밀번호를 받지 않습니다.", 19, 56f, PixelTheme.TextDim);
                PixelButton("구글 계정으로 로그인", () => v.signIn(), inner, 80f);
            }
            if (v.choose != null) PixelButton("저장 고르기", () => v.choose(), inner, 76f);
            if (v.upload != null) PixelButton("지금 올리기", () => v.upload(), inner, 72f);
            if (v.cancel != null) PixelButton("로그인 취소", () => v.cancel(), inner, 72f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
            if (v.signOut != null) PixelButton("로그아웃", () => v.signOut(), inner, 64f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
            PixelButton("닫기", () => CloseDialog(), inner, 64f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
        }

        // 이 기기와 클라우드 중 고르기 (고르지 않은 쪽도 이 기기에 남음)
        public void ShowCloudChoice(CloudSideView device, CloudSideView cloud, Action useDevice, Action useCloud)
        {
            var inner = BuildDialog("어느 저장으로 할까요?", device.exists && cloud.exists ? "이 기기와 클라우드의 저장이 다릅니다. 고르지 않은 저장도 이 기기에 사본으로 남습니다."
                : cloud.exists ? "클라우드에 저장이 있습니다. 불러와 이어서 할 수 있습니다." : "이 기기의 저장은 다른 계정에서 쓰던 것입니다. 이 계정에 올릴까요?", 72f, 20);
            foreach (var s in new[] { device, cloud })
            {
                CloudLine(inner, s.title, 24, 38f, PixelTheme.Accent);
                CloudLine(inner, s.saved, 18, 28f, PixelTheme.TextDim);
                if (!s.exists) continue;
                CloudLine(inner, "선수 키우기   " + s.career, 20, 34f, PixelTheme.Text);
                CloudLine(inner, "나만의 팀   " + s.club, 20, 34f, PixelTheme.Text);
            }
            if (useDevice != null) PixelButton(cloud.exists ? "이 기기 저장으로 계속" : "이 계정에 올리기", () => { CloseDialog(); useDevice(); }, inner, 76f);
            if (useCloud != null) PixelButton("클라우드 저장 불러오기", () => { CloseDialog(); useCloud(); }, inner, 76f, PixelTheme.AccentFill, PixelTheme.Accent);
            PixelButton("나중에 고르기", () => CloseDialog(), inner, 68f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
        }
    }
}
