using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
namespace MyFootballCareer
{
    // PC용 구글 로그인: 브라우저에서 구글 계정을 고르면, 이 컴퓨터 안(127.0.0.1)에서만 열린 주소로 확인 코드를 받아 구글에 바로 물어봅니다.
    // 구글에 요청하는 것은 '누구인지'(openid)뿐입니다. 이메일·이름·비밀번호는 게임이 받지 않습니다.
    // 구글 앱 정보는 공개 저장소에 올리지 않는 프로젝트의 Local/google-oauth.local.json (구글 클라우드에서 받은 '웹 애플리케이션' 파일)에서 읽습니다.
    // PC로 빌드하면 게임 데이터 폴더에 함께 복사되고(TestBuild), 휴대폰 앱에는 공개 값인 client_id만 들어갑니다.
    public static class GoogleLogin
    {
        const string AuthUrl = "https://accounts.google.com/o/oauth2/v2/auth";
        const string TokenUrl = "https://oauth2.googleapis.com/token";
        static string ConfigPath
        {
            get { return Application.isEditor ? Path.Combine(Application.dataPath, "..", "Local", "google-oauth.local.json") : Path.Combine(Application.dataPath, "google-oauth.json"); }
        }

        // '웹 애플리케이션' 클라이언트: 휴대폰과 같은 클라이언트라 같은 구글 계정이면 PC·휴대폰이 같은 Unity 계정이 됨.
        // 구글 콘솔의 승인된 리디렉션 URI에 http://localhost:53682/callback 를 넣어야 함 (주소가 정해져 있어야 해서 포트 고정)
        public const int WebPort = 53682;

        [Serializable] class Config { public Client web, installed; }
        [Serializable] class Client { public string client_id, client_secret; }
        [Serializable] class TokenReply { public string id_token, error; }

        // 로그인해서 구글이 서명한 신분 확인 글(id token)을 받음
        public static async Task<string> SignInAsync(CancellationToken cancel)
        {
            Client client = null; bool web = false;
            if (File.Exists(ConfigPath))
            {
                try
                {
                    var c = JsonUtility.FromJson<Config>(File.ReadAllText(ConfigPath));
                    if (c != null && c.web != null && !string.IsNullOrEmpty(c.web.client_id)) { client = c.web; web = true; }
                    else if (c != null) client = c.installed;   // 예전 '데스크톱 앱' 파일
                }
                catch (ArgumentException) { }
            }
            if (client == null || string.IsNullOrEmpty(client.client_id)) throw new CloudException(CloudErrorKind.Setup, "구글 로그인 설정이 아직 끝나지 않았습니다.");

            string verifier = RandomText(48), state = RandomText(24);
            using (var listener = web ? new LoopbackListener(state, WebPort, "localhost") : new LoopbackListener(state))
            {
                string redirect = listener.RedirectUri;
                Application.OpenURL(AuthUrl + "?response_type=code&scope=openid&prompt=select_account"
                    + "&client_id=" + Uri.EscapeDataString(client.client_id) + "&redirect_uri=" + Uri.EscapeDataString(redirect)
                    + "&state=" + state + "&code_challenge=" + Challenge(verifier) + "&code_challenge_method=S256");
                string code = await listener.WaitAsync(cancel);
                cancel.ThrowIfCancellationRequested();
                return await Exchange(client, code, verifier, redirect, cancel);
            }
        }

        static async Task<string> Exchange(Client client, string code, string verifier, string redirect, CancellationToken cancel)
        {
            var form = new WWWForm();
            form.AddField("grant_type", "authorization_code");
            form.AddField("code", code);
            form.AddField("client_id", client.client_id);
            if (!string.IsNullOrEmpty(client.client_secret)) form.AddField("client_secret", client.client_secret);
            form.AddField("code_verifier", verifier);
            form.AddField("redirect_uri", redirect);
            using (var request = UnityWebRequest.Post(TokenUrl, form))
            {
                request.timeout = 20;
                var done = new TaskCompletionSource<bool>();
                request.SendWebRequest().completed += _ => done.TrySetResult(true);
                await done.Task;
                cancel.ThrowIfCancellationRequested();
                if (request.result == UnityWebRequest.Result.ConnectionError) throw new CloudException(CloudErrorKind.Offline, "인터넷에 연결되지 않았습니다.");
                TokenReply reply = null;
                try { reply = JsonUtility.FromJson<TokenReply>(request.downloadHandler.text); } catch (ArgumentException) { }
                if (reply == null || string.IsNullOrEmpty(reply.id_token))
                    throw new CloudException(CloudErrorKind.Other, "구글 로그인을 마치지 못했습니다" + (reply != null && !string.IsNullOrEmpty(reply.error) ? " (" + reply.error + ")" : "") + ".");
                return reply.id_token;
            }
        }

        public static string RandomText(int bytes)
        {
            var b = new byte[bytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            return Base64Url(b);
        }

        public static string Challenge(string verifier)
        {
            using (var sha = SHA256.Create()) return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        }

        static string Base64Url(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
    }

    // 브라우저가 로그인 결과를 돌려주는 주소 (이 컴퓨터에서만 접속 가능, 포트는 그때그때 빈 것). state가 맞는 요청만 받음
    public sealed class LoopbackListener : IDisposable
    {
        readonly List<TcpListener> tcps = new List<TcpListener>();
        readonly string state;
        readonly TaskCompletionSource<string> result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        volatile bool closed;

        public string RedirectUri { get; private set; }

        // port 0: 빈 포트 아무거나 (데스크톱 앱 클라이언트). host "localhost": 브라우저가 ::1로 올 수도 있어 IPv6에서도 받음
        public LoopbackListener(string state, int port = 0, string host = "127.0.0.1")
        {
            this.state = state;
            var tcp = new TcpListener(IPAddress.Loopback, port);
            try { tcp.Start(); }
            catch (SocketException e)
            {
                throw new CloudException(CloudErrorKind.Other, port != 0 ? "로그인 결과를 받을 포트(" + port + ")를 다른 프로그램이 쓰고 있습니다." : "로그인 결과를 받을 준비를 하지 못했습니다.", e);
            }
            tcps.Add(tcp);
            port = ((IPEndPoint)tcp.LocalEndpoint).Port;
            if (host == "localhost" && Socket.OSSupportsIPv6)
            {
                var v6 = new TcpListener(IPAddress.IPv6Loopback, port);
                try { v6.Start(); tcps.Add(v6); } catch (SocketException) { }   // 안 되면 IPv4만
            }
            RedirectUri = "http://" + host + ":" + port + "/callback";
            foreach (var t in tcps) { var listener = t; _ = Task.Run(() => Accept(listener)); }   // 게임 창이 뒤에 있어도 브라우저에 바로 답하도록 다른 스레드에서
        }

        public async Task<string> WaitAsync(CancellationToken cancel, int timeoutSeconds = 300)
        {
            using (var timer = new CancellationTokenSource())
            using (cancel.Register(() => result.TrySetCanceled()))
            {
                var late = Task.Delay(timeoutSeconds * 1000, timer.Token);
                if (await Task.WhenAny(result.Task, late) != result.Task) throw new CloudException(CloudErrorKind.Other, "로그인 시간이 지났습니다. 다시 시도해 주세요.");
                timer.Cancel();
                return await result.Task;
            }
        }

        public void Dispose() { closed = true; foreach (var t in tcps) t.Stop(); result.TrySetCanceled(); }

        async Task Accept(TcpListener tcp)
        {
            while (!closed)
            {
                TcpClient client;
                try { client = await tcp.AcceptTcpClientAsync().ConfigureAwait(false); }
                catch (Exception) { return; }   // 닫힘
                _ = Handle(client);             // 브라우저가 빈 연결을 먼저 열기도 해서 서로 기다리지 않게
            }
        }

        async Task Handle(TcpClient client)
        {
            try
            {
                using (client)
                using (var kill = new Timer(_ => client.Close(), null, 10000, Timeout.Infinite))
                {
                    var stream = client.GetStream();
                    string line = await ReadLine(stream).ConfigureAwait(false);
                    var parts = line.Split(' ');
                    string target = parts.Length > 1 && parts[0] == "GET" ? parts[1] : "";
                    var query = target.StartsWith("/callback?", StringComparison.Ordinal) ? Parse(target.Substring(10)) : null;
                    string body, code = null; CloudException error = null;
                    if (query == null || !query.TryGetValue("state", out var got) || got != state) body = "이 주소는 게임 로그인에만 쓰입니다.";
                    else if (query.TryGetValue("code", out code) && code.Length > 0) body = "로그인했습니다. 이 창을 닫고 게임으로 돌아가 주세요.";
                    else
                    {
                        query.TryGetValue("error", out var reason);
                        error = new CloudException(CloudErrorKind.Other, reason == "access_denied" ? "구글 로그인을 취소했습니다." : "구글 로그인을 하지 못했습니다.");
                        body = "로그인하지 않았습니다. 이 창을 닫고 게임으로 돌아가 주세요.";
                    }
                    byte[] html = Encoding.UTF8.GetBytes("<!doctype html><html lang=ko><meta charset=utf-8><title>God of Football</title><body style=\"font-family:sans-serif;text-align:center;padding-top:20vh\"><h2>" + body + "</h2></body></html>");
                    byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nContent-Length: " + html.Length + "\r\nConnection: close\r\n\r\n");
                    try
                    {
                        await stream.WriteAsync(head, 0, head.Length).ConfigureAwait(false);
                        await stream.WriteAsync(html, 0, html.Length).ConfigureAwait(false);
                        await stream.FlushAsync().ConfigureAwait(false);
                    }
                    finally
                    {
                        if (error != null) result.TrySetException(error); else if (!string.IsNullOrEmpty(code)) result.TrySetResult(code);
                    }
                }
            }
            catch (Exception) { }   // 엉뚱한 연결 하나가 잘못돼도 계속 기다림
        }

        // 요청의 첫 줄을 읽고, 나머지 머리말은 끝(빈 줄)까지 읽어 버림
        static async Task<string> ReadLine(Stream stream)
        {
            var buffer = new byte[2048]; var text = new StringBuilder();
            while (text.Length < 16384)
            {
                int n = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                if (n <= 0) break;
                text.Append(Encoding.ASCII.GetString(buffer, 0, n));
                if (text.ToString().IndexOf("\r\n\r\n", StringComparison.Ordinal) >= 0) break;
            }
            string all = text.ToString();
            int end = all.IndexOf("\r\n", StringComparison.Ordinal);
            return end >= 0 ? all.Substring(0, end) : "";
        }

        static Dictionary<string, string> Parse(string query)
        {
            var map = new Dictionary<string, string>();
            foreach (string pair in query.Split('&'))
            {
                int i = pair.IndexOf('=');
                if (i > 0) map[Uri.UnescapeDataString(pair.Substring(0, i))] = Uri.UnescapeDataString(pair.Substring(i + 1).Replace('+', ' '));
            }
            return map;
        }
    }
}
