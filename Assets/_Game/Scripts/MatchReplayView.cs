using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 경기 영상 화면. 90분을 약 15초에 보여 주며, 위에서 본 전체 코트에 점으로 선수와 공이 움직입니다.
    // 내 선수가 골을 넣으면 세리머니 화면(GoalCelebration: GOAL!, 골망, 꽃가루, 득점 정보), 도움을 하면 도움! 카드가 나옵니다.
    //   그림: Resources/Art/Match/ (pitch, dot_blue, dot_red, dot_you, ball, goal_0 ~ goal_7)
    public class MatchReplayView
    {
        // 아래 두 값에 속도 배율을 곱해 씁니다. 1배속 = 0.32배 (90분이 약 47초), 2배속 = 정확히 그 두 배 (약 24초).
        const float SimSpeed = 8f;            // 실제 1초 동안 진행하는 경기 속 시간(초)
        const string SpeedPref = "ReplaySpeed";
        int speed = 2;                        // 1배속 또는 2배속 (기본 2배속, 마지막 선택을 기억)
        readonly Image[] speedEdges = new Image[2], speedFills = new Image[2];
        readonly Text[] speedTexts = new Text[2];
        // stadium.png(912x1490) 안에서 경기장 흰 선의 위치입니다. 그림을 바꾸면 이 숫자만 맞춰 주세요.
        const float ImgW = 912f, ImgH = 1490f;
        const float FieldLeft = 88f, FieldRight = 823.5f;        // 왼쪽·오른쪽 터치라인
        const float FieldTop = 145f, FieldMid = 737.5f, FieldBottom = 1343.5f;   // 위쪽 골라인, 중앙선, 아래쪽 골라인

        readonly Font font;
        Sprite pitchSprite, blueSprite, redSprite, greenSprite, youSprite, ballSprite;
        readonly Sprite[] goalFrames = new Sprite[8];

        public bool Active { get; private set; }

        MatchReplayEngine engine;
        MatchRecord record;
        Action onFinished;
        string ownName, oppName;

        GameObject root;
        GoalCelebration celebration;   // 내 골 세리머니
        string playerName = "";
        public int OwnKit, OppKit;           // 두 팀 유니폼 (PlayerLook.Kits 번호, 0이면 기본 파랑·빨강 점)
        public int YouKit;                   // 내 선수 점의 유니폼 (골키퍼면 골키퍼 유니폼, 0이면 OwnKit)
        public bool TeamMode;                // 나만의 팀 모드: 내 선수 없이 팀 경기 (벤치 안내 없음)
        public int Division;                 // 이번 경기의 리그 등급 (1부 ~ 5부, 0이면 부 구분 전): 부마다 다른 경기장 그림
        public bool Mirror;                  // 실시간 대전에 초대받은 쪽: 엔진의 1번 팀이 내 팀 (경기장을 돌려 그리고 우리·상대를 바꿔 보여 줌)
        public LiveLink Live;                // 실시간 대전: 배속·건너뛰기는 두 사람이 모두 눌러야 바뀜 (null이면 혼자)
        float paceNow = 1f;                  // 지금 화면 속도 (부드럽게 바뀜)
        public string[] OwnNames, OppNames;   // 두 팀 주전 11명의 이름 (자리 순서). 경기 MVP 이름에 씀
        RectTransform offLineRect, offMarkRect, offDefRect; int offShown;   // 오프사이드 판정 때 잠깐 보여 주는 선
        public string[] OwnLabels;           // 우리 팀 선수 11명의 이름표 (포메이션 자리 순서, 포지션 색 글자 포함). 없으면 표시 안 함
        readonly RectTransform[] ownLabelRects = new RectTransform[11];
        readonly List<UnityEngine.Object> kitObjects = new List<UnityEngine.Object>();   // 유니폼 점 그림 (영상을 닫을 때 지움)
        public TrainingStageView SceneArt;   // 내 골 장면에 쓸 선수 그림 (훈련장과 같은 그림, 없으면 골망 장면)
        public int SeasonGoalsBefore = -1;
        public int SeasonAssistsBefore = -1;   // 이번 경기 전까지 시즌 도움 수 (-1이면 '시즌 N호 도움'을 보여 주지 않음)
        ReplayEvent countedAssist;             // 도움을 이미 센 장면 (패스할 때 세고, 코너킥처럼 패스 신호가 없으면 골 때 셈)
        Position youPosition;                  // 내 포지션 (수비 장면 종류를 고를 때)
        int defenseShown;                      // 이번 경기에 보여 준 수비 장면 수 (전반 첫 수비, 60분 뒤 첫 수비 - 최대 2번)   // 이번 경기 전까지 시즌 골 수 (-1이면 '시즌 N호 골'을 보여 주지 않음, 친선 경기 등)
        RectTransform pitchRect, youLabel, clockFill, clockBar, possFill;
        Text possOurs, possTheirs; float possShown;
        readonly RectTransform[] dotRects = new RectTransform[22];
        RectTransform ballRect;
        Text callLabel;   // 공 옆에 뜨는 판정 (스로인, 코너킥, 프리킥…): 어두운 상자에 큰 글자 + 어느 팀 공인지
        RectTransform callBox;
        CanvasGroup callGroup;
        Image callStripe;   // 상자 왼쪽 띠: 공을 가진 팀 색
        int lastCallId; float callTimer;   // 판정 글자는 실제 시간으로 0.9초 보여 줌
        Text scoreText, clockText, benchText;
        // 사건 카드 (골, 실점, 도움, 태클, 경기 종료): 경기장 위쪽에 잠깐 내려왔다 사라짐
        RectTransform eventCard, eventTitleRect;
        Image eventFill, eventEdge, eventEdge2, eventAccentL, eventAccentR;
        Text eventTitle, eventSub, eventScore;
        CanvasGroup eventGroup;
        // 진행 기록: 최근 3개 (분 배지 + 내용), 아래가 최신
        const int FeedRows = 3;
        readonly Image[] feedBadges = new Image[FeedRows];
        readonly Text[] feedMinutes = new Text[FeedRows], feedLines = new Text[FeedRows];
        readonly List<(string minute, string text, Color color)> feedItems = new List<(string, string, Color)>();
        // 내 기록 칩
        readonly Text[] chipValues = new Text[5];
        RectTransform chipRow;
        float scorePulse;
        Color scoreFlash = Color.white;

        static readonly Color OurGoalColor = new Color(.30f, .50f, .90f, 1f);
        static readonly Color TheirGoalColor = new Color(.80f, .30f, .30f, 1f);
        static readonly Color AssistColor = new Color(.85f, .65f, .15f, 1f);
        static readonly Color TackleColor = new Color(.25f, .65f, .40f, 1f);
        static readonly Color NeutralColor = new Color(.35f, .40f, .52f, 1f);

        float clock, bannerT, bannerDur, finishT;
        int goalsFor, goalsAgainst, youSlot;
        int ourNote, theirNote;   // 다음에 보여 줄 골 기록 (GoalNote) 순서
        int yourGoals, yourAssists, yourShots, yourShotsOn, yourTackles;
        int livePassAtt, livePassComp;       // 영상 속 내 패스 (시도, 성공)
        int teamShots, teamOnTarget, teamPassAtt, teamPassComp, teamTackleAtt, teamTackleWon, teamSaves;   // 나만의 팀 경기: 우리 팀 기록
        string lastStatsLine = "";
        bool finishing;

        public MatchReplayView(Font font)
        {
            this.font = font;
            pitchSprite = Load("stadium", true); blueSprite = Load("dot_blue", true); redSprite = Load("dot_red", true);
            greenSprite = Load("dot_green", true); youSprite = Load("dot_you", true); ballSprite = Load("ball", true);
            for (int i = 0; i < goalFrames.Length; i++) goalFrames[i] = Load("goal_" + i, false);
        }

        public bool Available
        {
            get
            {
                if (pitchSprite == null || blueSprite == null || redSprite == null || greenSprite == null || youSprite == null || ballSprite == null) return false;
                foreach (var f in goalFrames) if (f == null) return false;
                return true;
            }
        }

        // 리그 등급별 경기장: stadium_1(1부, 큰 경기장) ~ stadium_4, 5부와 부 구분 전은 stadium(동네 구장).
        // 잔디·흰 선 위치는 모든 그림이 같습니다 (Tools/MakeStadiums.ps1이 stadium.png의 바깥만 다시 그림).
        readonly Dictionary<int, Sprite> stadiums = new Dictionary<int, Sprite>();
        Sprite StadiumFor(int division)
        {
            int n = division >= 1 && division <= 4 ? division : 5;
            if (stadiums.TryGetValue(n, out var s)) return s;
            s = n < 5 ? Load("stadium_" + n, true) : null;
            if (s == null) s = Load("stadium", true);
            stadiums[n] = s;
            return s;
        }

        // smooth: 사진처럼 부드러운 그림은 true, 도트 그림은 false
        static Sprite Load(string name, bool smooth)
        {
            var tex = Resources.Load<Texture2D>("Art/Match/" + name);
            if (tex == null) return null;
            tex.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
        }

        // ---------- 시작 ----------
        public bool Show(RectTransform parent, MatchRecord m, PlayerData player, string ownTeamName, float attributeCap, Action finished, TeamTactic ownTactic, TeamTactic oppTactic)
        {
            if (Active) return true;
            if (!Available) return false;
            record = m; onFinished = finished; ownName = ownTeamName; oppName = m.opponentName; playerName = player.playerName;
            ownTactic = ownTactic ?? new TeamTactic(); oppTactic = oppTactic ?? new TeamTactic();
            youPosition = m.liveInputs != null && m.liveInputs.you != null ? m.liveInputs.you.position : player.position; defenseShown = 0;   // 감독 제안으로 다른 자리에서 뛴 경기면 그 자리
            pitchSprite = StadiumFor(Division);
            if (m.liveInputs == null) return false;   // 이 경기의 입력이 없으면(예전에 계산한 경기) 영상 없이 결과만
            // 결과를 계산한 그 경기를 같은 입력으로 다시 재생 (화면 속 플레이가 곧 결과)
            engine = MatchReplayEngine.CreateLive(m.liveInputs);
            youSlot = m.liveInputs.youSlot;
            simAcc = 0f; havePrev = false; holdT = 0f;
            liveTick = 0; liveCheck.Clear(); liveCheckTick = 0; liveSplitShown = false; finalLoaded = false; followNow = 1f;
            paceNow = 1f;
            engine.GoalScored = ev => OnGoal(Side(ev)); engine.ShotResolved = OnShot;
            engine.YouPassed = ok => { livePassAtt++; if (ok) livePassComp++; };   // 영상 속 내 패스를 그대로 셈
            teamShots = teamOnTarget = teamPassAtt = teamPassComp = teamTackleAtt = teamTackleWon = teamSaves = 0;
            engine.TeamShot = (team, onTarget) => { Crowd.Cheer(onTarget ? .62f : .5f); if (team == Us) { teamShots++; if (onTarget) teamOnTarget++; } };
            engine.TeamPassed = (team, ok) => { if (team == Us) { teamPassAtt++; if (ok) teamPassComp++; } };
            engine.TeamTackled = (team, ok) => { if (team == Us) { teamTackleAtt++; if (ok) teamTackleWon++; } };
            engine.KeeperSaved = team => { Crowd.Cheer(team == Us ? .8f : .62f); if (team == Us) teamSaves++; };
            engine.TackleWon = OnTackle; engine.ShotTaken = OnShotTaken; engine.SetPieceCalled = ev => OnSetPiece(Side(ev)); engine.HalfTime = OnHalfTime;
            engine.Whistle = full =>   // 휘슬은 울리는 순간에 (선수들이 서서히 멈춘 뒤 안내 카드)
            {
                SoundFx.Play(full ? Sfx.FullTime : Sfx.Whistle);
                if (full) Crowd.Cheer(goalsFor > goalsAgainst ? .9f : .5f);
                else   // 전반 종료: 휘슬과 함께 안내 (선수들이 서서히 멈추는 동안)
                {
                    Feed(Minute(), "전반 종료", NeutralColor);
                    ShowEvent("전반 종료", "", NeutralColor, 1.2f, ScoreLine());
                }
            };
            clock = 0f; goalsFor = 0; goalsAgainst = 0; bannerT = 0f; finishing = false; countedAssist = null; ourNote = 0; theirNote = 0;
            yourGoals = 0; yourAssists = 0; yourShots = 0; yourShotsOn = 0; yourTackles = 0; livePassAtt = 0; livePassComp = 0; lastStatsLine = "";
            feedItems.Clear(); scorePulse = 0f; lastCallId = 0; callTimer = 0f; callText = "";
            if (Live != null) speed = 1;   // 실시간 대전은 1배속에서 시작
            else try { speed = Mathf.Clamp(PlayerPrefs.GetInt(SpeedPref, 2), 1, 2); } catch { speed = 2; }
            // 먼저 가벼운 대결 화면을 띄우고, 무거운 경기 화면·장면 그림은 그 뒤에서 만듦 (화면이 멈칫하지 않게)
            introParent = parent;
            BuildIntro(parent);
            Active = true;
            Crowd.Want(true, 0f);
            return true;
        }

        // ---------- 경기 전 대결 화면 ----------
        // 1) "우리 팀 VS 상대 팀" (어두운 경기장 배경), "선수 입장 중..." → 그동안 뒤에서 경기 화면과 장면 그림을 만듦
        // 2) 다 되면 "경기 시작!" + 휘슬 → 3) 화면이 걷히며 킥오프
        const int IntroEnter = 0, IntroBuilt = 1, IntroKickoff = 2, IntroDone = 3;
        int introPhase = IntroDone, introFrames;
        double kickAt = -1, kickSetAt;   // 킥오프할 시각 (LiveLink.Now 기준, -1 = 아직)과 그 시각을 정한 때
        float barAtKickSet;              // 킥오프 시각을 정한 순간의 게이지 (그때부터 킥오프에 맞춰 끝까지 참)
        float introT, introPhaseT;
        GameObject introRoot; RectTransform introParent, introVs, introOwn, introOpp, introBar;
        Text introStatus, introKick; CanvasGroup introGroup;

        void BuildIntro(RectTransform parent)
        {
            introPhase = IntroEnter; introFrames = 0; introT = 0f; introPhaseT = 0f; kickAt = -1; barAtKickSet = 0f;
            var r = NewRect("MatchIntro", parent); Anchored(r, 0, 0, 1, 1);
            introRoot = r.gameObject;
            r.gameObject.AddComponent<Image>().color = new Color(.02f, .03f, .05f, 1f);   // 뒤를 가림 (클릭도 막음)
            introGroup = r.gameObject.AddComponent<CanvasGroup>();
            // 배경: 경기장 그림을 어둡게
            var bg = NewRect("Stadium", r); Anchored(bg, 0, 0, 1, 1);
            var bgi = bg.gameObject.AddComponent<Image>(); bgi.sprite = pitchSprite; bgi.preserveAspect = false; bgi.color = new Color(.22f, .24f, .30f, 1f); bgi.raycastTarget = false;
            var shade = NewRect("Shade", r); Anchored(shade, 0, 0, 1, 1);
            shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, .45f);
            // 가운데 띠
            var band = NewRect("Band", r); Anchored(band, 0f, .40f, 1f, .64f);
            band.gameObject.AddComponent<Image>().color = new Color(.03f, .05f, .09f, .88f);
            var top = NewRect("Top", band); Anchored(top, 0, 1, 1, 1); top.offsetMin = new Vector2(0, -4); top.offsetMax = Vector2.zero; top.gameObject.AddComponent<Image>().color = PixelTheme.Accent;
            var bot = NewRect("Bottom", band); Anchored(bot, 0, 0, 1, 0); bot.offsetMax = new Vector2(0, 4); bot.gameObject.AddComponent<Image>().color = PixelTheme.Accent;
            // 두 팀: 유니폼 그림 + 이름 (우리 팀 파랑, 상대 빨강)
            introOwn = NewRect("Own", band); Anchored(introOwn, 0f, 0f, .42f, 1f);
            if (OwnKit > 0) TeamKits.PreviewImage(introOwn, OwnKit, .30f, .40f, .70f, .98f);
            var on = Fit(TextNode(ownName, introOwn, 30, TextAnchor.MiddleCenter, new Color(.62f, .80f, 1f)), 14); Anchored(on.rectTransform, .03f, .04f, .97f, .40f);
            on.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
            introOpp = NewRect("Opp", band); Anchored(introOpp, .58f, 0f, 1f, 1f);
            if (OppKit > 0) TeamKits.PreviewImage(introOpp, OppKit, .30f, .40f, .70f, .98f);
            var op = Fit(TextNode(oppName, introOpp, 30, TextAnchor.MiddleCenter, new Color(1f, .66f, .66f)), 14); Anchored(op.rectTransform, .03f, .04f, .97f, .40f);
            op.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
            var vs = TextNode("VS", band, 64, TextAnchor.MiddleCenter, PixelTheme.Accent);
            introVs = vs.rectTransform; Anchored(introVs, .40f, .1f, .60f, .9f);
            var vo = vs.gameObject.AddComponent<Outline>(); vo.effectColor = new Color(.3f, .15f, 0f, 1f); vo.effectDistance = new Vector2(3f, -3f);
            // 아래: 선수 입장 중... + 진행 막대
            introStatus = TextNode("선수 입장 중", r, 24, TextAnchor.MiddleCenter, Color.white);
            Anchored(introStatus.rectTransform, 0f, .30f, 1f, .36f);
            var barBack = NewRect("Bar", r); Anchored(barBack, .25f, .275f, .75f, .285f); barBack.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, .15f);
            introBar = NewRect("Fill", barBack); Anchored(introBar, 0, 0, 0, 1); introBar.gameObject.AddComponent<Image>().color = PixelTheme.Accent;
            introKick = TextNode("경기 시작!", r, 64, TextAnchor.MiddleCenter, PixelTheme.Accent);
            Anchored(introKick.rectTransform, 0f, .68f, 1f, .80f);
            var ko = introKick.gameObject.AddComponent<Outline>(); ko.effectColor = new Color(.3f, .15f, 0f, 1f); ko.effectDistance = new Vector2(4f, -4f);
            introKick.gameObject.SetActive(false);
            foreach (var g in r.GetComponentsInChildren<Graphic>()) if (g.gameObject != introRoot) g.raycastTarget = false;
            TickIntro(0f);
        }

        void TickIntro(float dt)
        {
            introT += dt; introPhaseT += dt;
            // 두 팀이 양옆에서 미끄러져 들어오고 VS가 찍힘
            float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(introT / 0.45f), 3f);
            if (introOwn != null) introOwn.anchoredPosition = new Vector2(-400f * (1f - slide), 0f);
            if (introOpp != null) introOpp.anchoredPosition = new Vector2(400f * (1f - slide), 0f);
            float vk = Mathf.Clamp01((introT - 0.3f) / 0.25f);
            if (introVs != null) introVs.localScale = Vector3.one * (vk <= 0f ? 0f : 1f + 0.6f * (1f - vk) * (1f - vk));
            if (introPhase == IntroEnter)
            {
                introFrames++;
                if (introFrames >= 3)   // 대결 화면이 그려진 뒤 무거운 경기 화면을 그 뒤에 만듦
                {
                    BuildUi(introParent);
                    Feed("0'", record.playerPlayed || TeamMode ? "킥오프" : "킥오프 (벤치 대기)", NeutralColor);
                    Tick0();
                    introRoot.transform.SetAsLastSibling();
                    introPhase = IntroBuilt; introPhaseT = 0f;
                }
            }
            else if (introPhase == IntroBuilt)
            {
                bool warming = warmStage != null && warmStage.WarmStep(.012f);   // 장면 그림을 넉넉히 (한 프레임 12ms)
                if (!warming) warmStage = null;
                bool ready = (!warming && introT > 1.8f) || introT > 6f;          // 이 기기의 준비가 끝남
                double now = LiveLink.Now;
                if (ready && kickAt < 0)
                {
                    if (Live == null || Live.alone) SetKickoff(now + 0.35);       // 혼자: 게이지를 마저 채우고 바로 시작
                    else
                    {
                        if (!Live.localReady) { Live.localReady = true; if (Live.Ready != null) Live.Ready(); }   // 상대에게 알림
                        if (Live.kickoffAt >= 0) SetKickoff(Live.kickoffAt);    // 두 기기가 정한 같은 순간
                    }
                }
                if (kickAt >= 0 && now >= kickAt)
                {
                    introPhase = IntroKickoff; introPhaseT = 0f;
                    introKick.gameObject.SetActive(true);
                    introStatus.text = "";
                    SoundFx.Play(Sfx.Whistle);
                    Crowd.Cheer(.6f);   // 킥오프 함성
                }
            }
            else if (introPhase == IntroKickoff)
            {
                float k = Mathf.Clamp01(introPhaseT / 0.25f);
                introKick.rectTransform.localScale = Vector3.one * (1f + 0.5f * (1f - k) * (1f - k));
                if (introPhaseT > 0.9f) introGroup.alpha = Mathf.Clamp01(1f - (introPhaseT - 0.9f) / 0.35f);   // 걷힘
                if (introPhaseT > 1.25f)
                {
                    introPhase = IntroDone;
                    UnityEngine.Object.Destroy(introRoot); introRoot = null;
                    return;
                }
            }
            if (introPhase != IntroKickoff && introStatus != null)
            {
                bool waiting = Live != null && !Live.alone && Live.localReady && kickAt < 0;
                introStatus.text = (waiting ? "상대 준비를 기다리는 중" : "선수 입장 중") + new string('.', 1 + (int)(introT * 3f) % 3);
                introBar.anchorMax = new Vector2(IntroBar(), 1f);
            }
        }

        // 킥오프 시각이 정해짐: 그 순간 게이지가 꽉 차도록
        void SetKickoff(double at)
        {
            barAtKickSet = IntroBar();
            kickSetAt = LiveLink.Now;
            kickAt = System.Math.Max(at, kickSetAt);
        }

        // 입장 게이지: 킥오프 시각을 모르는 동안은 천천히 차오르다 85%쯤에서 기다리고,
        // 시각이 정해지면 그때부터 킥오프 순간에 맞춰 끝까지 참 (게이지가 다 찬 순간이 곧 킥오프)
        float IntroBar()
        {
            if (kickAt < 0) return .85f * (1f - Mathf.Exp(-introT / 1.2f));
            double span = kickAt - kickSetAt;
            float k = span <= 0.0001 ? 1f : Mathf.Clamp01((float)((LiveLink.Now - kickSetAt) / span));
            return Mathf.Lerp(barAtKickSet, 1f, k);
        }

        // 경기 화면을 만든 직후 한 번 그려 둠 (대결 화면이 걷혔을 때 바로 보이게)
        void Tick0() { Render(); clockText.text = Minute(); }

        // ---------- 화면 만들기 ----------
        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static void Anchored(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        Text TextNode(string value, Transform parent, int size, TextAnchor anchor, Color color)
        {
            var r = NewRect("Text", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.text = value; t.color = color;
            t.alignment = anchor; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // 칸보다 긴 글자는 칸에 맞게 작아지게 (팀 이름 등)
        static Text Fit(Text t, int min)
        {
            t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        // 테두리가 있는 상자. 안쪽 칸을 돌려줍니다.
        static RectTransform Box(Transform parent, Color edge, Color fill)
        {
            var outer = NewRect("Box", parent);
            outer.gameObject.AddComponent<Image>().color = edge;
            var inner = NewRect("Fill", outer);
            Anchored(inner, 0, 0, 1, 1);
            inner.offsetMin = new Vector2(4, 4); inner.offsetMax = new Vector2(-4, -4);
            inner.gameObject.AddComponent<Image>().color = fill;
            return outer;
        }

        void BuildUi(RectTransform parent)
        {
            var rootRect = NewRect("MatchReplay", parent);
            Anchored(rootRect, 0, 0, 1, 1);
            rootRect.gameObject.AddComponent<Image>().color = new Color(.04f, .06f, .10f, 1);   // 뒤쪽 클릭을 막음
            root = rootRect.gameObject;

            // 위쪽: 점수와 시계
            const float HudBottom = 166f;   // 화면 위쪽에서 점수판 아래 끝까지의 거리
            var hud = Box(rootRect, PixelTheme.PanelEdge, new Color(PixelTheme.Panel.r, PixelTheme.Panel.g, PixelTheme.Panel.b, .86f));
            hud.anchorMin = new Vector2(0, 1); hud.anchorMax = new Vector2(1, 1); hud.pivot = new Vector2(.5f, 1);
            hud.offsetMin = new Vector2(16, -HudBottom); hud.offsetMax = new Vector2(-16, -12);
            var hudInner = hud.GetChild(0) as RectTransform;
            var left = TextNode(ownName, hudInner, 22, TextAnchor.MiddleLeft, new Color(.55f, .75f, 1f));
            Anchored(left.rectTransform, .03f, .60f, .38f, .96f);
            scoreText = TextNode("0 - 0", hudInner, 44, TextAnchor.MiddleCenter, PixelTheme.Text);
            Anchored(scoreText.rectTransform, .38f, .56f, .62f, .99f);
            var right = TextNode(oppName, hudInner, 22, TextAnchor.MiddleRight, new Color(1f, .6f, .6f));
            Anchored(right.rectTransform, .62f, .60f, .97f, .96f);
            // 점유율 막대: 왼쪽 우리 팀 색, 오른쪽 상대 팀 색. 공을 가진 시간만큼 늘어나고 줄어듦
            var posBack = NewRect("Possession", hudInner);
            Anchored(posBack, .03f, .40f, .97f, .52f);
            posBack.gameObject.AddComponent<Image>().color = new Color(.70f, .28f, .28f, 1f);
            possFill = NewRect("Ours", posBack); Anchored(possFill, 0f, 0f, .5f, 1f);
            possFill.gameObject.AddComponent<Image>().color = new Color(.28f, .48f, .85f, 1f);
            possOurs = TextNode("50%", posBack, 13, TextAnchor.MiddleLeft, Color.white); Anchored(possOurs.rectTransform, .01f, 0f, .4f, 1f);
            possTheirs = TextNode("50%", posBack, 13, TextAnchor.MiddleRight, Color.white); Anchored(possTheirs.rectTransform, .6f, 0f, .99f, 1f);
            var posLabel = TextNode("점유율", posBack, 12, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, .85f)); Anchored(posLabel.rectTransform, .3f, 0f, .7f, 1f);
            foreach (var t in new[] { possOurs, possTheirs, posLabel }) t.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .8f);
            possShown = .5f;
            clockText = TextNode("0'", hudInner, 26, TextAnchor.MiddleLeft, PixelTheme.Accent);
            Anchored(clockText.rectTransform, .03f, .02f, .2f, .36f);
            var barBack = NewRect("ClockBack", hudInner); clockBar = barBack;
            Anchored(barBack, .22f, .17f, .69f, .23f);   // 얇은 시간 막대 (아래에 골 시간 글자 자리)
            barBack.gameObject.AddComponent<Image>().color = PixelTheme.BarBack;
            clockFill = NewRect("ClockFill", barBack);
            Anchored(clockFill, 0, 0, 0, 1);
            clockFill.gameObject.AddComponent<Image>().color = PixelTheme.Bar;
            // 배속 버튼: 시계 막대 오른쪽
            for (int i = 0; i < 2; i++)
            {
                int value = i + 1;
                var b = Box(hudInner, PixelTheme.QuietEdge, PixelTheme.QuietFill);
                Anchored(b, i == 0 ? .71f : .845f, .02f, i == 0 ? .835f : .97f, .36f);
                speedEdges[i] = b.GetComponent<Image>();
                speedFills[i] = b.GetChild(0).GetComponent<Image>();
                speedTexts[i] = Fit(TextNode(value + "배속", b.GetChild(0), 18, TextAnchor.MiddleCenter, PixelTheme.Text), 12);
                Anchored(speedTexts[i].rectTransform, 0, 0, 1, 1);
                var button = b.gameObject.AddComponent<Button>();
                button.targetGraphic = speedFills[i];
                button.onClick.AddListener(() => PressSpeed(value));
                speedVotes[i] = VoteLabel(b, -.62f, -.04f);
            }
            RefreshSpeed();

            // 가운데: 코트. 점수판 아래에 두고, 아래쪽 골라인이 기록 띠에 가리지 않도록 아래도 조금 띄웁니다.
            // 점수판은 코트 그림보다 앞에 그립니다.
            var area = NewRect("PitchArea", rootRect);
            Anchored(area, 0, 0, 1, 1);
            area.offsetMin = new Vector2(0, 66f); area.offsetMax = new Vector2(0, -(HudBottom + 8f));
            hud.SetAsLastSibling();
            pitchRect = NewRect("Pitch", area);
            pitchRect.anchorMin = pitchRect.anchorMax = new Vector2(.5f, .5f);
            pitchRect.pivot = new Vector2(.5f, .5f);
            pitchRect.sizeDelta = new Vector2(100, 100);
            var fitter = pitchRect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fitter.aspectRatio = ImgW / ImgH;
            var pitchImage = pitchRect.gameObject.AddComponent<Image>();
            pitchImage.sprite = pitchSprite; pitchImage.raycastTarget = false;

            // 선수 점은 두 팀 유니폼 무늬로 칠합니다 (골키퍼는 초록, 내 선수는 금색 테두리)
            var ownDot = OwnKit > 0 ? TeamKits.Dot(OwnKit, 25, new Color32(255, 255, 255, 238), 2, kitObjects) : blueSprite;
            var oppDot = OppKit > 0 ? TeamKits.Dot(OppKit, 25, new Color32(255, 255, 255, 238), 2, kitObjects) : redSprite;
            int meKit = YouKit > 0 ? YouKit : OwnKit;
            var meDot = meKit > 0 ? TeamKits.Dot(meKit, 35, new Color32(255, 205, 61, 252), 4, kitObjects) : youSprite;
            for (int i = 0; i < 22; i++)
            {
                var r = NewRect(i < 11 ? "Ours" + i : "Theirs" + (i - 11), pitchRect);
                var img = r.gameObject.AddComponent<Image>();
                img.sprite = i == youSlot ? meDot : ((i % 11) == 0 ? greenSprite : ((i < 11) != Mirror ? ownDot : oppDot));
                img.raycastTarget = false;
                dotRects[i] = r;
            }
            ballRect = NewRect("Ball", pitchRect);
            var ballImage = ballRect.gameObject.AddComponent<Image>();
            ballImage.sprite = ballSprite; ballImage.raycastTarget = false;
            for (int i = 0; i < 11; i++)   // 우리 팀 선수 이름표 (포지션 + 이름)
            {
                ownLabelRects[i] = null;
                if (OwnLabels == null || i >= OwnLabels.Length || string.IsNullOrEmpty(OwnLabels[i])) continue;
                var lr = NewRect("OwnName" + i, pitchRect);
                var lt = TextNode(OwnLabels[i], lr, 14, TextAnchor.MiddleCenter, Color.white);
                Anchored(lt.rectTransform, 0, 0, 1, 1);
                lt.horizontalOverflow = HorizontalWrapMode.Overflow;
                lt.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .85f);
                ownLabelRects[i] = lr;
            }
            // 굴절 번쩍임: 공이 수비에 맞은 자리에서 잠깐 퍼지는 고리
            deflectRect = NewRect("Deflect", pitchRect);
            deflectImage = deflectRect.gameObject.AddComponent<Image>(); deflectImage.sprite = RingSprite(); deflectImage.raycastTarget = false;
            deflectImage.color = new Color(1f, .95f, .6f, 0f);
            lastDeflect = 0; deflectT = 9f;
            // 오프사이드 선: 패스 순간 마지막 수비수 라인(노란 선)과 그때 받는 선수가 있던 자리(노란 점)
            offLineRect = NewRect("OffsideLine", pitchRect);
            var oli = offLineRect.gameObject.AddComponent<Image>(); oli.color = new Color(1f, .85f, .2f, .9f); oli.raycastTarget = false;
            offMarkRect = NewRect("OffsideMark", pitchRect);
            var omi = offMarkRect.gameObject.AddComponent<Image>(); omi.color = new Color(1f, .85f, .2f, .75f); omi.raycastTarget = false;
            offDefRect = NewRect("OffsideDefender", pitchRect);   // 패스 순간 라인을 만든 수비 자리 (흰 표시)
            var odi = offDefRect.gameObject.AddComponent<Image>(); odi.color = new Color(1f, 1f, 1f, .7f); odi.raycastTarget = false;
            offLineRect.gameObject.SetActive(false); offMarkRect.gameObject.SetActive(false); offDefRect.gameObject.SetActive(false);
            offShown = 0; offPanelT = 0f;
            youLabel = NewRect("YouLabel", pitchRect);
            var youText = TextNode("나", youLabel, 18, TextAnchor.MiddleCenter, PixelTheme.Accent);
            Anchored(youText.rectTransform, 0, 0, 1, 1);
            youLabel.gameObject.SetActive(false);   // 내 선수 위 "나" 표시는 쓰지 않음 (금색 테두리 점과 아래 이름표로 구분)
            callBox = NewRect("Call", pitchRect);
            callBox.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.86f);
            callBox.GetComponent<Image>().raycastTarget = false;
            callGroup = callBox.gameObject.AddComponent<CanvasGroup>(); callGroup.blocksRaycasts = false;
            var stripe = NewRect("Stripe", callBox); Anchored(stripe, 0f, 0f, 0.035f, 1f);   // 왼쪽 띠: 공을 가진 팀 색
            callStripe = stripe.gameObject.AddComponent<Image>(); callStripe.raycastTarget = false;
            callLabel = TextNode("", callBox, 24, TextAnchor.MiddleCenter, Color.white);
            Anchored(callLabel.rectTransform, 0.06f, 0.06f, 0.97f, 0.94f);
            Fit(callLabel, 14);   // 긴 판정("골키퍼 선방 · 코너킥")은 상자에 맞게 작아짐
            callLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
            callBox.gameObject.SetActive(false);

            // 사건 카드 (골!, 실점, 하프타임, 경기 종료, 페널티킥): 중계 화면처럼 경기장을 가로지르는 띠
            //  어두운 띠 + 팀 색 물결, 위아래 팀 색 선, 양 끝 팀 색 블록, 큰 제목 / 설명 / 점수
            eventCard = NewRect("EventCard", area);
            eventCard.anchorMin = new Vector2(0f, .56f); eventCard.anchorMax = new Vector2(1f, .80f);
            eventCard.offsetMin = eventCard.offsetMax = Vector2.zero;
            eventGroup = eventCard.gameObject.AddComponent<CanvasGroup>(); eventGroup.blocksRaycasts = false; eventGroup.interactable = false;
            var band = eventCard.gameObject.AddComponent<Image>(); band.color = new Color(.03f, .05f, .09f, .9f); band.raycastTarget = false;
            var fillRect = NewRect("Tint", eventCard); Anchored(fillRect, 0, 0, 1, 1);
            eventFill = fillRect.gameObject.AddComponent<Image>(); eventFill.raycastTarget = false;
            var top = NewRect("TopLine", eventCard); Anchored(top, 0, 1, 1, 1); top.offsetMin = new Vector2(0, -5); top.offsetMax = Vector2.zero;
            eventEdge = top.gameObject.AddComponent<Image>(); eventEdge.raycastTarget = false;
            var bottom = NewRect("BottomLine", eventCard); Anchored(bottom, 0, 0, 1, 0); bottom.offsetMin = Vector2.zero; bottom.offsetMax = new Vector2(0, 5);
            eventEdge2 = bottom.gameObject.AddComponent<Image>(); eventEdge2.raycastTarget = false;
            var accL = NewRect("AccentL", eventCard); Anchored(accL, 0, 0, .035f, 1);
            eventAccentL = accL.gameObject.AddComponent<Image>(); eventAccentL.raycastTarget = false;
            var accR = NewRect("AccentR", eventCard); Anchored(accR, .965f, 0, 1, 1);
            eventAccentR = accR.gameObject.AddComponent<Image>(); eventAccentR.raycastTarget = false;
            eventTitle = TextNode("", eventCard, 56, TextAnchor.MiddleCenter, Color.white);
            eventTitleRect = eventTitle.rectTransform;
            Anchored(eventTitleRect, .05f, .46f, .95f, 1f);
            var titleOutline = eventTitle.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0, 0, 0, .9f); titleOutline.effectDistance = new Vector2(3, -3);
            eventSub = Fit(TextNode("", eventCard, 22, TextAnchor.MiddleCenter, Color.white), 14);
            Anchored(eventSub.rectTransform, .06f, .25f, .94f, .48f);
            eventScore = Fit(TextNode("", eventCard, 22, TextAnchor.MiddleCenter, PixelTheme.Accent), 14);
            Anchored(eventScore.rectTransform, .06f, .04f, .94f, .27f);
            eventCard.gameObject.SetActive(false);
            BuildOffsidePanel(rootRect);

            // 아래쪽: 내 선수 기록, 진행 기록, 건너뛰기 (경기장 가장자리 위에 반투명 띠를 깔아 글자가 잘 보이게 함)
            var bottomBand = NewRect("BottomBand", rootRect);
            bottomBand.anchorMin = new Vector2(0, 0); bottomBand.anchorMax = new Vector2(1, 0);
            bottomBand.pivot = new Vector2(.5f, 0);
            bottomBand.offsetMin = Vector2.zero; bottomBand.offsetMax = new Vector2(0, 146);
            bottomBand.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, .78f);
            bottomBand.gameObject.GetComponent<Image>().raycastTarget = false;
            // 내 기록 칩: 골 / 도움 / 슈팅 / 패스 / 태클
            chipRow = NewRect("Chips", rootRect);
            chipRow.anchorMin = new Vector2(0, 0); chipRow.anchorMax = new Vector2(1, 0); chipRow.pivot = new Vector2(0, 0);
            chipRow.offsetMin = new Vector2(16, 102); chipRow.offsetMax = new Vector2(-16, 140);
            var chipLayout = chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            chipLayout.spacing = 6; chipLayout.childControlWidth = true; chipLayout.childControlHeight = true;
            chipLayout.childForceExpandWidth = true; chipLayout.childForceExpandHeight = true;
            System.Array.Clear(chipValues, 0, chipValues.Length);   // 지난 경기 칸 지우기 (골키퍼는 4칸)
            string[] chipNames = TeamMode ? new[] { "유효슈팅", "패스", "태클", "선방" }   // 감독 커리어: 우리 팀 기록 (유효슈팅/슈팅, 패스·태클은 성공/시도, 선방은 횟수)
                : youPosition == Position.Goalkeeper
                ? new[] { "선방", "실점", "선방률", "패스" }   // 골키퍼: 골·도움 대신 (4칸)
                : new[] { "골", "도움", "유효슈팅", "패스", "태클" };
            for (int i = 0; i < chipNames.Length; i++)
            {
                var chip = NewRect("Chip", chipRow);
                chip.gameObject.AddComponent<Image>().color = new Color(.12f, .16f, .25f, .95f);
                var label = Fit(TextNode(chipNames[i], chip, 16, TextAnchor.MiddleLeft, PixelTheme.TextDim), 10);
                Anchored(label.rectTransform, .07f, 0, TeamMode ? .52f : .45f, 1);
                chipValues[i] = Fit(TextNode("0", chip, 22, TextAnchor.MiddleRight, PixelTheme.Accent), 14);
                Anchored(chipValues[i].rectTransform, .45f, .05f, .94f, .95f);
            }
            benchText = TextNode("벤치 대기 중", rootRect, 20, TextAnchor.MiddleCenter, PixelTheme.TextDim);
            benchText.rectTransform.anchorMin = new Vector2(0, 0); benchText.rectTransform.anchorMax = new Vector2(1, 0); benchText.rectTransform.pivot = new Vector2(0, 0);
            benchText.rectTransform.offsetMin = new Vector2(16, 102); benchText.rectTransform.offsetMax = new Vector2(-16, 140);
            chipRow.gameObject.SetActive(youSlot >= 0 || TeamMode); benchText.gameObject.SetActive(youSlot < 0 && !TeamMode);
            // 진행 기록: 분 배지 + 내용, 3줄
            for (int i = 0; i < FeedRows; i++)
            {
                var row = NewRect("FeedRow", rootRect);
                row.anchorMin = new Vector2(0, 0); row.anchorMax = new Vector2(1, 0); row.pivot = new Vector2(0, 0);
                float y = 12f + (FeedRows - 1 - i) * 29f;   // 0번이 맨 위(오래됨), 마지막이 맨 아래(최신)
                row.offsetMin = new Vector2(16, y); row.offsetMax = new Vector2(-188, y + 26f);
                var badge = NewRect("Minute", row);
                badge.anchorMin = new Vector2(0, 0); badge.anchorMax = new Vector2(0, 1); badge.pivot = new Vector2(0, .5f);
                badge.sizeDelta = new Vector2(52, 0); badge.anchoredPosition = Vector2.zero;
                feedBadges[i] = badge.gameObject.AddComponent<Image>(); feedBadges[i].raycastTarget = false;
                feedMinutes[i] = TextNode("", badge, 17, TextAnchor.MiddleCenter, Color.white);
                Anchored(feedMinutes[i].rectTransform, 0, 0, 1, 1);
                feedLines[i] = TextNode("", row, 19, TextAnchor.MiddleLeft, PixelTheme.Text);
                Anchored(feedLines[i].rectTransform, 0, 0, 1, 1);
                feedLines[i].rectTransform.offsetMin = new Vector2(60, 0);
                Fit(feedLines[i], 13);
                row.gameObject.SetActive(false);
            }
            var skip = Box(rootRect, PixelTheme.QuietEdge, PixelTheme.QuietFill);
            skip.anchorMin = skip.anchorMax = new Vector2(1, 0); skip.pivot = new Vector2(1, 0);
            skip.anchoredPosition = new Vector2(-16, Live != null ? 44 : 16); skip.sizeDelta = new Vector2(160, 76);   // 실시간 대전: 아래에 투표 글자 자리
            var skipButton = skip.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = skip.GetChild(0).GetComponent<Image>();
            skipButton.onClick.AddListener(PressSkip);
            skipVote = VoteLabel(skip, -.40f, -.02f);
            var skipText = TextNode("건너뛰기", skip.GetChild(0), 26, TextAnchor.MiddleCenter, PixelTheme.Text);
            Anchored(skipText.rectTransform, 0, 0, 1, 1);

            // 내 골 세리머니 (평소에는 숨김)
            var sceneStage = SceneArt != null && SceneArt.Available ? new TrainingStageView(SceneArt) : null;
            if (sceneStage != null) sceneStage.AllyKit = OwnKit;   // 장면 속 동료는 팀 유니폼 (내가 골키퍼여도)
            celebration = new GoalCelebration(font, rootRect, goalFrames, sceneStage);
            warmStage = sceneStage;
            if (warmStage != null) warmStage.Prewarm(OppKit > 0 ? OppKit : -1);   // 장면 그림은 경기 중에 조금씩 미리 만듦
        }

        // ---------- 매 프레임 ----------
        // 관중의 긴장감 (0~1): 공이 골문에 가까울수록, 세트피스·득점 장면일수록 커짐
        public float CrowdMood
        {
            get
            {
                if (!Active || engine == null) return 0f;
                if (celebration != null && celebration.Active) return .40f;   // 골·수비 장면: 숨죽이다가, 결정적인 순간에 환호(Cheer)
                if (finishing) return .15f;
                float toGoal = Mathf.Min(engine.ballY, MatchReplayEngine.L - engine.ballY);
                float near = Mathf.Clamp01((30f - toGoal) / 30f);
                float mood = .05f + .30f * near * near;
                if (engine.SetPieceFocus) mood = Mathf.Max(mood, .34f);
                if (engine.Celebrating) mood = Mathf.Max(mood, .40f);
                return mood;
            }
        }

        TrainingStageView warmStage;
        static Sprite ring;
        static Sprite RingSprite()   // 굴절 표시용 고리 (한 번 만들어 계속 씀)
        {
            if (ring != null) return ring;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - 15.5f, y - 15.5f).magnitude;
                    tex.SetPixel(x, y, d > 11.5f && d < 15f ? Color.white : Color.clear);
                }
            tex.Apply(false, true);
            ring = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
            return ring;
        }
        RectTransform deflectRect; Image deflectImage; int lastDeflect; float deflectT = 9f, dfX, dfY;   // 굴절 번쩍임   // 장면 그림을 아직 미리 만드는 중인 무대

        public void Tick(float deltaSeconds)
        {
            if (!Active) return;
            if (introPhase < IntroDone) { TickIntro(Mathf.Min(deltaSeconds, 0.1f)); return; }
            if (warmStage != null && !warmStage.WarmStep(.004f)) warmStage = null;   // 한 프레임에 4ms까지만
            float dt = Mathf.Min(deltaSeconds, 0.1f);
            UpdateBanner(dt);
            if (scorePulse > 0f)   // 골이 나면 점수가 커지며 팀 색으로 번쩍
            {
                scorePulse -= dt;
                float k = Mathf.Clamp01(scorePulse / 0.8f);
                float s = 1f + 0.35f * k;
                scoreText.rectTransform.localScale = new Vector3(s, s, 1f);
                scoreText.color = Color.Lerp(PixelTheme.Text, scoreFlash, k);
            }

            if (celebration != null && celebration.Active)   // 골 세리머니 동안 경기는 멈춤
            {
                celebration.Tick(dt);
                return;
            }
            if (holdT > 0f) { holdT -= dt; TickOffsidePanel(dt); Render(); return; }   // '후반 시작' 안내·오프사이드 판독 창이 닫힐 때까지 경기는 멈춤
            TickOffsidePanel(dt);
            if (finishing)
            {
                finishT -= dt;
                if (finishT <= 0f) Close();
                return;
            }

            // 시계: 아직 끝나지 않은 장면이 있으면 90분에서 기다립니다.
            // 코너킥·페널티킥·골문 앞 프리킥은 절반 속도 (시계도 같이 느려져 장면 순서는 그대로)
            // 세트피스·재개·세리머니는 조금 느리게. 갑자기 바뀌지 않고 부드럽게 느려지고 빨라짐
            float paceTarget = engine.SetPieceFocus ? 0.55f : engine.RestartFocus ? 0.65f : engine.Celebrating ? 0.5f : 1f;
            paceNow = Mathf.MoveTowards(paceNow, paceTarget, dt * 1.6f);
            float pace = paceNow * (speed == 2 ? 0.64f : 0.32f);   // 2배속은 1배속의 정확히 두 배
            if (Live != null) pace *= FollowHost(pace);             // 실시간 대전: 초대받은 쪽은 초대한 쪽과 같은 걸음이 되도록
            TickLive(dt * SimSpeed * pace, dt);
        }

        // 실제 경기: 엔진이 정해진 크기의 걸음으로만 진행 (보는 속도와 상관없이 결과를 계산한 경기와 똑같음). 시계도 엔진의 시계
        float simAcc;
        void TickLive(float sim, float dt)
        {
            simAcc = Mathf.Min(simAcc + sim, 1f);
            while (simAcc >= MatchReplayEngine.FixedDt && !engine.Finished)
            {
                SnapPrev();
                engine.Tick();
                LiveStep();
                simAcc -= MatchReplayEngine.FixedDt;
                if (celebration != null && celebration.Active) break;   // 골·도움·선방 장면이 시작되면 경기를 바로 멈춤
                if (engine.OffsideShown != offShown)   // 오프사이드 판정: 패스 순간 장면을 잠깐 보여 줌 (VAR처럼)
                {
                    offShown = engine.OffsideShown;
                    holdT = Mathf.Max(holdT, OffsideReplay); offPanelT = OffsideReplay;
                    ShowOffsidePanel();
                }
                if (holdT > 0f) { simAcc = 0f; SnapPrev(); break; }               // '후반 시작' 안내 동안 멈춤
            }
            clock = engine.Clock;
            if (engine.CallId != lastCallId)
            {
                lastCallId = engine.CallId;
                ShowCall(engine.CallText, Mirror && engine.CallTeam >= 0 ? 1 - engine.CallTeam : engine.CallTeam);
                if (engine.CallFoul) SoundFx.Play(Sfx.Whistle, 0.8f);
            }
            callTimer = Mathf.Max(0f, callTimer - dt);
            Render();
            if (celebration != null && celebration.Active) return;
            if (engine.Finished) EndMatch();
        }

        // 경기장 위 작은 판정 상자 (엔진의 판정, 내 수비)
        string callText = ""; int callTeam = -1; bool callPlaced; float callX, callY;
        void ShowCall(string text, int team)
        {
            callText = text; callTeam = team; callPlaced = false; callTimer = 1.6f;
        }

        // 화면을 이어 그리기 위한 앞 걸음의 자리
        readonly float[] prevX = new float[22], prevY = new float[22];
        float prevBX, prevBY, prevBZ; bool havePrev;
        void SnapPrev()
        {
            for (int i = 0; i < 22; i++) { prevX[i] = engine.dots[i].x; prevY[i] = engine.dots[i].y; }
            prevBX = engine.ballX; prevBY = engine.ballY; prevBZ = engine.ballZ; havePrev = true;
        }

        void EndMatch()
        {
            finishing = true; finishT = 2f;
            SnapStats();
            ShowEvent("경기 종료", goalsFor > goalsAgainst ? "승리!" : goalsFor < goalsAgainst ? "패배" : "무승부", NeutralColor, 2f, ScoreLine());
            Feed(Minute(), "경기 종료", NeutralColor);
        }

        void Render()
        {
            // 엔진은 0.05초 걸음으로만 움직이므로, 화면은 앞 걸음과 지금 걸음 사이를 이어 그림 (1배속에서도 끊기지 않게)
            float a = havePrev ? Mathf.Clamp01(simAcc / MatchReplayEngine.FixedDt) : 1f;
            for (int i = 0; i < 22; i++)
            {
                var d = engine.dots[i];
                float x = Mathf.Lerp(prevX[i], d.x, a), y = Mathf.Lerp(prevY[i], d.y, a);
                PlaceMeters(dotRects[i], x, y, 0f, 30f);   // 내 선수도 같은 크기 (금색 테두리와 "나" 표시로 구분)
                int ls = Mirror ? i - 11 : i;
                if (ls >= 0 && ls < 11 && ownLabelRects[ls] != null) PlacePx(ownLabelRects[ls], MeterX(x), MeterY(y) + 22f, 110f, 18f);   // 이름표는 선수 점 바로 아래
                if (i == youSlot && youSlot >= 0) PlacePx(youLabel, MeterX(x), MeterY(y) - 24f, 52f, 20f);
            }
            PlaceMeters(ballRect, Mathf.Lerp(prevBX, engine.ballX, a), Mathf.Lerp(prevBY, engine.ballY, a), Mathf.Lerp(prevBZ, engine.ballZ, a), 20f);
            if (offLineRect != null)
            {
                bool showOff = false;   // 오프사이드 장면은 따로 띄우는 판독 창에서 보여 줌
                offLineRect.gameObject.SetActive(showOff); offMarkRect.gameObject.SetActive(showOff);
                offDefRect.gameObject.SetActive(showOff && engine.OffsideDefX >= 0f);
                if (showOff)
                {
                    float x0 = MeterX(0f), x1 = MeterX(68f);
                    PlacePx(offLineRect, (x0 + x1) / 2f, MeterY(engine.OffsideLineY), Mathf.Abs(x1 - x0), 3f);
                    PlacePx(offMarkRect, MeterX(engine.OffsideX), MeterY(engine.OffsideY), 14f, 14f);   // 패스 순간 받는 선수 자리 (노란 표시)
                    if (engine.OffsideDefX >= 0f) PlacePx(offDefRect, MeterX(engine.OffsideDefX), MeterY(engine.OffsideDefY), 12f, 12f);
                }
            }
            if (engine.DeflectId != lastDeflect) { lastDeflect = engine.DeflectId; deflectT = 0f; dfX = engine.DeflectX; dfY = engine.DeflectY; }
            if (deflectT < .4f)
            {
                deflectT += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(deflectT / .4f);
                PlaceMeters(deflectRect, dfX, dfY, 0f, Mathf.Lerp(18f, 64f, k));
                deflectImage.color = new Color(1f, .95f, .6f, .85f * (1f - k));
            }
            else if (deflectImage.color.a > 0f) deflectImage.color = new Color(1f, .95f, .6f, 0f);
            if (callTimer > 0f && !string.IsNullOrEmpty(callText))
            {
                callBox.gameObject.SetActive(true);
                callLabel.text = callText;
                callStripe.color = callTeam == 0 ? OurGoalColor : callTeam == 1 ? TheirGoalColor : NeutralColor;
                // 나타난 순간의 공 근처, 경기장 안쪽에 (가장자리 공이면 안쪽으로 당김). 뜬 뒤에는 그 자리에 머묾 (공·선수를 따라다니지 않음)
                const float bw = 250f, bh = 46f;
                if (!callPlaced)
                {
                    callPlaced = true;
                    callX = Mathf.Clamp(MeterX(engine.ballX), FieldLeft + bw / 2f + 6f, FieldRight - bw / 2f - 6f);
                    callY = Mathf.Clamp(MeterY(engine.ballY) - 60f, FieldTop + bh / 2f + 6f, FieldBottom - bh / 2f - 6f);
                }
                PlacePx(callBox, callX, callY, bw, bh);
                float k = 1.6f - callTimer;                                   // 나타난 뒤 흐른 시간
                callGroup.alpha = Mathf.Clamp01(callTimer / 0.3f) * Mathf.Clamp01(k / 0.12f);
                float s = 1f + 0.18f * Mathf.Clamp01(1f - k / 0.15f);         // 처음에 살짝 크게
                callBox.localScale = new Vector3(s, s, 1f);
            }
            else callBox.gameObject.SetActive(false);
            UpdateStatsLine(Mathf.Clamp01(clock / 90f));
            clockText.text = Minute();
            clockFill.anchorMax = new Vector2(Mathf.Clamp01(clock / 90f), 1f);
            if (possFill != null)   // 점유율: 부드럽게 따라감
            {
                float ours = Mirror ? 1f - engine.PossessionOurs : engine.PossessionOurs;
                possShown = Mathf.MoveTowards(possShown, ours, Time.unscaledDeltaTime * 0.25f);
                possFill.anchorMax = new Vector2(Mathf.Clamp(possShown, .02f, .98f), 1f);
                int po = Mathf.RoundToInt(ours * 100f);
                possOurs.text = po + "%"; possTheirs.text = (100 - po) + "%";
            }
        }

        // 미터 좌표를 코트 그림 위의 위치로 바꿉니다. z는 공이 뜬 높이입니다.
        void PlaceMeters(RectTransform rect, float mx, float my, float z, float sizePx)
        {
            PlacePx(rect, MeterX(mx), MeterY(my) - z * 10f, sizePx, sizePx);
        }

        // 경기장 좌표(가로 0~68m, 세로 0~105m)를 그림 픽셀로 바꿉니다. 중앙선을 기준으로 위아래를 따로 맞춥니다.
        // 후반에는 진영이 바뀌므로 경기장을 180도 돌려 그립니다.
        bool Flip { get { return engine != null && engine.SecondHalf != Mirror; } }   // 초대받은 쪽은 반대로 (내 팀이 늘 같은 쪽에서 시작)
        float MeterX(float mx) { if (Flip) mx = 68f - mx; return FieldLeft + mx / 68f * (FieldRight - FieldLeft); }
        float MeterY(float my)
        {
            if (Flip) my = 105f - my;
            return my <= 52.5f
                ? FieldTop + my / 52.5f * (FieldMid - FieldTop)
                : FieldMid + (my - 52.5f) / 52.5f * (FieldBottom - FieldMid);
        }

        void PlacePx(RectTransform rect, float cx, float cy, float w, float h)
        {
            rect.anchorMin = new Vector2((cx - w / 2f) / ImgW, 1f - (cy + h / 2f) / ImgH);
            rect.anchorMax = new Vector2((cx + w / 2f) / ImgW, 1f - (cy - h / 2f) / ImgH);
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }

        // 내 선수의 기록. 패스는 최종 기록을 향해 경기 진행에 맞춰 늘어납니다.
        void UpdateStatsLine(float progress)
        {
            if (chipValues[0] == null) return;
            if (TeamMode)   // 나만의 팀: 유효슈팅/슈팅, 패스 성공/시도, 태클 성공/시도, 선방 횟수 (경기 결과 창과 같은 표기)
            {
                string teamLine = teamOnTarget + "/" + teamShots + "|" + teamPassComp + "/" + teamPassAtt + "|" + teamTackleWon + "/" + teamTackleAtt + "|" + teamSaves;
                if (teamLine == lastStatsLine) return;
                lastStatsLine = teamLine;
                var tp = teamLine.Split('|');
                for (int i = 0; i < chipValues.Length && i < tp.Length; i++) if (chipValues[i] != null) chipValues[i].text = tp[i];
                return;
            }
            if (youSlot < 0) return;
            // 패스: 경기 영상에서 내 선수가 실제로 보낸 패스 (성공/시도). 시간에 따라 늘어나는 숫자가 아님
            int attempted = livePassAtt, completed = livePassComp;
            string line = youPosition == Position.Goalkeeper
                ? yourTackles + "|" + goalsAgainst + "|" + SeasonSystem.SaveRateText(yourTackles, goalsAgainst) + "|" + completed + "/" + attempted
                : yourGoals + "|" + yourAssists + "|" + yourShotsOn + "/" + yourShots + "|" + completed + "/" + attempted + "|" + yourTackles;
            if (line == lastStatsLine) return;
            lastStatsLine = line;
            var parts = line.Split('|');
            for (int i = 0; i < chipValues.Length && i < parts.Length; i++) if (chipValues[i] != null) chipValues[i].text = parts[i];
        }


        // 경기 끝에 내 선수의 기록을 저장된 결과와 똑같이 맞춥니다.
        void SnapStats()
        {
            if (!record.playerPlayed) return;
            yourGoals = record.playerGoals; yourAssists = record.playerAssists;
            yourShots = record.playerShots; yourShotsOn = record.playerShotsOn; yourTackles = record.defensiveActions;
            UpdateStatsLine(1f);
        }

        // ---------- 사건 ----------
        // 시계 글자: 정규 시간이 지나고도 경기가 이어지면 추가 시간 ("45+1'", "90+2'")
        string Minute()
        {
            int m = Mathf.FloorToInt(Mathf.Min(clock, 90f));
            float added = engine != null ? engine.AddedMinutes : 0f;
            if ((m == 45 || m == 90) && added > 0.01f) return m + "+" + Mathf.Max(1, Mathf.CeilToInt(added)) + "'";
            return m + "'";
        }

        // 경기 기록에 남은 득점자 이름 (없으면 null). 영상과 같은 계산으로 만든 기록이라 순서가 같습니다.
        GoalNote NextNote(bool ours)
        {
            if (record.goalNotes == null) return null;
            int want = ours ? ourNote++ : theirNote++, k = 0;
            foreach (var n in record.goalNotes)
                if (n.ours == ours) { if (k == want) return n; k++; }
            return null;
        }

        void OnGoal(ReplayEvent ev)
        {
            var note = NextNote(ev.type == ReplayEventType.GoalOurs);
            if (ev.type == ReplayEventType.GoalOurs) goalsFor++; else goalsAgainst++;
            MarkGoal(ev.type == ReplayEventType.GoalOurs);
            if (ev.type != ReplayEventType.GoalOurs) Crowd.Cheer(.5f);              // 실점: 원정 응원석의 작은 함성
            else if (!ev.youScore && !(ev.youAssist && youSlot >= 0)) Crowd.Cheer(1f);   // 우리 골 (내 골·도움 장면은 장면 속에서)
            bool assistScene = ev.type == ReplayEventType.GoalOurs && !ev.youScore && ev.youAssist && youSlot >= 0;
            if ((!ev.youScore && !assistScene) || !Scenes) SoundFx.Play(ev.type == ReplayEventType.GoalOurs ? Sfx.Goal : Sfx.Conceded);   // 내 골·도움은 장면 속 공이 들어갈 때
            scoreText.text = goalsFor + " - " + goalsAgainst;
            string how = ev.setPiece != SetPiece.None ? " [" + MatchReplayPlan.SetPieceName(ev.setPiece) + "]" : "";
            if (ev.type == ReplayEventType.GoalOurs)
            {
                scorePulse = 0.8f; scoreFlash = new Color(.55f, .75f, 1f);
                string who = note != null ? note.scorer + how + (string.IsNullOrEmpty(note.assist) ? "" : "  (도움 " + note.assist + ")") : ownName + how;
                if (ev.youScore)
                {
                    yourGoals++;
                    Feed(Minute(), "골! 내가 넣었다!" + how + (note != null && !string.IsNullOrEmpty(note.assist) ? "  (도움 " + note.assist + ")" : ""), OurGoalColor);
                    if (Scenes) StartCelebration(ev, note);
                    else ShowEvent("골!", Minute() + "  " + playerName + how, OurGoalColor, 1.8f, ScoreLine());   // 실시간 대전: 한쪽만 멈추는 장면 대신 카드
                }
                else if (assistScene)
                {
                    if (countedAssist != ev) { countedAssist = ev; yourAssists++; }
                    Feed(Minute(), "골! " + who + "  ← 내 도움", OurGoalColor);
                    if (Scenes) StartAssistCelebration(ev, note);
                    else ShowEvent("골!", Minute() + "  " + who + "  ← 내 도움", OurGoalColor, 1.8f, ScoreLine());
                }
                else
                {
                    Feed(Minute(), "골! " + who + (ev.youAssist ? "  ← 내 도움" : ""), OurGoalColor);
                    ShowEvent("골!", Minute() + "  " + who, OurGoalColor, 1.8f, ScoreLine());
                }
            }
            else
            {
                scorePulse = 0.8f; scoreFlash = new Color(1f, .5f, .5f);
                string who = (note != null ? note.scorer : oppName) + how;
                Feed(Minute(), "실점  " + oppName + " " + who, TheirGoalColor);
                ShowEvent("실점", Minute() + "  " + who, TheirGoalColor, 1.6f, ScoreLine());
            }
        }

        // 득점 장면의 페널티킥 선언 (코너킥·프리킥은 경기장 위 판정 글자만)
        // 진영을 바꾼 순간: 휘슬과 함께 '후반 시작' 안내가 잠깐 뜨고, 안내가 닫힌 뒤 경기가 이어짐 (그동안 화면에서만 멈춤)
        void OnHalfTime()
        {
            SoundFx.Play(Sfx.Whistle);
            Feed("45'", "후반 시작", NeutralColor);
            ShowEvent("후반 시작", "", NeutralColor, HalfHold, ScoreLine());
            holdT = HalfHold;
        }
        const float HalfHold = 1f;
        const float OffsideReplay = 3f;   // 오프사이드 판독 창을 보여 주는 시간 (실제 초). 화면을 누르면 바로 닫힘. 창이 닫힌 뒤 프리킥

        // ---------- 오프사이드 판독 창 ----------
        // 경기 화면은 그대로 두고, 가운데에 큰 창을 띄워 패스 순간 장면(라인 근처를 확대)을 보여 줌
        RectTransform offPanel, offField, offLine2, offBall2, offRecvRing, offDefRing, offTap;
        CanvasGroup offGroup; Text offInfo;
        readonly RectTransform[] offDots = new RectTransform[22];
        float offPanelT;

        void BuildOffsidePanel(RectTransform parent)
        {
            offPanel = NewRect("OffsidePanel", parent);
            offPanel.anchorMin = new Vector2(.06f, .28f); offPanel.anchorMax = new Vector2(.94f, .72f);
            offPanel.offsetMin = offPanel.offsetMax = Vector2.zero;
            offGroup = offPanel.gameObject.AddComponent<CanvasGroup>(); offGroup.blocksRaycasts = false; offGroup.interactable = false;
            offPanel.gameObject.AddComponent<Image>().color = new Color(1f, .85f, .2f, .95f);   // 노란 테두리
            var inner = NewRect("Inner", offPanel); Anchored(inner, 0, 0, 1, 1); inner.offsetMin = new Vector2(4, 4); inner.offsetMax = new Vector2(-4, -4);
            inner.gameObject.AddComponent<Image>().color = new Color(.03f, .05f, .09f, .96f);
            var title = TextNode("오프사이드", inner, 34, TextAnchor.MiddleCenter, Color.white);
            Anchored(title.rectTransform, 0f, .86f, 1f, 1f);
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
            offInfo = Fit(TextNode("", inner, 20, TextAnchor.MiddleCenter, PixelTheme.Accent), 12);
            Anchored(offInfo.rectTransform, .03f, .77f, .97f, .87f);
            offField = NewRect("Field", inner); Anchored(offField, .04f, .04f, .96f, .76f);
            offField.gameObject.AddComponent<Image>().color = new Color(.16f, .45f, .22f, 1f);
            offField.gameObject.AddComponent<RectMask2D>();
            offLine2 = NewRect("Line", offField);
            offLine2.gameObject.AddComponent<Image>().color = new Color(1f, .85f, .2f, .95f);
            offRecvRing = NewRect("ReceiverRing", offField); var rr = offRecvRing.gameObject.AddComponent<Image>(); rr.sprite = RingSprite(); rr.color = new Color(1f, .85f, .2f, 1f);
            offDefRing = NewRect("DefenderRing", offField); var dr = offDefRing.gameObject.AddComponent<Image>(); dr.sprite = RingSprite(); dr.color = Color.white;
            for (int i = 0; i < 22; i++)
            {
                offDots[i] = NewRect("Dot" + i, offField);
                var img = offDots[i].gameObject.AddComponent<Image>(); img.raycastTarget = false;
                img.sprite = dotRects[i] != null ? dotRects[i].GetComponent<Image>().sprite : null;
                offDots[i].sizeDelta = new Vector2(30f, 30f);
            }
            offBall2 = NewRect("Ball", offField); var bi = offBall2.gameObject.AddComponent<Image>(); bi.sprite = ballSprite; offBall2.sizeDelta = new Vector2(18f, 18f);
            foreach (var g in offPanel.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            offPanel.gameObject.SetActive(false);
            // 화면 어디를 눌러도 판독 창을 넘김 (골 장면처럼)
            offTap = NewRect("OffsideTap", parent); Anchored(offTap, 0, 0, 1, 1);
            var tapImg = offTap.gameObject.AddComponent<Image>(); tapImg.color = new Color(0f, 0f, 0f, 0f);
            offTap.gameObject.AddComponent<Button>().onClick.AddListener(SkipOffsidePanel);
            offTap.gameObject.SetActive(false);
        }

        // 패스 순간 장면: 오프사이드 라인 주변 가로 44m × 세로 32m를 확대 (화면과 같은 방향)
        void ShowOffsidePanel()
        {
            if (offPanel == null) return;
            var e = engine;
            float cx = Mathf.Clamp(e.OffsideX, 22f, MatchReplayEngine.W - 22f), cy = Mathf.Clamp(e.OffsideLineY, 14f, MatchReplayEngine.L - 14f);
            float x0 = cx - 22f, x1 = cx + 22f, y0 = cy - 16f, y1 = cy + 16f;
            bool flip = Flip;
            System.Func<float, float, Vector2> at = (mx, my) =>
            {
                float u = (mx - x0) / (x1 - x0), v = (my - y0) / (y1 - y0);
                if (flip) { u = 1f - u; v = 1f - v; }
                return new Vector2(u, 1f - v);   // 엔진 y=0이 화면 위쪽
            };
            for (int i = 0; i < 22; i++)
            {
                var p = at(e.OffsideSnapX[i], e.OffsideSnapY[i]);
                bool inside = p.x > -.05f && p.x < 1.05f && p.y > -.05f && p.y < 1.05f;
                offDots[i].gameObject.SetActive(inside);
                offDots[i].anchorMin = offDots[i].anchorMax = p; offDots[i].anchoredPosition = Vector2.zero;
            }
            var b = at(e.OffsideSnapBX, e.OffsideSnapBY);
            offBall2.anchorMin = offBall2.anchorMax = b; offBall2.anchoredPosition = Vector2.zero;
            var l = at(cx, e.OffsideLineY);
            offLine2.anchorMin = new Vector2(0f, l.y); offLine2.anchorMax = new Vector2(1f, l.y); offLine2.sizeDelta = new Vector2(0f, 4f); offLine2.anchoredPosition = Vector2.zero;
            var r = at(e.OffsideX, e.OffsideY);
            offRecvRing.anchorMin = offRecvRing.anchorMax = r; offRecvRing.sizeDelta = new Vector2(46f, 46f); offRecvRing.anchoredPosition = Vector2.zero;
            offDefRing.gameObject.SetActive(e.OffsideDefX >= 0f);
            var d = at(e.OffsideDefX, e.OffsideDefY);
            offDefRing.anchorMin = offDefRing.anchorMax = d; offDefRing.sizeDelta = new Vector2(46f, 46f); offDefRing.anchoredPosition = Vector2.zero;
            offLine2.SetAsLastSibling(); offRecvRing.SetAsLastSibling(); offDefRing.SetAsLastSibling();
            string team = (e.OffsideTeam == 0) != Mirror ? ownName : oppName;
            offInfo.text = team + "  ·  " + Mathf.Max(0.1f, e.OffsideAhead).ToString("0.0") + "m 앞섬";
            offPanel.gameObject.SetActive(true);
            offPanel.SetAsLastSibling();
            offTap.gameObject.SetActive(true); offTap.SetAsLastSibling();
            TickOffsidePanel(0f);
        }

        // 눌러서 넘김: 곧바로 사라지며 경기(프리킥)가 이어짐. 뜬 직후 0.3초는 잘못 누른 것으로 보고 무시
        void SkipOffsidePanel()
        {
            if (Live != null) return;   // 실시간 대전: 한쪽만 넘기면 두 화면의 시간이 어긋나므로 누르지 못함
            if (offPanel == null || !offPanel.gameObject.activeSelf || OffsideReplay - offPanelT < 0.3f) return;
            float left = Mathf.Min(offPanelT, 0.25f);
            holdT = Mathf.Min(holdT, left); offPanelT = left;
        }

        void TickOffsidePanel(float dt)
        {
            if (offPanel == null || !offPanel.gameObject.activeSelf) return;
            offPanelT -= dt;
            if (offPanelT <= 0f) { offPanel.gameObject.SetActive(false); offTap.gameObject.SetActive(false); return; }
            float e = OffsideReplay - offPanelT;
            float k = Mathf.Clamp01(e / 0.15f) * Mathf.Clamp01(offPanelT / 0.25f);
            offGroup.alpha = k;
            float s = 0.9f + 0.1f * Mathf.Clamp01(e / 0.15f);
            offPanel.localScale = new Vector3(s, s, 1f);
        }
        float holdT;   // 화면에서 경기를 잠깐 멈춰 둔 남은 시간 (실제 초)

        void OnSetPiece(ReplayEvent ev)
        {
            if (ev.setPiece != SetPiece.Penalty) return;
            bool ours = ev.type == ReplayEventType.GoalOurs;
            SoundFx.Play(Sfx.Whistle, 0.7f);
            Crowd.Cheer(.65f);
            ShowEvent("페널티킥!", Minute() + "  " + (ours ? ownName : oppName), ours ? OurGoalColor : TheirGoalColor, 1.3f);
        }

        void OnShot(ReplayEvent ev)
        {
            if (ev.type == ReplayEventType.SaveYou) { OnKeeperSave(ev); return; }
            if (ev.type != ReplayEventType.ShotYou) return;   // 동료·상대의 빗나간 슈팅은 진행 기록에 남기지 않음 (관중 반응과 선방만)
            Feed(Minute(), ev.post ? "내 슈팅, 골대 맞고 나옴" : ev.saved ? "내 슈팅, 골키퍼 선방" : "내 슈팅, 골문을 벗어남", NeutralColor);
        }

        void OnShotTaken(ReplayEvent ev) { yourShots++; if (ev.onTarget) yourShotsOn++; }

        void OnTackle(ReplayEvent ev)
        {
            yourTackles++;
            // 결정적인 태클만 장면으로: 우리 골문 앞 30m 안에서 막았을 때. 나머지는 짧은 카드만
            bool scene = Scenes && engine.OurBallDepth < 30f / MatchReplayEngine.L;
            var kind = ev.defense >= 0 ? (TrainingStageDrills.DefenseScene)ev.defense : DefenseFor(youPosition, clock, yourTackles);   // 실제 경기: 실제로 한 수비
            Feed(Minute(), playerName + " " + GoalCelebration.DefenseCaption(kind), TackleColor);
            if (scene)
            {
                defenseShown++;
                bannerT = 0f; eventCard.gameObject.SetActive(false);
                celebration.Play(new GoalInfo
                {
                    oppKit = OppKit > 0 ? OppKit : -1,
                minute = Minute(), scorer = playerName, isDefense = true, defense = kind, how = "", assist = "",
                    ownName = ownName, oppName = oppName, goalsFor = goalsFor, goalsAgainst = goalsAgainst, matchGoals = yourTackles
                });
                return;
            }
            SoundFx.Play(Sfx.Tackle, 0.8f);
            Crowd.Cheer(.55f);
            ShowCall(playerName + " · 수비", 0);   // 작은 판정 상자로 (큰 카드 없이)
        }

        // 골키퍼인 내 선방: 경기마다 두 번까지 선방 장면 (첫 선방, 그리고 페널티킥 선방은 언제나). 나머지는 짧은 카드만
        void OnKeeperSave(ReplayEvent ev)
        {
            yourTackles++;
            var kind = ev.setPiece == SetPiece.Penalty ? TrainingStageDrills.DefenseScene.PenaltySave
                     : ev.setPiece == SetPiece.Corner ? TrainingStageDrills.DefenseScene.CornerCatch
                     : (Mathf.Abs((int)(clock * 7.3f)) + yourTackles) % 3 == 0 ? TrainingStageDrills.DefenseScene.OneOnOne : TrainingStageDrills.DefenseScene.Save;
            string feed = playerName + " " + GoalCelebration.DefenseCaption(kind);
            Feed(Minute(), feed, TackleColor);
            bool scene = Scenes && (defenseShown == 0 || kind == TrainingStageDrills.DefenseScene.PenaltySave || (defenseShown == 1 && clock >= 60f));
            if (scene)
            {
                defenseShown++;
                bannerT = 0f; eventCard.gameObject.SetActive(false);
                celebration.Play(new GoalInfo
                {
                    oppKit = OppKit > 0 ? OppKit : -1, keeper = true,
                    minute = Minute(), scorer = playerName, isDefense = true, defense = kind, how = "", assist = "",
                    ownName = ownName, oppName = oppName, goalsFor = goalsFor, goalsAgainst = goalsAgainst, matchGoals = yourTackles
                });
                return;
            }
            SoundFx.Play(Sfx.Tackle, 0.8f);
            Crowd.Cheer(.8f);
            ShowEvent(feed, Minute(), TackleColor, 0.9f);
        }

        // 수비 장면 종류: 포지션마다 자주 나오는 수비가 다름 (수비수는 블록·걷어내기, 미드필더는 가로채기, 공격수는 전방 압박 태클)
        static TrainingStageDrills.DefenseScene DefenseFor(Position pos, float minute, int count)
        {
            int[] w = pos == Position.Defender ? new[] { 3, 3, 2, 2 } : pos == Position.Midfielder ? new[] { 4, 1, 0, 5 } : new[] { 6, 0, 0, 4 };
            int total = w[0] + w[1] + w[2] + w[3];
            int r = Mathf.Abs((int)(minute * 7.3f) * 31 + count * 17) % total;   // 같은 경기 영상이면 같은 장면
            for (int i = 0; i < 4; i++) { if (r < w[i]) return (TrainingStageDrills.DefenseScene)i; r -= w[i]; }
            return TrainingStageDrills.DefenseScene.Tackle;
        }


        // 골 장면 종류: 세트피스면 그 장면, 헤딩이면 크로스 헤딩, 도움이 있으면 패스 받아 슈팅, 아니면 드리블 돌파
        static TrainingStageDrills.GoalScene SceneFor(ReplayEvent ev)
        {
            if (ev.setPiece == SetPiece.Penalty) return TrainingStageDrills.GoalScene.Penalty;
            if (ev.setPiece == SetPiece.FreeKick) return TrainingStageDrills.GoalScene.FreeKick;
            if (ev.setPiece == SetPiece.Corner) return TrainingStageDrills.GoalScene.Corner;
            if (ev.header) return TrainingStageDrills.GoalScene.Cross;
            if (ev.longShot) return TrainingStageDrills.GoalScene.LongShot;
            return ev.assisterSlot >= 0 ? TrainingStageDrills.GoalScene.Pass : TrainingStageDrills.GoalScene.Dribble;
        }

        // 내 도움 장면 종류: 코너킥, 크로스(동료 헤딩), 슈팅 자리로 내준 패스(동료 중거리), 그 밖에는 스루 패스
        static TrainingStageDrills.GoalScene AssistSceneFor(ReplayEvent ev)
        {
            if (ev.assisterSlot == 0)   // 골키퍼인 내 도움: 롱킥 또는 빠른 배급
                return ((int)ev.minute) % 2 == 0 ? TrainingStageDrills.GoalScene.KeeperKick : TrainingStageDrills.GoalScene.KeeperRoll;
            // 코너킥으로 올린 공이면 받은 선수가 헤딩이 아니라 잡아서 찼어도 코너킥 도움 (크로스도 같음)
            if (ev.setPiece == SetPiece.Corner || ev.assistKind == MatchReplayEngine.AssistCorner) return TrainingStageDrills.GoalScene.Corner;
            if (ev.header || ev.assistKind == MatchReplayEngine.AssistCross) return TrainingStageDrills.GoalScene.Cross;
            if (ev.longShot) return TrainingStageDrills.GoalScene.LongShot;
            return TrainingStageDrills.GoalScene.Pass;
        }

        void StartAssistCelebration(ReplayEvent ev, GoalNote note)
        {
            bannerT = 0f; eventCard.gameObject.SetActive(false);
            celebration.Play(new GoalInfo
            {
                oppKit = OppKit > 0 ? OppKit : -1,
                minute = Minute(), scorer = playerName, isAssist = true, partner = note != null ? note.scorer : "",
                scene = AssistSceneFor(ev), how = "", assist = "",
                ownName = ownName, oppName = oppName, goalsFor = goalsFor, goalsAgainst = goalsAgainst,
                matchGoals = yourAssists, seasonGoal = SeasonAssistsBefore >= 0 ? SeasonAssistsBefore + yourAssists : 0
            });
        }

        void StartCelebration(ReplayEvent ev, GoalNote note)
        {
            bannerT = 0f; eventCard.gameObject.SetActive(false);
            celebration.Play(new GoalInfo
            {
                oppKit = OppKit > 0 ? OppKit : -1,
                minute = Minute(), scorer = playerName,
                how = ((ev.setPiece != SetPiece.None ? MatchReplayPlan.SetPieceName(ev.setPiece) : "") + (ev.header ? " 헤딩" : "") + (ev.longShot ? " 중거리" : "")).Trim(),
                scene = SceneFor(ev),
                assist = note != null ? note.assist : "",
                ownName = ownName, oppName = oppName, goalsFor = goalsFor, goalsAgainst = goalsAgainst,
                matchGoals = yourGoals, seasonGoal = SeasonGoalsBefore >= 0 ? SeasonGoalsBefore + yourGoals : 0
            });
        }

        // 사건 카드: 띠가 가운데에서 양옆으로 쫙 펼쳐지고, 제목이 크게 찍히듯 들어온 뒤, 끝에 얇아지며 사라집니다.
        // score: 점수 줄 (없으면 숨김)
        void ShowEvent(string title, string sub, Color color, float seconds, string score = null)
        {
            eventTitle.text = title; eventSub.text = sub;
            eventScore.text = score ?? "";
            eventSub.rectTransform.anchorMin = new Vector2(.06f, string.IsNullOrEmpty(score) ? .1f : .25f);   // 점수가 없으면 설명이 아래로
            Color line = Color.Lerp(color, Color.white, 0.3f);
            eventEdge.color = line; eventEdge2.color = line;
            eventAccentL.color = color; eventAccentR.color = color;
            eventFill.color = new Color(color.r, color.g, color.b, .28f);
            bannerDur = seconds; bannerT = seconds;
            eventCard.gameObject.SetActive(true);
            UpdateBanner(0f);
        }

        // 시간 막대 위 골 표시: 골이 난 시간에 팀 색 눈금 (막대 위아래로 조금 튀어나옴)
        void MarkGoal(bool ours)
        {
            if (clockBar == null) return;
            var m = NewRect("GoalMark", clockBar);
            float x = Mathf.Clamp01(clock / 90f);
            m.anchorMin = new Vector2(x, 0f); m.anchorMax = new Vector2(x, 1f);
            m.pivot = new Vector2(.5f, .5f); m.anchoredPosition = Vector2.zero; m.sizeDelta = new Vector2(5f, 10f);
            var img = m.gameObject.AddComponent<Image>(); img.raycastTarget = false;
            img.color = ours ? new Color(.45f, .7f, 1f, 1f) : new Color(1f, .45f, .45f, 1f);
            var ol = m.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0f, 0f, 0f, .85f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            m.SetAsLastSibling();   // 채워지는 막대보다 앞에
            // 눈금 아래 골 시간
            var label = TextNode(Minute().Replace("'", ""), m, 14, TextAnchor.UpperCenter, img.color);
            var lr = label.rectTransform; lr.anchorMin = new Vector2(.5f, 0f); lr.anchorMax = new Vector2(.5f, 0f); lr.pivot = new Vector2(.5f, 1f);
            lr.sizeDelta = new Vector2(60f, 18f); lr.anchoredPosition = new Vector2(0f, -1f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
        }

        string ScoreLine() { return ownName + "    " + goalsFor + " - " + goalsAgainst + "    " + oppName; }

        void UpdateBanner(float dt)
        {
            if (bannerT <= 0f || eventCard == null) return;
            bannerT -= dt;
            if (bannerT <= 0f) { eventCard.gameObject.SetActive(false); return; }
            float e = bannerDur - bannerT;
            float open = Mathf.Clamp01(e / 0.22f); open = 1f - (1f - open) * (1f - open) * (1f - open);   // 펼쳐짐 (빠르게 시작해 부드럽게 멈춤)
            float close = Mathf.Clamp01(bannerT / 0.25f);                                                // 끝에 얇아짐
            eventCard.localScale = new Vector3(open, Mathf.Lerp(0.2f, 1f, close), 1f);
            float punch = Mathf.Clamp01((e - 0.08f) / 0.22f);                                            // 제목: 크게 찍힌 뒤 제자리
            float ts = 1f + 0.5f * (1f - punch) * (1f - punch);
            eventTitleRect.localScale = new Vector3(ts, ts, 1f);
            eventGroup.alpha = Mathf.Clamp01(e / 0.08f) * close;
        }

        // 진행 기록에 한 줄 추가 (분 배지 색 = 사건 종류)
        void Feed(string minute, string text, Color color)
        {
            feedItems.Add((minute, text, color));
            while (feedItems.Count > FeedRows) feedItems.RemoveAt(0);
            for (int i = 0; i < FeedRows; i++)
            {
                int item = i - (FeedRows - feedItems.Count);   // 맨 아래 줄이 최신
                var row = feedLines[i].transform.parent.gameObject;
                if (item < 0) { row.SetActive(false); continue; }
                row.SetActive(true);
                var f = feedItems[item];
                float fade = i == FeedRows - 1 ? 1f : (i == FeedRows - 2 ? 0.75f : 0.5f);
                feedBadges[i].color = new Color(f.color.r, f.color.g, f.color.b, fade);
                feedMinutes[i].text = f.minute;
                feedLines[i].text = f.text;
                feedLines[i].color = new Color(PixelTheme.Text.r, PixelTheme.Text.g, PixelTheme.Text.b, fade);
            }
        }

        // ---------- 실시간 대전 (두 기기가 같은 경기를 함께 봄) ----------
        int Us { get { return Mirror ? 1 : 0; } }   // 엔진에서 내 팀 번호
        // 골·도움·수비 장면 (경기를 멈추고 보여 줌, 누르면 닫힘). 실시간 대전에서는 한쪽 기기만 멈춰 두 화면이 어긋나므로 쓰지 않음
        bool Scenes { get { return celebration != null && Live == null; } }

        // 엔진의 사건을 내 쪽에서 본 것으로 (초대받은 쪽은 엔진의 '우리 골'이 상대 골)
        ReplayEvent Side(ReplayEvent ev)
        {
            if (!Mirror || ev == null) return ev;
            if (ev.type == ReplayEventType.GoalOurs) ev.type = ReplayEventType.GoalTheirs;
            else if (ev.type == ReplayEventType.GoalTheirs) ev.type = ReplayEventType.GoalOurs;
            return ev;
        }

        readonly Text[] speedVotes = new Text[2]; Text skipVote;

        // 버튼 아래 "투표 1/2" 글자 (평소에는 숨김). y0·y1: 버튼 높이를 1로 본 아래쪽 자리 (음수 = 버튼 밖 아래)
        Text VoteLabel(RectTransform button, float y0, float y1)
        {
            var r = NewRect("Vote", button);
            Anchored(r, 0f, y0, 1f, y1);
            r.gameObject.AddComponent<Image>().color = new Color(.03f, .05f, .09f, .85f);
            r.GetComponent<Image>().raycastTarget = false;
            var t = Fit(TextNode("투표 1/2", r, 16, TextAnchor.MiddleCenter, PixelTheme.Accent), 10);
            Anchored(t.rectTransform, 0, 0, 1, 1);
            r.gameObject.SetActive(false);
            return t;
        }

        void PressSpeed(int value)
        {
            if (Live == null || Live.alone) { SetSpeed(value); return; }
            // 지금 배속을 누르면 내 투표를 거둠, 다른 배속을 누르면 투표 (다시 누르면 거둠)
            Live.mySpeed = value == speed || Live.mySpeed == value ? 0 : value;
            SoundFx.Play(Sfx.Click);
            Live.Send();
            ResolveVotes();
        }

        void PressSkip()
        {
            if (Live == null || Live.alone) { Skip(); return; }
            Live.mySkip = !Live.mySkip;
            SoundFx.Play(Sfx.Click);
            Live.Send();
            ResolveVotes();
        }

        // 두 사람의 투표가 같으면 바꿈. 상대가 보낸 상태가 오거나 내가 누를 때마다
        public void ResolveVotes()
        {
            if (!Active || Live == null) return;
            if (Live.alone)   // 상대가 나감: 투표 없이 내 뜻대로
            {
                if (Live.mySkip) { Live.mySkip = false; Skip(); return; }
                if (Live.mySpeed > 0) { int v = Live.mySpeed; Live.mySpeed = 0; SetSpeed(v); }
            }
            else
            {
                if (Live.mySkip && Live.theirSkip) { Live.mySkip = Live.theirSkip = false; Skip(); return; }
                if (Live.mySpeed > 0 && Live.mySpeed == Live.theirSpeed)
                {
                    int v = Live.mySpeed;
                    Live.mySpeed = Live.theirSpeed = 0;
                    SetSpeed(v);
                    Live.Send();   // 바뀐 것을 알림 (내 투표가 없어짐)
                }
            }
            RefreshVotes();
        }

        // 버튼 아래 투표 수: 한 사람만 누른 쪽에 "투표 1/2"
        void RefreshVotes()
        {
            for (int i = 0; i < 2; i++)
            {
                if (speedVotes[i] == null) continue;
                int v = i + 1, n = 0;
                if (Live != null && !Live.alone && v != speed) { if (Live.mySpeed == v) n++; if (Live.theirSpeed == v) n++; }
                speedVotes[i].transform.parent.gameObject.SetActive(n > 0);
                speedVotes[i].text = "투표 " + n + "/2";
                speedVotes[i].color = Live != null && Live.mySpeed == v ? PixelTheme.Accent : Color.white;   // 내가 누른 투표는 금색, 상대만 누른 투표는 흰색
            }
            if (skipVote != null)
            {
                int n = Live != null && !Live.alone ? (Live.mySkip ? 1 : 0) + (Live.theirSkip ? 1 : 0) : 0;
                skipVote.transform.parent.gameObject.SetActive(n > 0);
                skipVote.text = "투표 " + n + "/2";
                skipVote.color = Live != null && Live.mySkip ? PixelTheme.Accent : Color.white;
            }
        }

        // 두 기기의 진행 맞추기: 엔진 걸음 수로 비교 (시계보다 촘촘함)
        //  상대보다 앞서면 조금 느리게, 뒤처지면 조금 빠르게 (메시지가 오는 데 걸린 시간만큼은 봐줌)
        //  같은 걸음마다 경기 상태의 지문을 남겨 서로 비교 → 계산이 갈라지면 알림
        const int LiveCheckEvery = 40;    // 지문을 남기는 간격 (걸음, 경기 속 2초)
        int liveTick, liveCheckTick; bool liveSplitShown;
        readonly System.Collections.Generic.Dictionary<int, int> liveCheck = new System.Collections.Generic.Dictionary<int, int>();

        void LiveStep()
        {
            if (Live == null) return;
            liveTick++;
            // 초대받은 쪽: 초대한 쪽이 미리 계산한 그 걸음의 상태로 덮어씀 (기기마다 실수 계산이 아주 조금 달라도 같은 경기로 유지)
            if (!Live.host)
            {
                if (Live.keys.TryGetValue(liveTick, out var k)) LoadKey(k);
                else if (engine.Finished && Live.finalKey != null && !finalLoaded) LoadKey(Live.finalKey);   // 내 계산이 먼저 끝나면 초대한 쪽의 마지막 상태로
            }
            if (liveTick % LiveCheckEvery != 0) return;
            liveCheck[liveTick] = StateHash(); liveCheckTick = liveTick;
            liveCheck.Remove(liveTick - LiveCheckEvery * 40);   // 오래된 지문은 버림
        }

        // 기준 상태로 덮어씀: 걸음 수는 그대로 (같은 걸음의 상태), 점수는 그때까지의 골 수
        bool finalLoaded;
        void LoadKey(LiveKey k)
        {
            if (k == null || k.state == null || engine == null) return;
            if (k.end) finalLoaded = true;
            if (!engine.LoadState(k.state)) return;
            liveTick = k.tick;
            // 내 쪽에서만 나온 오프사이드는 다시 띄우지 않음 (상대 쪽에만 있던 것은 이어서 보여 줌)
            if (engine.OffsideShown < offShown) offShown = engine.OffsideShown;
            int f = Mirror ? k.g1 : k.g0, a = Mirror ? k.g0 : k.g1;
            if (f != goalsFor || a != goalsAgainst) { goalsFor = f; goalsAgainst = a; if (scoreText != null) scoreText.text = goalsFor + " - " + goalsAgainst; }
        }

        // 지금(또는 방금 끝난) 경기의 엔진: 실시간 대전이 끝난 뒤 경기 기록(선수별 기록)을 화면에서 본 경기로 다시 만듦
        public MatchReplayEngine Engine { get { return engine; } }

        // 선수 22명과 공의 자리 (실수의 비트 그대로)
        int StateHash()
        {
            unchecked
            {
                int h = 17;
                for (int i = 0; i < 22; i++) { h = h * 31 + System.BitConverter.SingleToInt32Bits(engine.dots[i].x); h = h * 31 + System.BitConverter.SingleToInt32Bits(engine.dots[i].y); }
                h = h * 31 + System.BitConverter.SingleToInt32Bits(engine.ballX); h = h * 31 + System.BitConverter.SingleToInt32Bits(engine.ballY);
                return h;
            }
        }

        public int LiveTick { get { return liveTick; } }
        public bool LiveHolding { get { return Active && (holdT > 0f || introPhase < IntroDone || (celebration != null && celebration.Active)); } }   // 경기가 화면에서 멈춰 있음 (판독 창·후반 시작 안내·입장)
        public int LiveCheckTick { get { return liveCheckTick; } }
        public int LiveCheckHash { get { int h; return liveCheck.TryGetValue(liveCheckTick, out h) ? h : 0; } }

        // 초대받은 쪽: 초대한 쪽 엔진이 지금 몇 걸음일지(마지막 소식 + 그 뒤 흐른 시간)를 보고 살짝 빠르게·느리게 해서 같은 순간을 보여 줌
        //  속도는 0.6~1.6배 사이에서만 부드럽게 (버벅이지 않게). 소식이 3초 넘게 없으면 그냥 1배로
        float followNow = 1f;
        float FollowHost(float pace)
        {
            float want = 1f;
            if (Live != null && !Live.host && !Live.alone && Live.hostTick >= 0)
            {
                double age = LiveLink.Now - Live.hostTickAt;
                if (age >= -1.0 && age < 3.0)
                {
                    if (Live.hostHolding || age < 0) age = 0;
                    float perSec = SimSpeed * pace / MatchReplayEngine.FixedDt;           // 지금 속도로 1초에 가는 걸음
                    float gap = Live.hostTick + (float)(age * perSec) - liveTick;         // 양수면 내가 뒤처짐
                    if (gap > 6f) want = Mathf.Min(1.6f, 1f + (gap - 6f) / 50f);
                    else if (gap < -6f) want = Live.hostHolding ? 0f : Mathf.Max(0.6f, 1f + (gap + 6f) / 50f);   // 상대가 멈춰 있으면 같은 자리에서 기다림
                }
            }
            followNow = Mathf.MoveTowards(followNow, want, Time.unscaledDeltaTime * 2f);   // 속도는 서서히 바뀜
            if (Live != null) Live.pace = followNow;
            return followNow;
        }

        // 상대의 마지막 지문: 같은 걸음의 경기 상태가 다르면 기록만 (화면은 기준 상태로 맞춰짐)
        public bool LiveRemote(int theirTick, int checkTick, int checkHash)
        {
            if (!Active || Live == null || Live.alone || engine == null || liveSplitShown) return false;
            if (checkTick > 0 && liveCheck.TryGetValue(checkTick, out int mine) && mine != checkHash)
            {
                liveSplitShown = true;
                Debug.Log("실시간 대전: " + checkTick + "걸음에서 두 기기의 계산이 조금 다름 (기준 상태로 맞춰짐)");
            }
            return false;
        }

        public float Clock { get { return clock; } }
        public bool LivePlaying { get { return Active && Live != null && introPhase >= IntroDone && !finishing; } }

        // 상대가 나감: 이제부터 혼자 정함
        public void LiveAlone(string why)
        {
            if (!Active || Live == null || Live.alone) return;
            Live.alone = true; Live.pace = 1f; Live.theirSpeed = 0; Live.theirSkip = false;
            if (root != null) Feed(Minute(), why, NeutralColor);
            ResolveVotes();
        }

        // ---------- 배속 ----------
        void SetSpeed(int value)
        {
            if (speed == value) return;
            speed = value;
            if (Live == null) try { PlayerPrefs.SetInt(SpeedPref, value); PlayerPrefs.Save(); } catch { }   // 이 기기에만 기억 (실시간 대전은 빼고)
            SoundFx.Play(Sfx.Click);
            RefreshSpeed(); RefreshVotes();
        }

        // 고른 배속은 금색으로 채움
        void RefreshSpeed()
        {
            for (int i = 0; i < 2; i++)
            {
                if (speedFills[i] == null) continue;
                bool on = speed == i + 1;
                speedEdges[i].color = on ? PixelTheme.Accent : PixelTheme.QuietEdge;
                speedFills[i].color = on ? new Color(PixelTheme.Accent.r * .45f, PixelTheme.Accent.g * .45f, PixelTheme.Accent.b * .45f, 1f) : PixelTheme.QuietFill;
                speedTexts[i].color = on ? PixelTheme.Accent : PixelTheme.TextDim;
            }
        }

        // ---------- 끝내기 ----------
        void Skip()
        {
            if (!Active) return;
            FastForward();   // 남은 경기를 화면 없이 끝까지 돌려 기록을 셈 (경기 결과의 팀 기록·MVP)
            goalsFor = record.goalsFor; goalsAgainst = record.goalsAgainst;
            SnapStats();
            Close();
        }

        // 건너뛴 경기: 남은 시간을 화면·소리 없이 빠르게 진행 (결과는 이미 계산한 그 경기)
        void FastForward()
        {
            if (engine == null) return;
            engine.GoalScored = engine.ShotResolved = engine.TackleWon = engine.ShotTaken = null;
            engine.SetPieceCalled = null; engine.HalfTime = null; engine.YouPassed = null; engine.Whistle = null;
            engine.TeamPassed = engine.TeamTackled = engine.TeamShot = null; engine.KeeperSaved = null;
            engine.RunToEnd();   // 남은 경기를 그대로 끝까지 (기록은 이미 같은 경기로 계산됨)
            if (Live != null && !Live.host && Live.finalKey != null && Live.finalKey.state != null) engine.LoadState(Live.finalKey.state);   // 실시간 대전: 초대한 쪽의 마지막 상태
        }

        void Close()
        {
            Active = false;
            if (introRoot != null) { UnityEngine.Object.Destroy(introRoot); introRoot = null; }
            if (celebration != null) { celebration.Dispose(); celebration = null; }
            foreach (var obj in kitObjects) if (obj != null) UnityEngine.Object.Destroy(obj);
            kitObjects.Clear();
            if (root != null) UnityEngine.Object.Destroy(root);
            var callback = onFinished;
            onFinished = null;
            if (callback != null) callback();
        }
    }
}
