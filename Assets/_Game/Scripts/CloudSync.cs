using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
namespace MyFootballCareer
{
    // ---------- 클라우드 저장: 바깥(서버·파일)과 만나는 곳 ----------
    public enum CloudErrorKind { Offline, Auth, Setup, Conflict, Busy, Other }
    public class CloudException : Exception
    {
        public readonly CloudErrorKind Kind;
        public CloudException(CloudErrorKind kind, string message, Exception inner = null) : base(message, inner) { Kind = kind; }
    }

    public class CloudMeta { public string writeLock; public long size; }

    // 서버 (실제로는 Unity 로그인 + Cloud Save, 시험에서는 가짜 서버)
    public interface ICloudBackend
    {
        string PlayerId { get; }
        bool HasSession { get; }          // 예전에 로그인해 둔 기록이 있는지
        Task EnsureAsync();               // 로그인 상태로 만들기 (브라우저는 열지 않음). 안 되면 CloudException
        Task SignInAsync();               // 브라우저로 로그인
        void CancelSignIn();
        void SignOut();
        Task<CloudMeta> MetaAsync();      // 저장이 없으면 null
        Task<byte[]> LoadAsync();
        Task SaveAsync(byte[] data, string writeLock);   // writeLock이 다르면 Conflict
    }

    // 온라인 친구 대전용 공개 데이터 (Cloud Save 공개 칸). 로그인한 상태에서만
    public interface IOnlineBackend
    {
        Task PublishTeamAsync(string code, string teamJson);       // 내 친구 코드와 팀을 공개로 올림
        Task<OnlineTeam> FindByCodeAsync(string code);             // 친구 코드로 찾기 (없으면 null)
        Task<string> LoadTeamAsync(string playerId);               // 그 친구의 지금 팀 (없으면 null)
        // 친구 관계 (Unity Friends): 요청을 보내고 상대가 수락하면 서로 친구
        Task<FriendLists> FriendListsAsync();                       // 친구·받은 요청·보낸 요청 (계정 번호)
        Task AddFriendAsync(string playerId);                      // 친구 요청 보내기 (상대가 먼저 보냈으면 수락)
        Task DeclineAsync(string playerId);                        // 받은 요청 거절
        Task CancelRequestAsync(string playerId);                  // 보낸 요청 취소
        Task RemoveFriendAsync(string playerId);                   // 친구 끊기
        event Action FriendsChanged;                               // 서버에서 친구 관계가 바뀜 (요청이 옴 등)
        // 실시간 대전: 친구끼리 짧은 메시지 (10KB까지)
        Task SendAsync(string playerId, LiveMsg message);
        Task StartListeningAsync();                                // 친구 서비스를 준비해 메시지를 받기 시작
        event Action<string, LiveMsg> MessageReceived;             // (보낸 계정, 내용). 어느 스레드에서 올지 모름
        // 접속 상태 (FriendStatus의 값): 내 상태를 알리고, 친구의 상태가 바뀌면 알려 옴
        Task SetStatusAsync(int availability);
        event Action<string, FriendStatus> PresenceChanged;        // (친구 계정, 상태). 어느 스레드에서 올지 모름
    }

    public class OnlineTeam { public string playerId, json; }
    public class FriendLists
    {
        public System.Collections.Generic.List<string> friends = new System.Collections.Generic.List<string>(), incoming = new System.Collections.Generic.List<string>(), outgoing = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.Dictionary<string, FriendStatus> status = new System.Collections.Generic.Dictionary<string, FriendStatus>();   // 친구의 접속 상태
    }

    // 친구의 접속 상태 (Unity Friends의 Availability와 같은 번호)
    public class FriendStatus
    {
        public const int Unknown = 0, Online = 1, Busy = 2, Away = 3, Invisible = 4, Offline = 5;
        public int availability;
        public long lastSeen;   // 마지막 접속 (UTC ticks, 0이면 모름)
    }

    // 이 기기의 저장
    public interface ICloudLocal
    {
        CloudSnapshot Read();
        string Import(CloudSnapshot cloud);                 // 이 기기 저장을 옆으로 옮기고 바꿈. 성공하면 null, 실패하면 이유
        string KeepCopy(CloudSnapshot cloud);               // 고르지 않은 클라우드 저장을 이 기기에 남김. 성공하면 null
        CloudBase LoadBase();
        void SaveBase(CloudBase b);                         // null이면 지움
    }

    // 마지막으로 이 기기와 클라우드가 같았던 때의 기록
    public class CloudBase { public string playerId = "", writeLock = "", hash = ""; public bool hadClub; }

    // 두 저장(선수 키우기 + 나만의 팀)을 함께 담은 것. 글은 잠금을 푼 저장 내용
    public class CloudSnapshot
    {
        public string career, club;       // 없으면 null
        public bool broken;               // 파일이 있는데 열지 못함
        public long savedUtcTicks;
        public bool Empty { get { return career == null; } }

        public string Hash
        {
            get
            {
                using (var sha = SHA256.Create())
                    return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes((career ?? "") + "\n\0\n" + (club ?? ""))));
            }
        }

        const int Format = 1;
        static string LockName(string playerId) { return "cloud:" + playerId; }   // 다른 계정의 저장과 바꿔치기할 수 없게

        public byte[] Pack(string playerId)
        {
            using (var ms = new MemoryStream())
            {
                using (var zip = new GZipStream(ms, CompressionLevel.Optimal, true))
                using (var w = new BinaryWriter(zip, Encoding.UTF8))
                {
                    w.Write(Format); w.Write(savedUtcTicks);
                    w.Write(career != null); if (career != null) w.Write(career);
                    w.Write(club != null); if (club != null) w.Write(club);
                }
                return Encoding.UTF8.GetBytes(SaveVault.Seal(Convert.ToBase64String(ms.ToArray()), LockName(playerId)));
            }
        }

        public static CloudSnapshot Unpack(byte[] data, string playerId)
        {
            byte[] packed = Convert.FromBase64String(SaveVault.Open(Encoding.UTF8.GetString(data), LockName(playerId)));
            using (var zip = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress))
            using (var r = new BinaryReader(zip, Encoding.UTF8))
            {
                if (r.ReadInt32() != Format) throw new InvalidDataException("지원하지 않는 클라우드 저장입니다.");
                var s = new CloudSnapshot { savedUtcTicks = r.ReadInt64() };
                if (r.ReadBoolean()) s.career = r.ReadString();
                if (r.ReadBoolean()) s.club = r.ReadString();
                return s;
            }
        }
    }

    // 이 기기와 클라우드 중 고르기. cloud가 null이면 클라우드는 비어 있음
    public class CloudChoice { public CloudSnapshot device, cloud; public string writeLock; }

    public enum CloudPhase { SignedOut, SigningIn, Busy, Ready, NeedChoice, Failed }

    // 저장 맞추기. 규칙: 클라우드가 '마지막으로 맞췄을 때 그대로'일 때만 자동으로 올림. 다른 기기가 바꿨거나 기준이 없으면 덮어쓰지 않고 고르게 함
    public class CloudSync
    {
        const float Interval = 300f, MinGap = 5f, FailGap = 60f;   // 행동이 이어지면 5초에 한 번으로 묶음. 실패한 뒤에는 1분 간격
        readonly ICloudBackend backend;
        readonly ICloudLocal local;

        public CloudPhase Phase { get; private set; }
        public string Message { get; private set; }
        public DateTime? LastSynced { get; private set; }
        public CloudChoice Choice { get; private set; }
        public event Action Changed, Imported;

        int gen, baseGen;        // 로그아웃·취소 / 기준 기록 지움: 그 전에 시작한 일의 결과는 버림
        bool busy, dirty;
        bool verified;           // 이번 로그인에서 클라우드와 맞춰 봤음: 바로 올려도 됨 (그사이 바뀌었으면 writeLock이 막음)
        float clock, lastRun = -MinGap, due = float.MaxValue;

        public CloudSync(ICloudBackend backend, ICloudLocal local) { this.backend = backend; this.local = local; Phase = CloudPhase.SignedOut; Message = ""; }

        public bool Connected { get { return Phase != CloudPhase.SignedOut && Phase != CloudPhase.SigningIn; } }

        // 게임을 켰을 때: 예전에 로그인했으면 이어서
        public Task Start() { return backend.HasSession ? Sync() : Task.CompletedTask; }

        // 로그인 중 안내 (휴대폰은 브라우저 대신 구글 계정 고르는 창. UnityCloudBackend가 바꿈)
        public static string SigningInText = "열린 브라우저에서 로그인을 마쳐 주세요.";

        public Task SignIn()
        {
            if (busy || Connected) return Task.CompletedTask;
            return Run(CloudPhase.SigningIn, SigningInText, async g =>
            {
                await backend.SignInAsync(); if (g != gen) return;
                Set(CloudPhase.Busy, "저장을 확인하는 중입니다.");
                await SyncCore(g, true);
            });
        }

        public void CancelSignIn()
        {
            if (Phase != CloudPhase.SigningIn) return;
            Drop(); backend.CancelSignIn();
            Set(CloudPhase.SignedOut, "로그인을 취소했습니다.");
        }

        public void SignOut()
        {
            Drop(); backend.SignOut();
            Set(CloudPhase.SignedOut, "로그아웃했습니다. 이 기기의 저장은 그대로입니다.");
        }

        // 게임 화면이 사라질 때: 뒤늦게 끝난 일이 화면을 건드리지 않게
        public void Close() { Drop(); Changed = null; Imported = null; }

        void Drop() { gen++; busy = false; verified = false; Choice = null; due = float.MaxValue; LastSynced = null; }

        // 저장을 초기화하거나 백업으로 되돌렸을 때: 다음에는 자동으로 올리지 않고 물어봄
        public void ForgetBase() { baseGen++; dirty = true; local.SaveBase(null); }

        public void MarkDirty() { dirty = true; }

        // 행동을 저장했을 때: 5분을 기다리지 않고 곧 올림
        public void RequestSoon()
        {
            if (Connected && Phase != CloudPhase.NeedChoice) due = Math.Min(due, Math.Max(clock, lastRun + (Phase == CloudPhase.Failed ? FailGap : MinGap)));
        }

        public void Tick(float seconds)
        {
            clock += Math.Max(0f, seconds);
            if (busy || (Phase != CloudPhase.Ready && Phase != CloudPhase.Failed)) return;
            bool regular = clock - lastRun >= Interval && (dirty || Phase == CloudPhase.Failed);
            if (regular || clock >= due) _ = Sync();
        }

        public Task Sync()
        {
            if (busy) return Task.CompletedTask;
            return Run(CloudPhase.Busy, "저장을 확인하는 중입니다.", g => SyncCore(g, true));
        }

        async Task Run(CloudPhase phase, string message, Func<int, Task> work)
        {
            busy = true; Choice = null; due = float.MaxValue; lastRun = clock;
            int g = gen;
            Set(phase, message);
            try { await work(g); }
            catch (Exception e) { if (g == gen) Fail(e); }
            if (g != gen) return;
            busy = false;
            if (Changed != null) Changed();
        }

        void Fail(Exception e)
        {
            var c = e as CloudException;
            dirty = true; verified = false;   // 다음에 다시 시도
            bool login = Phase == CloudPhase.SigningIn || (c != null && (c.Kind == CloudErrorKind.Auth || c.Kind == CloudErrorKind.Setup));
            Set(login ? CloudPhase.SignedOut : CloudPhase.Failed, c != null ? c.Message : "클라우드 저장을 하지 못했습니다: " + e.Message);
        }

        void Set(CloudPhase phase, string message) { Phase = phase; Message = message; if (Changed != null) Changed(); }

        void Done(string message) { LastSynced = DateTime.Now; verified = true; Set(CloudPhase.Ready, message); }

        static CloudException Broken() { return new CloudException(CloudErrorKind.Other, "이 기기의 저장을 열 수 없어 클라우드에 올리지 않았습니다."); }

        async Task SyncCore(int g, bool retry)
        {
            await backend.EnsureAsync(); if (g != gen) return;
            if (verified && retry)   // 이미 맞춰 본 뒤의 저장: 서버에 다시 묻지 않고 바로 올림
            {
                var quick = local.Read();
                if (quick.broken) throw Broken();
                var q = local.LoadBase();
                if (q != null && q.playerId == backend.PlayerId && !quick.Empty && !(q.hadClub && quick.club == null) && quick.Hash != q.hash)
                {
                    await Upload(g, quick, q.writeLock, true);
                    return;
                }
            }
            var meta = await backend.MetaAsync(); if (g != gen) return;
            var snap = local.Read();
            if (snap.broken) throw Broken();
            var b = local.LoadBase();
            bool mine = b != null && b.playerId == backend.PlayerId;
            if (meta == null)
            {
                if (snap.Empty) { dirty = false; Done("아직 올릴 저장이 없습니다."); return; }
                if (b != null && !mine) { Ask(new CloudChoice { device = snap }); return; }   // 다른 계정과 맞추던 저장
                await Upload(g, snap, null, retry);
                return;
            }
            if (mine && b.writeLock == meta.writeLock && !snap.Empty && !(b.hadClub && snap.club == null))
            {
                if (snap.Hash == b.hash) { dirty = false; Done("클라우드와 같습니다."); return; }
                await Upload(g, snap, meta.writeLock, retry);
                return;
            }
            byte[] data = await backend.LoadAsync(); if (g != gen) return;
            CloudSnapshot cloud;
            try { cloud = CloudSnapshot.Unpack(data, backend.PlayerId); }
            catch (Exception e) { throw new CloudException(CloudErrorKind.Other, "클라우드 저장을 열 수 없습니다. 덮어쓰지 않고 그대로 둡니다.", e); }
            snap = local.Read();   // 내려받는 동안 바뀌었을 수 있음
            if (snap.broken) throw Broken();
            if (cloud.Hash == snap.Hash) { SaveBase(snap, meta.writeLock); dirty = false; Done("클라우드와 같습니다."); return; }
            Ask(new CloudChoice { device = snap, cloud = cloud, writeLock = meta.writeLock });
        }

        void Ask(CloudChoice c) { Choice = c; verified = false; Set(CloudPhase.NeedChoice, "이 기기와 클라우드의 저장이 다릅니다. 하나를 골라 주세요."); }

        void SaveBase(CloudSnapshot s, string writeLock)
        {
            local.SaveBase(new CloudBase { playerId = backend.PlayerId, writeLock = writeLock, hash = s.Hash, hadClub = s.club != null });
        }

        async Task Upload(int g, CloudSnapshot snap, string writeLock, bool retry)
        {
            int bg = baseGen;
            string player = backend.PlayerId;
            dirty = false;
            byte[] data = await Task.Run(() => snap.Pack(player)); if (g != gen) return;   // 압축·잠금은 다른 스레드에서 (화면이 끊기지 않게)
            if (bg != baseGen) { dirty = true; throw new CloudException(CloudErrorKind.Other, "저장이 바뀌어 다시 확인합니다."); }   // 그사이 초기화함: 다음에 물어봄
            bool conflict = false;
            try { await backend.SaveAsync(data, writeLock); }
            catch (CloudException e) when (e.Kind == CloudErrorKind.Conflict && retry) { conflict = true; }
            if (g != gen) return;
            if (conflict) { dirty = true; await SyncCore(g, false); return; }   // 그사이 다른 기기가 올림: 다시 확인
            var after = await backend.MetaAsync(); if (g != gen) return;
            // 올린 것이 맞을 때만 기준으로 삼음 (그사이 다른 기기가 올려 크기가 다르면 다음에 다시 비교)
            if (after != null && after.size == data.Length && bg == baseGen) SaveBase(snap, after.writeLock);
            Done("클라우드에 올렸습니다.");
        }

        // 이 기기 저장을 씀: 클라우드 저장은 이 기기에 사본을 남긴 뒤 바꿈
        public Task ChooseDevice()
        {
            var c = Choice;
            if (c == null || busy || c.device.Empty) return Task.CompletedTask;
            return Run(CloudPhase.Busy, "이 기기의 저장을 올리는 중입니다.", async g =>
            {
                await backend.EnsureAsync(); if (g != gen) return;
                var snap = local.Read();
                if (snap.broken || snap.Empty) throw Broken();
                if (c.cloud != null)
                {
                    string error = local.KeepCopy(c.cloud);
                    if (error != null) throw new CloudException(CloudErrorKind.Other, error);
                }
                await Upload(g, snap, c.writeLock, true);
            });
        }

        // 클라우드 저장을 씀: 이 기기 저장은 옆으로 옮겨 둠
        public bool ChooseCloud()
        {
            var c = Choice;
            if (c == null || busy || c.cloud == null || c.cloud.Empty) return false;
            string error = local.Import(c.cloud);
            if (error != null) { Set(CloudPhase.NeedChoice, error); return false; }
            Choice = null; baseGen++;
            SaveBase(c.cloud, c.writeLock);
            dirty = false;
            Done("클라우드 저장을 불러왔습니다.");
            if (Imported != null) Imported();
            return true;
        }
    }
}
