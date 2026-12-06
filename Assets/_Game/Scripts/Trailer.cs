#if GOF_TRAILER
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 홍보 영상(인스타 릴스) 녹화용. GOF_TRAILER를 넣어 만든 PC용 실행 파일에서만 들어감 (APK·에디터에는 없음).
    // 홍보용 세이브(테스트 폴더)로 장면을 차례로 띄우고, 고정 30프레임으로 한 장씩 그림 파일로 저장합니다. 자막도 게임 글꼴로 함께 그립니다.
    // 실행: GOF.exe -trailerOut <폴더>  (화면 크기는 -screen-width 720 -screen-height 1280)
    public static class TrailerBoot
    {
        public const int Fps = 30;
        public static string OutDir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-trailerOut") OutDir = args[i + 1];
            if (string.IsNullOrEmpty(OutDir)) OutDir = Path.Combine(Application.temporaryCachePath, "trailer");
            CareerSaveSystem.TestMode = true;   // 진짜 저장·서버는 건드리지 않음
            string saves = Path.Combine(Application.temporaryCachePath, "test-saves");
            if (Directory.Exists(saves)) Directory.Delete(saves, true);   // 매번 새 홍보용 세이브
            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            Directory.CreateDirectory(OutDir);
            QualitySettings.vSyncCount = 0;
            Time.captureFramerate = Fps;   // 저장이 느려도 영상 속 시간은 한 장에 1/30초씩
            var go = new GameObject("TrailerDirector");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<TrailerDirector>();
        }
    }

    public class TrailerDirector : MonoBehaviour
    {
        int frame;
        Text caption; Image band; GameObject endCard;
        Font font;

        IEnumerator Start()
        {
            CareerBootstrap boot = null;
            while ((boot = FindAnyObjectByType<CareerBootstrap>()) == null) yield return null;
            for (int i = 0; i < 10; i++) yield return null;   // 게임 첫 화면이 다 뜰 때까지
            // 녹화 중에는 마우스·키보드를 막음 (창 위로 지나간 클릭·키가 시상식을 넘기거나 시설을 사지 않게). 장면은 코드로만 넘김
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null) events.enabled = false;
            font = Resources.Load<Font>("Fonts/Galmuri11");
            BuildOverlay();
            WriteMusic();
            yield return boot.TrailerRun(this);
            Application.Quit();
        }

        // ---------- 녹화 ----------
        // 지금 화면을 seconds초 동안 녹화
        public IEnumerator Rec(float seconds)
        {
            int n = Mathf.RoundToInt(seconds * TrailerBoot.Fps);
            for (int i = 0; i < n; i++)
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(TrailerBoot.OutDir, "f" + (frame++).ToString("00000") + ".png"), tex.EncodeToPNG());
                Destroy(tex);
            }
        }

        // 녹화하지 않고 seconds초 흘려보냄 (장면 준비)
        public IEnumerator Wait(float seconds)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * TrailerBoot.Fps));
            for (int i = 0; i < n; i++) yield return null;
        }

        // ---------- 자막 ----------
        void BuildOverlay()
        {
            var cgo = new GameObject("TrailerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(cgo);
            var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 999;
            var scaler = cgo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(720, 1280); scaler.matchWidthOrHeight = 0;
            // 자막 띠: 릴스 위쪽 이름표·아래쪽 글이 가리지 않는 높이 (위에서 17~27%)
            band = Rect("Band", cgo.transform, new Vector2(0, .73f), new Vector2(1, .83f)).gameObject.AddComponent<Image>();
            band.color = new Color(.04f, .05f, .09f, .82f);
            var edge = Rect("Edge", band.transform, new Vector2(0, 0), new Vector2(1, 0)); edge.offsetMax = new Vector2(0, 4); edge.gameObject.AddComponent<Image>().color = PixelTheme.Accent;
            var edge2 = Rect("Edge2", band.transform, new Vector2(0, 1), new Vector2(1, 1)); edge2.offsetMin = new Vector2(0, -4); edge2.gameObject.AddComponent<Image>().color = PixelTheme.Accent;
            caption = Rect("Caption", band.transform, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            caption.font = font; caption.fontSize = 44; caption.alignment = TextAnchor.MiddleCenter; caption.color = Color.white;
            caption.horizontalOverflow = HorizontalWrapMode.Overflow; caption.verticalOverflow = VerticalWrapMode.Overflow;
            var o = caption.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .9f); o.effectDistance = new Vector2(3, -3);
            Caption(null);
        }

        // y0~y1: 자막 띠 높이 (화면 아래 0 ~ 위 1). 기본은 위에서 17~27% (릴스 이름표·글에 가리지 않음)
        public void Caption(string text, bool gold = false, float y0 = .73f, float y1 = .83f)
        {
            bool on = !string.IsNullOrEmpty(text);
            band.gameObject.SetActive(on);
            band.rectTransform.anchorMin = new Vector2(0, y0); band.rectTransform.anchorMax = new Vector2(1, y1);
            if (on) { caption.text = text; caption.color = gold ? PixelTheme.Accent : Color.white; }
        }

        // 마지막 화면: 게임 이름과 한 줄 소개
        public void EndCard(bool on)
        {
            if (!on) { if (endCard != null) Destroy(endCard); endCard = null; return; }
            Caption(null);
            var root = Rect("EndCard", band.canvas.transform, Vector2.zero, Vector2.one);
            endCard = root.gameObject;
            root.gameObject.AddComponent<Image>().color = new Color(.05f, .07f, .12f, .98f);
            Label(root, "GOD OF", 64, PixelTheme.Text, .62f, .70f);
            Label(root, "FOOTBALL", 92, PixelTheme.Accent, .52f, .63f);
            Label(root, "축구선수 키우기  ·  나만의 팀", 34, PixelTheme.Text, .42f, .48f);
            Label(root, "지금 플레이!", 46, PixelTheme.Accent, .30f, .37f);
        }

        void Label(Transform p, string s, int size, Color c, float y0, float y1)
        {
            var t = Rect("Text", p, new Vector2(0, y0), new Vector2(1, y1)).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.color = c; t.text = s;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .9f); o.effectDistance = new Vector2(4, -4);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        // 게임의 타이틀 배경음악(코드로 만든 8비트 곡)을 wav로 저장 (영상 소리)
        void WriteMusic()
        {
            float[] data = BgmSynth.Render(BgmTrack.Title);
            using (var w = new BinaryWriter(File.Create(Path.Combine(TrailerBoot.OutDir, "music.wav"))))
            {
                int rate = BgmSynth.Rate, bytes = data.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float s in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            }
        }
    }

    // 장면 순서 (게임 흐름을 그대로 써서 홍보용 세이브를 만들고 보여 줌)
    public partial class CareerBootstrap
    {
        public IEnumerator TrailerRun(TrailerDirector d)
        {
            // 준비: 홍보용 선수 (지어낸 이름)
            LoadAndShow(null);
            yield return d.Wait(.3f);
            Create("동현", Position.Forward, Trait.Finisher, 1, 0, 0, 2);
            yield return d.Wait(.3f);
            ui.TrailerClose();
            var p = current.player;
            p.shooting = 58; p.passing = 46; p.dribbling = 52; p.defending = 28; p.stamina = 49;
            current.effortPoints = 5000000f; current.money = 300000;
            saves.TrySave(current, out _);
            ShowTitle();
            yield return d.Wait(1.5f);

            // 1. 타이틀
            d.Caption("축구선수를 키워 전설로!", true, .655f, .725f);   // 로고(위)와 선수들(아래) 사이
            yield return d.Rec(3f);

            // 2. 강화
            LoadAndShow(null);
            yield return d.Wait(.2f);
            PickCareer();
            yield return d.Wait(.5f);
            ui.TrailerClose();
            ui.TrailerPage(0);
            yield return d.Wait(1f);
            d.Caption("노력 포인트로 능력치 강화!");
            var kinds = new[] { AttributeKind.Shooting, AttributeKind.Dribbling, AttributeKind.Shooting, AttributeKind.Passing, AttributeKind.Shooting };
            foreach (var k in kinds)
            {
                // 성공 장면만 보여 줌: 실패하면 녹화하지 않고 연출이 끝난 뒤 다시 도전
                for (int tries = 0; tries < 12; tries++)
                {
                    float before = current.player.Get(k);
                    UpgradeAttribute(k);
                    if (current.player.Get(k) > before) break;
                    yield return d.Wait(1.2f);
                }
                yield return d.Rec(1.1f);
            }

            // 3. 경기
            PlayMatch();
            yield return d.Wait(6f);   // 입장·킥오프 안내가 지나갈 때까지
            d.Caption("내 선수가 직접 뛰는 경기");
            yield return d.Rec(5f);
            ui.TrailerSkipMatch();
            yield return d.Wait(.3f);
            ui.TrailerClose();
            ui.TrailerPage(0);
            yield return d.Wait(.5f);

            // 4. 골 장면
            d.Caption("골!!", true);
            var nx = current.season.matches[Mathf.Min(current.season.nextMatchIndex, current.season.matches.Count - 1)];
            ui.TrailerGoal(current.player.playerName, TeamName(), nx.opponentName);
            yield return d.Rec(4.5f);
            ui.TrailerStopGoal();

            // 5. 시상식
            var cups = new List<TrophyRecord>
            {
                new TrophyRecord { kind = TrophyKind.LeagueTitle, career = 1, season = 3, division = 1, teamName = TeamName(), detail = "24승 5무 1패" },
                new TrophyRecord { kind = TrophyKind.TopScorer, career = 1, season = 3, division = 1, teamName = TeamName(), detail = "31골" },
            };
            d.Caption("우승컵과 득점왕까지", true);
            ui.ShowTrophyCeremony(cups, "시즌 3 시상식", null);
            yield return d.Rec(2.6f);
            ui.TrailerCeremonyNext();
            yield return d.Rec(2.4f);
            ui.TrailerCeremonyClose();

            // 6. 나만의 팀: 은퇴한 선수들(지어낸 이름)로 창단
            var legends = new[]
            {
                ("최루안", Position.Forward, Trait.Finisher, 1, 0, 2, 9), ("서진우", Position.Midfielder, Trait.Playmaker, 2, 1, 1, 10), ("윤태오", Position.Defender, Trait.Stopper, 0, 2, 3, 4),
                ("정하람", Position.Midfielder, Trait.BoxToBox, 3, 0, 5, 8), ("K. Mendes", Position.Goalkeeper, Trait.ShotStopper, 1, 1, 7, 1), ("오시우", Position.Forward, Trait.Dribbler, 2, 0, 4, 11)
            };
            int no = 1;
            foreach (var (name, pos, trait, hair, skin, boots, number) in legends)
                current.legends.Add(new RetiredPlayer
                {
                    name = name, position = pos, trait = trait, hairColor = hair, skinTone = skin, bootColor = boots, number = number,
                    shooting = 88, passing = 86, dribbling = 87, defending = pos == Position.Defender ? 90 : 60, stamina = 85, goalkeeping = pos == Position.Goalkeeper ? 92 : 40,
                    rating = 90, careerNumber = no++, age = 34, seasons = 12, goals = 180, assists = 90, apps = 380, lastTeam = TeamName(),
                    uid = "trailer-" + no
                });
            saves.TrySave(current, out _);
            FoundClub("레전드 FC", 3, Formation.F433, TacticStyle.Wing);
            yield return d.Wait(.5f);
            ui.TrailerClose();
            OpenClubMode();
            yield return d.Wait(1f);
            d.Caption("은퇴한 선수들로\n나만의 팀 창단!", true);
            yield return d.Rec(2.6f);
            OpenClubTeam();
            yield return d.Wait(.6f);
            d.Caption("포메이션 · 전술도 내 마음대로");
            yield return d.Rec(1.2f);
            for (int i = 0; i < 40; i++) { ui.TrailerScroll(7f); yield return d.Rec(1f / TrailerBoot.Fps); }   // 천천히 아래로
            yield return d.Rec(.6f);

            // 7. 끝 화면
            d.EndCard(true);
            yield return d.Rec(3.2f);
        }

        string TeamName() { var t = matchSettings.FindTeam(current.teamId); return t != null ? t.displayName : ""; }
    }

    // 녹화용으로 화면을 다루는 짧은 도구
    public partial class CareerPrototypeUI
    {
        public void TrailerClose() { CloseDialog(); }
        public void TrailerPage(int i) { if (pages[i] != null) SetPage(i); }
        public void TrailerScroll(float dy) { if (content != null) content.anchoredPosition += new Vector2(0, dy); }
        public void TrailerGoal(string name, string own, string opp) { PlayGoalPreview(TrainingStageDrills.GoalScene.LongShot, name, false, own, opp); }
        public void TrailerStopGoal() { if (goalPreview != null) { goalPreview.DestroyAll(); goalPreview = null; } }
        public void TrailerSkipMatch() { if (matchView != null && matchView.Active) Call(matchView, "Skip"); }
        public void TrailerCeremonyNext() { if (ceremony != null) Call(ceremony, "Next"); }
        public void TrailerCeremonyClose() { if (ceremony != null && ceremony.Active) Call(ceremony, "Close"); }
        static void Call(object o, string method)
        {
            var m = o.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, System.Type.EmptyTypes, null);
            if (m != null) m.Invoke(o, null);
        }
    }
}
#endif
