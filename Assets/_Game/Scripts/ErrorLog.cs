using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace MyFootballCareer
{
    // 테스트용 오류 기록: 게임 중에 난 오류를 이 기기에만 남겨 두고, 설정 탭에서 복사해 개발자에게 보낼 수 있게 합니다.
    // 스스로 어디로도 보내지 않습니다. 선수 이름·계정·저장 내용은 담지 않습니다.
    public static class ErrorLog
    {
        const int MaxChars = 12000;
        static string path;
        static string last = "";
        static int count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start()
        {
            path = Path.Combine(Application.persistentDataPath, "error-log.txt");
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (Application.isEditor || (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)) return;
            string key = message + stack;
            if (key == last || count >= 60) return;   // 같은 오류가 이어지면 한 번만, 한 번 켤 때 60개까지
            last = key; count++;
            try
            {
                string old = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
                string text = old + DateTime.Now.ToString("MM-dd HH:mm:ss") + " [" + Application.version + "] " + message + "\n" + stack + "\n";
                if (text.Length > MaxChars) text = text.Substring(text.Length - MaxChars);
                File.WriteAllText(path, text, Encoding.UTF8);
            }
            catch { }   // 기록하지 못해도 게임은 계속
        }

        // 개발자에게 보낼 글 (버전, 기기 종류, 오류)
        public static string Report()
        {
            string log = "";
            try { if (path != null && File.Exists(path)) log = File.ReadAllText(path, Encoding.UTF8); } catch { }
            return "God of Football " + Application.version + "\n" + SystemInfo.deviceModel + " · " + SystemInfo.operatingSystem + " · " + Screen.width + "x" + Screen.height
                + "\n\n" + (log.Length > 0 ? log : "기록된 오류가 없습니다.");
        }
    }
}
