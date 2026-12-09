using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
namespace MyFootballCareer
{
    // 화면 만들기 도우미 (버튼·칸·막대·탭 전환)
    public partial class CareerPrototypeUI
    {
        // ---------- 만들기 도우미 ----------
        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }
        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static void Height(GameObject go, float height) { go.AddComponent<LayoutElement>().preferredHeight = height; }

        static void ConfigureStack(GameObject go, int left, int top, int right, int bottom, float spacing)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(left, right, top, bottom); v.spacing = spacing;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        }

        Text TextNode(string value, Transform parent, int size)
        {
            var r = NewRect("Text", parent); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.text = value; t.color = PixelTheme.Text;
            t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
            return t;
        }

        Text Label(string value, int size = 22, float height = 40)
        { var t = TextNode(value, Parent, size); Height(t.gameObject, height); return t; }

        // 픽셀 버튼: 검은 외곽선 + 빛 테두리(edge) + 채움(fill) + 아래 그림자 띠 (누르면 내려앉음). 채움이 첫 번째 자식입니다.
        Button PixelButton(string label, Action action, Transform parent, float height, Color fill, Color edge)
        {
            var outer = NewRect("Button", parent);
            if (height > 0f) { var le = outer.gameObject.AddComponent<LayoutElement>(); le.minHeight = height; le.preferredHeight = height; }
            var fillImage = PixelUI.SkinButton(outer, fill, edge);
            var inner = fillImage.rectTransform;
            var button = outer.gameObject.AddComponent<Button>();
            button.targetGraphic = fillImage;
            var colors = button.colors;
            colors.highlightedColor = Color.white; colors.pressedColor = new Color(.7f, .7f, .7f, 1);
            button.colors = colors;
            button.onClick.AddListener(() => { SoundFx.Play(Sfx.Click); action(); });
            var text = TextNode(label, inner, 26); Stretch(text.rectTransform); text.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        Button PixelButton(string label, Action action, Transform parent, float height = 76f)
        { return PixelButton(label, action, parent, height, PixelTheme.ButtonFill, PixelTheme.ButtonEdge); }

        // 가장 중요한 버튼 (경기 시작, 결과 확인 등): 밝은 노랑 + 어두운 글자
        Button PrimaryButton(string label, Action action, Transform parent, float height = 76f)
        { return PixelButton(label, action, parent, height, PixelTheme.Primary, PixelTheme.PrimaryEdge); }

        // 다음 경기 카드의 버튼 줄: 넓은 노란 '경기 시작 ▶'과 좁은 '상대 선수단' (선수 키우기·나만의 팀 공통)
        Button NextMatchButtons(MatchPageView card, string playLabel, Action play)
        {
            var b = PrimaryButton(playLabel, play, card.Actions, 72f);
            b.GetComponent<LayoutElement>().flexibleWidth = 2;
            var opp = PixelButton("상대 선수단", () => card.OpenOpponent(), card.Actions, 72f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
            opp.GetComponentInChildren<Text>().fontSize = 22;
            opp.GetComponent<LayoutElement>().flexibleWidth = 1;
            card.OpponentButton = opp.gameObject;
            return b;
        }

        // 검은 외곽선 + 안쪽 칸. 제목이 있으면 중계 화면식 태그로. 안쪽 내용을 넣을 Transform을 돌려줍니다. compact면 여백을 줄입니다.
        Transform Section(Transform parent, string title, bool compact = false)
        {
            var outer = NewRect("Section", parent);
            outer.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            ConfigureStack(outer.gameObject, 3, 3, 3, 3, 0);
            var inner = NewRect("Body", outer);
            inner.gameObject.AddComponent<Image>().color = PixelTheme.Panel;
            if (compact) ConfigureStack(inner.gameObject, 16, 12, 16, 14, 8);
            else ConfigureStack(inner.gameObject, 20, 16, 20, 20, 12);
            if (!string.IsNullOrEmpty(title)) PixelUI.TitleTag(inner, font, title, compact ? 24 : 28, compact ? 44 : 52);
            return inner;
        }

        // 능력치·진행도에 쓰는 가로 막대 (10칸으로 나뉜 픽셀 막대). 채워지는 부분의 RectTransform을 돌려줍니다.
        RectTransform MakeBar(Transform parent, float height, bool flexibleWidth)
        {
            var bar = NewRect("Bar", parent);
            bar.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var layout = bar.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            if (flexibleWidth) { layout.flexibleWidth = 1; layout.preferredWidth = 100; }
            var back = NewRect("Back", bar);
            Stretch(back); back.offsetMin = new Vector2(2, 2); back.offsetMax = new Vector2(-2, -2);
            back.gameObject.AddComponent<Image>().color = PixelTheme.BarBack;
            var fill = NewRect("Fill", back);
            Stretch(fill);
            fill.gameObject.AddComponent<Image>().color = PixelTheme.Bar;
            for (int i = 1; i < 10; i++)   // 칸 나눔 줄 (채움 위에 그림)
            {
                var cut = NewRect("Cut", back);
                cut.anchorMin = new Vector2(i / 10f, 0f); cut.anchorMax = new Vector2(i / 10f, 1f);
                cut.offsetMin = new Vector2(-1, 0); cut.offsetMax = new Vector2(1, 0);
                var ci = cut.gameObject.AddComponent<Image>(); ci.color = PixelTheme.BarBack; ci.raycastTarget = false;
            }
            SetFill(fill, 0f);
            return fill;
        }

        Text cardSub, cardSeason, cardApps, cardGoals, cardAssists;   // 홈 선수 카드: 소속 · 특성 줄, 시즌 칩, 이번 시즌 경기 · 골 · 도움 (SetCareer가 채움)
        RectTransform cardBand;   // 홈 선수 카드의 머리 배경 (유니폼 색이 바뀌면 다시 칠함)
        const float PlayerBand = 210f, PlayerOverlap = 60f, PlayerCardRow = 104f;

        // 홈 맨 위 내 선수 카드 (나만의 팀 팀 탭 머리와 같은 모양):
        // 화면 폭 전체에 내 유니폼 색·무늬 배경 + 포지션·시즌 칩, 이름, 소속 · 특성, 오른쪽에 내 선수 그림.
        // 그 아래 걸친 카드: [노란 능력치 | 경기 | 골 | 도움] (골키퍼는 경기 · 클린시트 · 선방률)
        void BuildPlayerCard(Transform parent, PlayerData p)
        {
            float pad = 24f;   // content 여백 (배경은 여백 밖까지 화면 폭 전체로)
            float cardH = 3 + PlayerCardRow + 3;
            var block = PixelUI.Block(parent, PlayerBand - pad - PlayerOverlap + cardH + 9);   // 9: 카드 그림자 자리

            var band = NewRect("PlayerBand", block);
            band.anchorMin = new Vector2(0f, 1f); band.anchorMax = Vector2.one; band.pivot = new Vector2(.5f, 1f);
            band.offsetMin = new Vector2(-pad, -(PlayerBand - pad)); band.offsetMax = new Vector2(pad, pad);
            cardBand = band;
            var bandEdge = NewRect("Edge", band); bandEdge.anchorMin = Vector2.zero; bandEdge.anchorMax = new Vector2(1f, 0f); bandEdge.offsetMin = Vector2.zero; bandEdge.offsetMax = new Vector2(0, 4);
            bandEdge.gameObject.AddComponent<Image>().color = PixelTheme.Outline;

            // 포지션 · 시즌 칩
            var chips = NewRect("Chips", band);
            chips.anchorMin = chips.anchorMax = new Vector2(0f, 1f); chips.pivot = new Vector2(0f, 1f);
            chips.anchoredPosition = new Vector2(30, -26); chips.sizeDelta = new Vector2(420, 40);
            var ch = chips.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 8; ch.childAlignment = TextAnchor.UpperLeft;
            ch.childControlWidth = true; ch.childControlHeight = true; ch.childForceExpandWidth = false; ch.childForceExpandHeight = true;
            HeadChip(chips, PosCode(p.position), PixelTheme.Outline, PixelTheme.Accent);   // GK · DF · MF · ST
            cardSeason = HeadChip(chips, "시즌 1", new Color(0f, 0f, 0f, .45f), Color.white);

            // 내 선수 그림 (오른쪽, 걸친 카드 위쪽 빈 곳에 머리부터 발끝까지). 외형이 바뀌면 UpdateCardPortrait가 다시 그림
            var pr = NewRect("Portrait", band);
            pr.anchorMin = pr.anchorMax = new Vector2(1f, 0f); pr.pivot = new Vector2(1f, 0f);
            float ph = PlayerBand - PlayerOverlap - 14f;
            pr.sizeDelta = new Vector2(ph * 170f / 222f, ph); pr.anchoredPosition = new Vector2(-34, PlayerOverlap + 4);
            cardPortrait = pr.gameObject.AddComponent<Image>(); cardPortrait.preserveAspect = true; cardPortrait.raycastTarget = false; cardPortrait.enabled = false;
            var ps = pr.gameObject.AddComponent<Shadow>(); ps.effectColor = new Color(0f, 0f, 0f, .55f); ps.effectDistance = new Vector2(6, -4);

            // 이름 + 소속 · 특성 줄
            var name = PixelUI.Fit(PixelUI.Label(band, font, p.playerName, 48, Color.white, 0f, 0f, 1f, 0f, TextAnchor.MiddleLeft), 24);
            name.rectTransform.offsetMin = new Vector2(30, PlayerOverlap + 30); name.rectTransform.offsetMax = new Vector2(-180, PlayerOverlap + 84);
            var ns = name.gameObject.AddComponent<Shadow>(); ns.effectColor = PixelTheme.Outline; ns.effectDistance = new Vector2(4, -4);
            cardSub = PixelUI.Fit(PixelUI.Label(band, font, Ko.TraitName(p.trait), 20, Color.white, 0f, 0f, 1f, 0f, TextAnchor.MiddleLeft), 14);
            cardSub.rectTransform.offsetMin = new Vector2(30, PlayerOverlap + 4); cardSub.rectTransform.offsetMax = new Vector2(-180, PlayerOverlap + 30);
            var ss = cardSub.gameObject.AddComponent<Shadow>(); ss.effectColor = PixelTheme.Outline; ss.effectDistance = new Vector2(2, -2);
            UpdateCardPortrait();   // 그림과 배경 색을 지금 외형으로

            // 걸친 카드: 노란 능력치 | 경기 | 골 | 도움
            var card = NewRect("PlayerCard", block);
            card.anchorMin = new Vector2(0f, 1f); card.anchorMax = Vector2.one; card.pivot = new Vector2(.5f, 1f);
            card.offsetMin = new Vector2(0, -(PlayerBand - pad - PlayerOverlap) - cardH); card.offsetMax = new Vector2(-9, -(PlayerBand - pad - PlayerOverlap));
            card.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectColor = PixelTheme.Outline; sh.effectDistance = new Vector2(9, -9);
            var row = NewRect("Row", card); Stretch(row); row.offsetMin = new Vector2(3, 3); row.offsetMax = new Vector2(-3, -3);
            bool keeper = p.position == Position.Goalkeeper;
            ovrText = HeadCell(row, 0f, .28f, PixelTheme.Accent, "", PixelTheme.TextDark, "능력치", PixelTheme.TextDark);   // UpdateStats가 채움
            cardApps = HeadCell(row, .28f, .52f, PixelTheme.Panel, "0", PixelTheme.Text, "경기", PixelTheme.TextDim, 40);
            cardGoals = HeadCell(row, .52f, .76f, PixelTheme.Panel, "0", PixelTheme.Text, keeper ? "클린시트" : "골", PixelTheme.TextDim, 40);
            cardAssists = HeadCell(row, .76f, 1f, PixelTheme.Panel, "0", PixelTheme.Text, keeper ? "선방률" : "도움", PixelTheme.TextDim, 40);
        }

        // 홈 선수 카드 머리 배경을 지금 유니폼(lookKit)의 색·무늬로 칠합니다. 기본 유니폼(0)은 우리 팀 파랑
        void PaintCardBand()
        {
            if (cardBand == null) return;
            var old = cardBand.Find("Paint");
            if (old != null) Destroy(old.gameObject);
            var paint = NewRect("Paint", cardBand); Stretch(paint); paint.SetAsFirstSibling();
            var kit = PlayerLook.Kit(lookKit);
            Color shirt = PixelTheme.Our, second = PixelTheme.TabActive; KitPattern pattern = KitPattern.Solid;
            if (kit != null) TeamKits.DesignColors(kit, out shirt, out second, out pattern);
            var bi = paint.gameObject.AddComponent<Image>(); bi.color = shirt; bi.raycastTarget = false;
            KitPatternOverlay(paint, pattern, second);
        }

        // 커리어 데이터로 홈 선수 카드의 소속 · 특성 줄, 시즌 칩, 이번 시즌 기록을 채웁니다.
        void SetCardCareer(CareerPageData d)
        {
            if (cardSub == null || d == null) return;
            cardSub.text = string.IsNullOrEmpty(d.team) ? d.trait : d.team + " · " + d.trait;
            if (cardSeason != null) cardSeason.text = "시즌 " + d.season;
            cardApps.text = d.seasonApps.ToString();
            if (d.keeper) { cardGoals.text = d.seasonCleanSheets.ToString(); cardAssists.text = SeasonSystem.SaveRateText(d.seasonSaves, d.seasonConceded); }   // 골키퍼: 클린시트 · 선방률
            else { cardGoals.text = d.seasonGoals.ToString(); cardAssists.text = d.seasonAssists.ToString(); }
        }

        // 포지션 줄임말 (선수 카드 표)
        static string PosCode(Position p)
        {
            switch (p)
            {
                case Position.Goalkeeper: return "GK";
                case Position.Defender: return "DF";
                case Position.Midfielder: return "MF";
                default: return "ST";
            }
        }

        Image cardPortrait;            // 홈 선수 카드의 내 선수 그림
        Texture2D cardPortraitTexture;
        Sprite cardPortraitSprite;

        // 정면 대기 그림에 지금 외형(lookHair 등)을 입혀 선수 카드에 넣습니다.
        void UpdateCardPortrait()
        {
            PaintCardBand();   // 머리 배경도 새 유니폼 색으로
            if (cardPortrait == null) return;
            if (cardPortraitSprite != null) Destroy(cardPortraitSprite);
            if (cardPortraitTexture != null) Destroy(cardPortraitTexture);
            cardPortraitSprite = null; cardPortraitTexture = null;
            var asset = Resources.Load<TextAsset>("Art/Chars/blue_idle_front_0");
            if (asset == null) return;
            cardPortraitTexture = PlayerLook.LoadRecolored(asset.bytes, lookHair, lookSkin, lookKit, lookBoots, lookGloves);
            if (cardPortraitTexture == null) return;
            cardPortraitSprite = Sprite.Create(cardPortraitTexture, new Rect(0, 0, cardPortraitTexture.width, cardPortraitTexture.height), new Vector2(.5f, .5f), 100f);
            cardPortrait.sprite = cardPortraitSprite; cardPortrait.enabled = true;
        }

        // 능력치 한 줄: 왼쪽에 글자, 오른쪽에 막대
        // 능력치 한 줄: 왼쪽에 글자, 가운데 막대, 오른쪽에 노력 포인트로 +1 하는 버튼
        RectTransform MakeStatRow(AttributeKind kind, out Text label, out Button upgrade)
        {
            var row = NewRect("StatRow", Parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            Height(row.gameObject, 52);
            label = TextNode("", row, 22);
            var le = label.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 190; le.preferredHeight = 30;
            label.rectTransform.pivot = new Vector2(0f, .5f);   // 강화 연출에서 글자가 왼쪽 끝을 기준으로 커지도록
            var bar = MakeBar(row, 20, true);
            upgrade = PixelButton("+1", () => onUpgrade(kind), row, 0f);
            upgrade.GetComponentInChildren<Text>().fontSize = 20;
            var ble = upgrade.gameObject.GetComponent<LayoutElement>() ?? upgrade.gameObject.AddComponent<LayoutElement>();
            ble.preferredWidth = 220; ble.minWidth = 220; ble.preferredHeight = 48; ble.flexibleWidth = 0;
            return bar;
        }

        static void SetFill(RectTransform fill, float fraction)
        {
            if (fill == null) return;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        RectTransform NewPage(string name)
        {
            var page = NewRect(name, content);
            ConfigureStack(page.gameObject, 0, 0, 0, 0, 18);
            return page;
        }

        void SetChrome(bool visible)
        {
            tabBar.gameObject.SetActive(visible);
            if (clubBar != null) clubBar.gameObject.SetActive(false);   // 나만의 팀 탭은 ShowClubMode에서만 켬
            HideSelectionBar();                                          // 팀관리/전술의 선택 막대는 그 화면에서만
            statusStrip.gameObject.SetActive(visible);
            viewport.offsetMin = new Vector2(0, visible ? TabHeight : 0);   // 알림 띠는 잠깐 떠오르므로 자리를 비워 두지 않음
            viewport.offsetMax = Vector2.zero;
        }

        void SetPage(int index)
        {
            for (int k = 0; k < pages.Length; k++)
            {
                if (pages[k] != null) pages[k].gameObject.SetActive(k == index);
                if (tabs[k] != null) tabs[k].Set(k == index);
            }
            content.anchoredPosition = Vector2.zero;
        }

        void Clear()
        {
            if (title != null) title.Close();
            place = Where.None;
            foreach (Transform child in content) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            content.anchoredPosition = Vector2.zero;
            status = null; currentParent = null;
            Array.Clear(pages, 0, pages.Length);
            Array.Clear(statTexts, 0, statTexts.Length);
            Array.Clear(statBars, 0, statBars.Length);
            Array.Clear(upgradeButtons, 0, upgradeButtons.Length);
            rateButton = null; matchPage = null; careerPage = null; ovrText = null; cardPortrait = null; cardBand = null; cardSub = cardSeason = cardApps = cardGoals = cardAssists = null;
            trainingText = seasonText = resultText = playLabel = standingsText = historyText = friendlyText = trophyText = leadersText = null;
            friendlyButton = null; staminaText = null; playButton = null; lastStamina = null; offerNotice = null; offerButton = null; tableTitle = null;
            Array.Clear(facilityButtons, 0, facilityButtons.Length);
            Array.Clear(missionTexts, 0, missionTexts.Length); Array.Clear(missionButtons, 0, missionButtons.Length);
            attendText = attendDetail = attendNote = resetText = bonusText = null; attendButton = bonusButton = null; attendCards = null;
            moneyText = facilityMoneyText = null;
            transferRoot = null; tCurrentKey = null;
            managerRoot = null; tManagerKey = null;
            SetChrome(false);
            DestroyPreview();
        }
    }
}
