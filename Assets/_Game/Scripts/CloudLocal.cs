using System;
using System.IO;
using System.Text;
namespace MyFootballCareer
{
    // 클라우드 저장이 쓰는 이 기기의 저장 파일 (선수 키우기 + 나만의 팀)
    public class CloudLocal : ICloudLocal
    {
        readonly CareerSaveSystem career, club;
        public CloudLocal(CareerSaveSystem career, CareerSaveSystem club) { this.career = career; this.club = club; }
        string BasePath { get { return Path.Combine(Path.GetDirectoryName(career.FilePath), "cloud-sync-v1.txt"); } }

        public CloudSnapshot Read()
        {
            var s = new CloudSnapshot();
            bool okA = career.TryReadPlain(out s.career, out var a), okB = club.TryReadPlain(out s.club, out var b);
            s.broken = !okA || !okB;
            if (a != null) s.savedUtcTicks = a.lastSeenUtcTicks;
            if (b != null) s.savedUtcTicks = Math.Max(s.savedUtcTicks, b.lastSeenUtcTicks);
            return s;
        }

        public string Import(CloudSnapshot cloud)
        {
            return CareerSaveSystem.TryImport(career, cloud.career, club, cloud.club, out string message) ? null : message;
        }

        public string KeepCopy(CloudSnapshot cloud)
        {
            string suffix = ".cloud-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            try
            {
                if (cloud.career != null) career.WriteCopy(cloud.career, suffix);
                if (cloud.club != null) club.WriteCopy(cloud.club, suffix);
                return null;
            }
            catch (Exception e) { return "클라우드 저장의 사본을 남기지 못해 멈췄습니다: " + e.Message; }
        }

        public CloudBase LoadBase()
        {
            try
            {
                if (!File.Exists(BasePath)) return null;
                var l = File.ReadAllLines(BasePath, Encoding.UTF8);
                return l.Length < 4 ? null : new CloudBase { playerId = l[0], writeLock = l[1], hash = l[2], hadClub = l[3] == "1" };
            }
            catch { return null; }   // 기준을 모르면 고르게 됨 (덮어쓰지 않음)
        }

        public void SaveBase(CloudBase b)
        {
            if (b == null) { if (File.Exists(BasePath)) File.Delete(BasePath); return; }
            File.WriteAllLines(BasePath, new[] { b.playerId, b.writeLock, b.hash, b.hadClub ? "1" : "0" }, new UTF8Encoding(false));
        }
    }
}
