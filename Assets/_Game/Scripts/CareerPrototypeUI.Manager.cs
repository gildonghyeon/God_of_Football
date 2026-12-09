using System;
using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 감독 룸: 커리어 탭에는 감독 사진과 안내, '감독 룸 입장하기' 버튼만 두고
    // 감독이 면담을 요청했거나(시즌 중) 연봉협상을 기다릴 때(시즌 끝) 버튼을 눌러 감독 룸 창에서 진행
    public partial class CareerPrototypeUI
    {
        public Action<int> OnWageAsk;           // 연봉협상 버튼: 0 제시액 수락, 1 10% 추가 요구, 2 25% 추가 요구
        public Action<bool> OnConsultAnswer;    // 포지션 면담: 수락(true), 지금 자리 유지(false)

        RectTransform managerRoot;
        string tManagerKey;
        ManagerRoomView tManager;
        bool tNeedTalk, tConsult;   // 연봉협상을 기다림, 감독이 면담을 요청함 (경기 탭 알림·커리어 탭 표시)

        // 감독 사진 (선수 그림을 바탕으로 만든 정장 차림 감독). 한 번만 읽어 계속 씀
        static Sprite managerSprite;
        static Sprite ManagerSprite()
        {
            if (managerSprite != null) return managerSprite;
            var asset = Resources.Load<TextAsset>("Art/Chars/manager_front_0");
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(asset.bytes)) { Destroy(tex); return null; }
            tex.filterMode = FilterMode.Bilinear; tex.wrapMode = TextureWrapMode.Clamp;   // 선수 그림과 같게
            managerSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            return managerSprite;
        }

        // 감독 사진 칸 (어두운 바탕 위에 감독 그림)
        void ManagerPortrait(Transform parent, float x0, float y0, float x1, float y1)
        {
            var box = NewRect("Manager", parent);
            box.anchorMin = new Vector2(x0, y0); box.anchorMax = new Vector2(x1, y1); box.offsetMin = box.offsetMax = Vector2.zero;
            box.gameObject.AddComponent<Image>().color = PixelTheme.BarBack;
            var art = NewRect("Art", box); Stretch(art); art.offsetMin = new Vector2(2, 2); art.offsetMax = new Vector2(-2, -2);
            var im = art.gameObject.AddComponent<Image>();
            im.sprite = ManagerSprite(); im.preserveAspect = true; im.raycastTarget = false;
            if (im.sprite == null) im.enabled = false;
        }

        // 자주 불려도 바뀌었을 때만 다시 그림
        public void SetManagerRoom(ManagerRoomView v)
        {
            string key = v != null ? JsonUtility.ToJson(v) : "";
            if (key == tManagerKey) return;
            tManagerKey = key; tManager = v;
            bool talk = v != null && v.talk == 1;
            bool talkChanged = talk != tNeedTalk;
            tNeedTalk = talk;
            tConsult = v != null && v.consult;
            RenderManagerRoom();
            if (talkChanged) RenderTransfer();   // 이적 제안 안내(연봉협상 먼저)가 바뀜
            SetCareerBadge(tNeedTalk || tConsult);
            UpdateOfferNotice();
        }

        bool ManagerWaiting { get { return tNeedTalk || tConsult; } }

        // 감독이 기다리면 커리어 탭을 알림 색으로 (이름은 '커리어' 그대로)
        void SetCareerBadge(bool on)
        {
            if (tabs[3] == null) return;
            tabs[3].label.text = "커리어";
            tabs[3].SetAlert(on);
        }

        // 감독 룸 창을 엶 (면담·협상할 것이 있을 때만)
        public void OpenManagerRoom()
        {
            if (tManager == null || !ManagerWaiting) return;
            ShowManagerRoom();
        }

        void ScrollTo(RectTransform target)
        {
            if (target == null) return;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float top = content.InverseTransformPoint(target.position).y + target.rect.height * (1f - target.pivot.y);
            content.anchoredPosition = new Vector2(0f, Mathf.Max(0f, -top - 12f));
        }

        RectTransform Card(Transform parent, Color color)
        {
            var card = NewRect("Card", parent);
            card.gameObject.AddComponent<Image>().color = color;
            ConfigureStack(card.gameObject, 12, 10, 12, 12, 8);
            return card;
        }

        Text Quote(Transform parent, string text, int size, Color color, float height)
        {
            var t = TextNode(text, parent, size); t.color = color; t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (height > 0f) Height(t.gameObject, height);   // 0이면 글 길이에 맞춘 높이
            else t.lineSpacing = 1.1f;
            return t;
        }

        // 커리어 탭: 감독 사진 + 안내 + '감독 룸 입장하기' (면담 요청·연봉협상이 있을 때만 누를 수 있음)
        void RenderManagerRoom()
        {
            if (managerRoot == null) return;
            foreach (Transform child in managerRoot) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var v = tManager;
            if (v == null) return;
            var section = Section(managerRoot, "감독 룸", true);
            var card = Card(section, PixelTheme.RowB);
            var head = NewRect("Head", card); Height(head.gameObject, 110);
            ManagerPortrait(head, 0f, 0f, .18f, 1f);
            PixelUI.Fit(PixelUI.Label(head, font, "감독실 · " + v.teamName, 24, PixelTheme.Text, .21f, .55f, 1f, .95f, TextAnchor.MiddleLeft), 14);
            var status = PixelUI.Label(head, font, v.status, 17, ManagerWaiting ? PixelTheme.Accent : PixelTheme.TextDim, .21f, .05f, 1f, .55f, TextAnchor.UpperLeft);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            bool open = ManagerWaiting;
            var enter = PixelButton(open ? "감독 룸 입장하기 ▶" : "감독 룸 입장하기", () => { SoundFx.Play(Sfx.Click); OpenManagerRoom(); }, card, 60f,
                open ? PixelTheme.AccentFill : PixelTheme.QuietFill, open ? PixelTheme.Accent : PixelTheme.QuietEdge);
            enter.GetComponentInChildren<Text>().fontSize = 22;
            enter.interactable = open;
        }

        // 감독 룸 창: 감독 사진과 한마디, 지금 계약·자리, 면담 또는 연봉협상
        void ShowManagerRoom()
        {
            var v = tManager;
            if (v == null) return;
            var inner = BuildDialog("감독 룸", "", 0f);
            var body = NewRect("ManagerBody", inner);
            ConfigureStack(body.gameObject, 0, 0, 0, 0, 10);

            var top = Card(body, PixelTheme.RowB);
            var head = NewRect("Head", top); Height(head.gameObject, 150);
            ManagerPortrait(head, 0f, 0f, .24f, 1f);
            PixelUI.Fit(PixelUI.Label(head, font, "감독 · " + v.teamName, 24, PixelTheme.Accent, .27f, .70f, 1f, .98f, TextAnchor.MiddleLeft), 14);
            string greet = v.consult ? "\"잠깐 앉게. 자네 자리에 대해 할 얘기가 있네.\""
                         : v.talk == 1 ? "\"시즌 수고했네. 다음 시즌 계약 얘기를 하지.\""
                         : "\"지금은 따로 할 얘기가 없네.\"";
            var g = PixelUI.Label(head, font, greet, 18, PixelTheme.Text, .27f, .04f, 1f, .68f, TextAnchor.MiddleLeft);
            g.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tiles = TileRow(top);
            MiniTile(tiles, "주 포지션", v.mainPos, null, PixelTheme.TextDim);
            MiniTile(tiles, "이번 시즌 자리", v.playPos, v.moved ? "감독 제안" : null, PixelTheme.Accent);
            MiniTile(tiles, "지금 주급", v.wageNow > 0 ? SeasonSystem.Money(v.wageNow) : "-", null, PixelTheme.TextDim);
            MiniTile(tiles, "시즌 등급", string.IsNullOrEmpty(v.grade) ? "-" : v.grade, v.score >= 0 ? v.score + "/100" : null, PixelTheme.TextDim);

            if (v.consult) RenderConsult(body, v);
            if (v.talk == 1) RenderTalk(body, v);
            CloseButton("닫기", () => CloseDialog(), inner);
        }

        // 포지션 면담: 감독의 말, 지금 자리와 제안 자리 비교, 버튼 두 개
        void RenderConsult(Transform parent, ManagerRoomView v)
        {
            var card = Card(parent, PixelTheme.MeRow);
            PixelUI.Label(NewRectH(card, 34), font, "면담 · " + v.consultPos + "로 뛰어 볼까?", 22, PixelTheme.Accent, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
            Quote(card, v.consultLine, 18, PixelTheme.Text, 80);
            var tiles = TileRow(card);
            Color dc;
            MiniTile(tiles, v.mainPos + " 평점", v.ratingNow.ToString(), null, PixelTheme.TextDim);
            MiniTile(tiles, v.consultPos + " 평점", v.ratingThere.ToString(), Delta(v.ratingThere - v.ratingNow, "0", out dc), dc);
            string ds = Delta(v.startThere - v.startNow, "0", out dc);
            MiniTile(tiles, "선발 확률", v.startThere + "%", ds != null && ds != "=" ? ds + "%" : ds, dc);
            Quote(card, "주 포지션은 바뀌지 않습니다. 받아들이면 이번 시즌 남은 경기만 " + v.consultPos + "로 뛰고, 감독의 신뢰로 선발 판단 평점 +" + ManagerRoom.TrustBonus.ToString("0") + ".", 15, PixelTheme.TextDim, 46);
            var buttons = NewRect("Buttons", card); Height(buttons.gameObject, 56);
            var bh = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            bh.spacing = 8; bh.childControlWidth = true; bh.childControlHeight = true; bh.childForceExpandWidth = true; bh.childForceExpandHeight = true;
            PixelButton("제안 받아들이기", () => { if (OnConsultAnswer != null) OnConsultAnswer(true); }, buttons, 0f, PixelTheme.ButtonFill, PixelTheme.ButtonEdge)
                .GetComponentInChildren<Text>().fontSize = 21;
            PixelButton(v.mainPos + "로 남기", () => { if (OnConsultAnswer != null) OnConsultAnswer(false); }, buttons, 0f, PixelTheme.QuietFill, PixelTheme.QuietEdge)
                .GetComponentInChildren<Text>().fontSize = 21;
        }

        // 연봉협상: 감독 제시액과 요구 세 가지
        void RenderTalk(Transform parent, ManagerRoomView v)
        {
            var card = Card(parent, PixelTheme.MeRow);
            PixelUI.Label(NewRectH(card, 34), font, "연봉협상", 22, PixelTheme.Accent, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
            Quote(card, v.talkLine, 18, PixelTheme.Text, 0f);   // 활약 평가와 주급을 정한 이유 (길이에 맞춰 높이가 늘어남)
            var tiles = TileRow(card);
            Color dc = PixelTheme.TextDim;
            string d = v.wageNow > 0 ? Delta(v.offer - v.wageNow, "#,0", out dc) : null;
            MiniTile(tiles, "지금 주급", v.wageNow > 0 ? SeasonSystem.Money(v.wageNow) : "-", null, PixelTheme.TextDim);
            MiniTile(tiles, "감독 제시", SeasonSystem.Money(v.offer), d, dc);
            for (int i = 0; i < 3; i++)
            {
                int ask = i;
                string label = i == 0 ? "제시액 수락 · " + SeasonSystem.Money(v.askWage[0])
                             : ManagerRoom.AskName[i] + " · " + SeasonSystem.Money(v.askWage[i]) + " (성공 " + v.askChance[i] + "%)";
                var b = PixelButton(label, () => { if (OnWageAsk != null) OnWageAsk(ask); }, card, 58f,
                    i == 0 ? PixelTheme.AccentFill : PixelTheme.ButtonFill, i == 0 ? PixelTheme.Accent : PixelTheme.ButtonEdge);
                b.GetComponentInChildren<Text>().fontSize = 20;
            }
            Quote(card, "요구가 거절되면 제시액의 95%로 계약합니다. 협상을 마쳐야 이적을 고르고 다음 시즌을 시작할 수 있습니다.", 15, PixelTheme.TextDim, 46);
        }
    }
}
