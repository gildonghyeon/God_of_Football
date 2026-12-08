using UnityEngine;
using UnityEngine.UI;
namespace MyFootballCareer
{
    // 시작 화면(모드 고르기): 중계 화면식 위 띠와 제목, 01 선수 키우기 · 02 나만의 팀 (둘 다 홈 선수 카드와 같은 모양)
    // 나만의 팀 팀 탭의 팀 카드(TeamCard)도 모드 카드와 같은 부품을 써서 여기 둡니다.
    public partial class CareerPrototypeUI
    {
        const float ModeTagHeight = 40f;   // 카드 위 테두리에 걸친 번호 태그 높이

        public void ShowModeSelect(ModeSelectView v)
        {
            CloseDialog();
            Clear();
            place = Where.Menu;
            ModeTopBar(content);

            // 제목 + '모드 선택' 태그
            var head = NewRect("Head", content);
            ConfigureStack(head.gameObject, 4, 6, 4, 0, 4);
            var title = TextNode("나의 축구 커리어", head, 54); title.color = PixelTheme.Accent; Height(title.gameObject, 76);
            var ts = title.gameObject.AddComponent<Shadow>(); ts.effectColor = PixelTheme.Outline; ts.effectDistance = new Vector2(5, -5);
            PixelUI.TitleTag(head, font, "모드 선택", 24, 44);

            PlayerModeCard(v);
            ClubModeCard(v);

            AccountButton(content);
            status = Label("", 20, 50); status.color = PixelTheme.TextDim;
        }

        // 맨 위 띠: [ON AIR] GOD OF FOOTBALL
        void ModeTopBar(Transform parent)
        {
            var b = PixelUI.Block(parent, 64);
            var inner = PixelUI.Frame(b, "TopBar", PixelTheme.Panel);
            PixelUI.Stretch((RectTransform)inner.parent);
            var live = PixelUI.Slant(inner, PixelTheme.Live, 0f, 0f, 0f, 1f);
            live.rectTransform.offsetMax = new Vector2(150, 0); live.RightCut(18);
            var lt = PixelUI.Label(live.transform, font, "ON AIR", 22, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            lt.rectTransform.offsetMax = new Vector2(-12, 0);
            var name = PixelUI.Label(inner, font, "GOD OF FOOTBALL", 22, PixelTheme.TextDim, 0f, 0f, 1f, 1f, TextAnchor.MiddleLeft);
            name.rectTransform.offsetMin = new Vector2(170, 0);
        }

        // 모드 카드 자리: 위쪽에 번호 태그가 걸칠 여백을 두고 카드를 세로로 놓음. 카드를 넣을 칸을 돌려줍니다.
        RectTransform ModeSlot(Transform parent)
        {
            var slot = NewRect("ModeSlot", parent);
            ConfigureStack(slot.gameObject, 0, Mathf.RoundToInt(ModeTagHeight / 2f), 9, 9, 0);   // 오른쪽·아래는 카드 그림자 자리
            return slot;
        }

        // 카드 위 테두리에 걸친 태그: [01] [선수 키우기] (중계 화면식 사선 칸 두 개). 카드를 만든 뒤에 불러 맨 위에 그립니다.
        void ModeTag(RectTransform slot, string number, string label, Color labelFill, Color labelText, bool dim)
        {
            var tag = NewRect("ModeTag", slot);
            tag.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            tag.anchorMin = tag.anchorMax = new Vector2(0f, 1f); tag.pivot = new Vector2(0f, 1f);
            tag.anchoredPosition = new Vector2(18f, 0f); tag.sizeDelta = new Vector2(350f, ModeTagHeight);
            // 이름 칸 (번호 칸 뒤에 겹쳐 놓음)
            var nameEdge = PixelUI.Slant(tag, PixelTheme.Outline, 0f, 0f, 0f, 1f);
            nameEdge.rectTransform.offsetMin = new Vector2(56, 0); nameEdge.rectTransform.offsetMax = new Vector2(306, 0); nameEdge.Parallelogram(14);   // '선수 커리어'가 줄지 않게
            var nameFill = PixelUI.Slant(nameEdge.transform, labelFill, 0f, 0f, 1f, 1f);
            nameFill.rectTransform.offsetMin = new Vector2(4, 3); nameFill.rectTransform.offsetMax = new Vector2(-4, -3); nameFill.Parallelogram(12);
            PixelUI.Fit(PixelUI.Label(nameEdge.transform, font, label, 22, labelText, .14f, 0f, .9f, 1f, TextAnchor.MiddleCenter), 14);
            // 번호 칸
            var numEdge = PixelUI.Slant(tag, PixelTheme.Outline, 0f, 0f, 0f, 1f);
            numEdge.rectTransform.offsetMax = new Vector2(76, 0); numEdge.RightCut(14);
            var numFill = PixelUI.Slant(numEdge.transform, PixelTheme.Background, 0f, 0f, 1f, 1f);
            numFill.rectTransform.offsetMin = new Vector2(3, 3); numFill.rectTransform.offsetMax = new Vector2(-4, -3); numFill.RightCut(11);
            var nt = PixelUI.Label(numEdge.transform, font, number, 24, dim ? PixelTheme.TextDim : PixelTheme.Accent, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
            nt.rectTransform.offsetMax = new Vector2(-10, 0);
        }

        // 01 선수 키우기: 홈 맨 위 선수 카드와 같은 모양 (유니폼 색·무늬 배경 + 포지션·소속 칩, 이름, 선수 그림 / 노란 능력치 · 경기 · 골 · 도움 줄)
        // + 카드 안 아래에 '선수 키우기 시작 ▶'. 전체 높이는 나만의 팀 카드와 같게
        void PlayerModeCard(ModeSelectView v)
        {
            var slot = ModeSlot(content);
            var outer = NewRect("PlayerCard", slot);
            outer.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            ConfigureStack(outer.gameObject, 3, 3, 3, 3, 0);
            var sh = outer.gameObject.AddComponent<Shadow>(); sh.effectColor = PixelTheme.Outline; sh.effectDistance = new Vector2(9, -9);
            var body = NewRect("Body", outer);
            body.gameObject.AddComponent<Image>().color = PixelTheme.Panel;
            ConfigureStack(body.gameObject, 0, 0, 0, 0, 0);

            // 머리 배경: 내 유니폼 색·무늬 (육성 중인 선수가 없으면 어두운 회색)
            var band = NewRect("Band", body); Height(band.gameObject, 130);
            Color shirt = PixelTheme.Our, second = PixelTheme.TabActive; KitPattern pattern = KitPattern.Solid;
            var kit = v.noPlayer ? null : PlayerLook.Kit(v.kit);
            if (kit != null) TeamKits.DesignColors(kit, out shirt, out second, out pattern);
            if (v.noPlayer) { shirt = PixelTheme.QuietFill; second = PixelTheme.QuietEdge; }
            band.gameObject.AddComponent<Image>().color = shirt;
            KitPatternOverlay(band, pattern, second);

            // 선수 그림 (오른쪽, 발이 아래 줄에 닿게)
            var art = PopupCards.LookSprite(v.hair, v.skin, v.kit, v.boots, band.gameObject, v.gloves && !v.noPlayer);
            if (art != null)
            {
                var pr = NewRect("Portrait", band);
                pr.anchorMin = pr.anchorMax = new Vector2(1f, 0f); pr.pivot = new Vector2(1f, 0f);
                pr.sizeDelta = new Vector2(124 * 170f / 222f, 124); pr.anchoredPosition = new Vector2(-30, 0);
                var pi = pr.gameObject.AddComponent<Image>(); pi.sprite = art; pi.preserveAspect = true; pi.raycastTarget = false;
                if (v.noPlayer) pi.color = new Color(0f, 0f, 0f, .45f);
                else { var ps = pr.gameObject.AddComponent<Shadow>(); ps.effectColor = new Color(0f, 0f, 0f, .55f); ps.effectDistance = new Vector2(5, -3); }
            }

            // 포지션 · 소속 칩 (번호 태그 아래)
            var chips = NewRect("Chips", band);
            chips.anchorMin = new Vector2(0f, 1f); chips.anchorMax = Vector2.one; chips.pivot = new Vector2(0f, 1f);
            chips.offsetMin = new Vector2(22, -64); chips.offsetMax = new Vector2(-130, -30);
            var ch = chips.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 8; ch.childAlignment = TextAnchor.UpperLeft;
            ch.childControlWidth = true; ch.childControlHeight = true; ch.childForceExpandWidth = false; ch.childForceExpandHeight = true;
            if (!v.noPlayer) HeadChip(chips, PosCode(v.position), PixelTheme.Outline, PixelTheme.Accent);   // GK · DF · MF · ST
            var line = HeadChip(chips, v.noPlayer ? v.playerLine : v.cardLine, new Color(0f, 0f, 0f, .45f), Color.white);
            line.fontSize = 20; line.resizeTextForBestFit = true; line.resizeTextMinSize = 12; line.resizeTextMaxSize = 20;

            // 이름
            var name = PixelUI.Fit(PixelUI.Label(band, font, v.playerName, 40, Color.white, 0f, 0f, 1f, 0f, TextAnchor.MiddleLeft), 20);
            name.rectTransform.offsetMin = new Vector2(22, 6); name.rectTransform.offsetMax = new Vector2(-130, 62);
            var ns = name.gameObject.AddComponent<Shadow>(); ns.effectColor = PixelTheme.Outline; ns.effectDistance = new Vector2(4, -4);

            // 검은 선 + 노란 능력치 | 경기 | 골 | 도움 (골키퍼는 경기 · 클린시트 · 선방률)
            var cut = NewRect("Line", body); Height(cut.gameObject, 3);
            cut.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var row = NewRect("Stats", body); Height(row.gameObject, 96);
            string dash = "-";
            HeadCell(row, 0f, .28f, PixelTheme.Accent, v.noPlayer ? dash : v.ovr.ToString(), PixelTheme.TextDark, "능력치", PixelTheme.TextDark, 48);
            HeadCell(row, .28f, .52f, PixelTheme.Panel, v.noPlayer ? dash : v.apps.ToString(), PixelTheme.Text, "경기", PixelTheme.TextDim, 36);
            HeadCell(row, .52f, .76f, PixelTheme.Panel, v.noPlayer ? dash : v.keeper ? v.cleanSheets.ToString() : v.goals.ToString(), PixelTheme.Text, v.keeper ? "클린시트" : "골", PixelTheme.TextDim, 36);
            HeadCell(row, .76f, 1f, PixelTheme.Panel, v.noPlayer ? dash : v.keeper ? v.saveRate : v.assists.ToString(), PixelTheme.Text, v.keeper ? "선방률" : "도움", PixelTheme.TextDim, 36);

            // 아래: 가는 선 + 시작 버튼
            var sep = NewRect("Line", body); Height(sep.gameObject, 3);
            sep.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var foot = NewRect("Foot", body);
            ConfigureStack(foot.gameObject, 14, 14, 14, 16, 0);
            PrimaryButton(v.noPlayer ? "새 선수 만들기 ▶" : "선수 커리어 시작 ▶", () => { if (OnPickCareer != null) OnPickCareer(); }, foot, 84f);

            ModeTag(slot, "01", "선수 커리어", PixelTheme.Accent, PixelTheme.TextDark, false);
        }

        // 나만의 팀 팀 탭 머리 (디자인 후보 N1): 화면 폭 전체에 우리 팀 유니폼 색·무늬 배경 + 부·시즌 칩, 큰 유니폼, 팀 이름.
        // 그 아래 걸친 카드: [노란 리그 순위 | 전력 | 승-무-패], 아랫줄 최근 5경기 칩과 득점 · 실점
        const float HeadBand = 232f, HeadOverlap = 64f, HeadCardTop = 112f, HeadCardBottom = 70f;

        void TeamCard(Transform parent, ClubModeView v)
        {
            float pad = 24f;   // content 여백 (배경은 여백 밖까지 화면 폭 전체로)
            float cardH = 3 + HeadCardTop + 3 + HeadCardBottom + 3;
            var block = PixelUI.Block(parent, HeadBand - pad - HeadOverlap + cardH + 9);   // 9: 카드 그림자 자리

            // 배경: 유니폼 상의 색 + 두 번째 색 무늬
            var band = NewRect("TeamBand", block);
            band.anchorMin = new Vector2(0f, 1f); band.anchorMax = Vector2.one; band.pivot = new Vector2(.5f, 1f);
            band.offsetMin = new Vector2(-pad, -(HeadBand - pad)); band.offsetMax = new Vector2(pad, pad);
            TeamKits.ClubDesignColors(v.kitDesign, out Color shirt, out Color second, out KitPattern pattern);
            band.gameObject.AddComponent<Image>().color = shirt;
            KitPatternOverlay(band, pattern, second);
            var bandEdge = NewRect("Edge", band); bandEdge.anchorMin = Vector2.zero; bandEdge.anchorMax = new Vector2(1f, 0f); bandEdge.offsetMin = Vector2.zero; bandEdge.offsetMax = new Vector2(0, 4);
            bandEdge.gameObject.AddComponent<Image>().color = PixelTheme.Outline;

            // 부 · 시즌 칩
            var chips = NewRect("Chips", band);
            chips.anchorMin = chips.anchorMax = new Vector2(0f, 1f); chips.pivot = new Vector2(0f, 1f);
            chips.anchoredPosition = new Vector2(30, -30); chips.sizeDelta = new Vector2(420, 40);
            var ch = chips.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 8; ch.childAlignment = TextAnchor.UpperLeft;
            ch.childControlWidth = true; ch.childControlHeight = true; ch.childForceExpandWidth = false; ch.childForceExpandHeight = true;
            HeadChip(chips, v.division, PixelTheme.Outline, PixelTheme.Accent);
            HeadChip(chips, "시즌 " + v.season, new Color(0f, 0f, 0f, .45f), Color.white);

            // 유니폼 입은 선수 (오른쪽 위, 걸친 카드 위쪽 빈 곳에 다 보이게) + 팀 이름
            var kitImg = TeamKits.PreviewImage(band, v.kit, 0f, 0f, 0f, 0f);
            if (kitImg != null)
            {
                var kr = kitImg.rectTransform;
                kr.anchorMin = kr.anchorMax = new Vector2(1f, 1f); kr.pivot = new Vector2(1f, 1f);
                float kitH = HeadBand - HeadOverlap - 18f;   // 카드가 덮는 아래 64를 빼고 위아래 여유 9씩
                kr.sizeDelta = new Vector2(kitH, kitH); kr.anchoredPosition = new Vector2(-24, -9);
                var ks = kitImg.gameObject.AddComponent<Shadow>(); ks.effectColor = PixelTheme.Outline; ks.effectDistance = new Vector2(7, -7);
            }
            var name = PixelUI.Fit(PixelUI.Label(band, font, v.name, 54, Color.white, 0f, 0f, 1f, 0f, TextAnchor.MiddleLeft), 24);
            name.rectTransform.offsetMin = new Vector2(30, 80); name.rectTransform.offsetMax = new Vector2(-200, 146);
            var ns = name.gameObject.AddComponent<Shadow>(); ns.effectColor = PixelTheme.Outline; ns.effectDistance = new Vector2(5, -5);

            // 걸친 카드
            var card = NewRect("HeadCard", block);
            card.anchorMin = new Vector2(0f, 1f); card.anchorMax = Vector2.one; card.pivot = new Vector2(.5f, 1f);
            card.offsetMin = new Vector2(0, -(HeadBand - pad - HeadOverlap) - cardH); card.offsetMax = new Vector2(-9, -(HeadBand - pad - HeadOverlap));
            card.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectColor = PixelTheme.Outline; sh.effectDistance = new Vector2(9, -9);

            // 윗줄: 리그 순위(노랑) | 전력 | 승-무-패
            var top = NewRect("Top", card);
            top.anchorMin = new Vector2(0f, 1f); top.anchorMax = Vector2.one; top.pivot = new Vector2(.5f, 1f);
            top.offsetMin = new Vector2(3, -(3 + HeadCardTop)); top.offsetMax = new Vector2(-3, -3);
            int rank = 0;
            if (v.round > 0) foreach (var r in v.table) if (r.me) { rank = r.pos; break; }   // 첫 경기 전에는 순위 없음
            float a = 1f / 3.4f, b = 2f / 3.4f;   // 칸 너비 1 : 1 : 1.4
            HeadCell(top, 0f, a, PixelTheme.Accent, rank > 0 ? rank + "<size=26>위</size>" : "-", PixelTheme.TextDark, "리그 순위", PixelTheme.TextDark);
            HeadCell(top, a, b, PixelTheme.Panel, v.strength.ToString("0"), PixelTheme.Text, "전력", PixelTheme.TextDim);
            HeadCell(top, b, 1f, PixelTheme.Panel, "<color=#5FE08A>" + v.w + "</color>-<color=#C9D3E6>" + v.d + "</color>-<color=#FF6B6B>" + v.l + "</color>", PixelTheme.Text, "승 무 패", PixelTheme.TextDim, 40);

            // 아랫줄: 최근 5경기 (왼쪽이 오래된 경기, 맨 오른쪽 최신은 노란 테두리) · 득점 · 실점
            var bottom = NewRect("Bottom", card);
            bottom.anchorMin = Vector2.zero; bottom.anchorMax = new Vector2(1f, 0f); bottom.pivot = new Vector2(.5f, 0f);
            bottom.offsetMin = new Vector2(3, 3); bottom.offsetMax = new Vector2(-3, 3 + HeadCardBottom);
            bottom.gameObject.AddComponent<Image>().color = PixelTheme.Background;
            var recentLabel = PixelUI.Label(bottom, font, "최근", 20, PixelTheme.TextDim, 0f, 0f, 0f, 1f, TextAnchor.MiddleLeft);
            recentLabel.rectTransform.offsetMin = new Vector2(18, 0); recentLabel.rectTransform.offsetMax = new Vector2(78, 0);
            int n = Mathf.Min(5, v.results.Count);
            if (n == 0)
            {
                var none = PixelUI.Label(bottom, font, "아직 경기 없음", 20, PixelTheme.TextDim, 0f, 0f, 0f, 1f, TextAnchor.MiddleLeft);
                none.rectTransform.offsetMin = new Vector2(84, 0); none.rectTransform.offsetMax = new Vector2(300, 0);
            }
            for (int i = 0; i < n; i++)
            {
                var r = v.results[n - 1 - i];   // v.results는 최근 경기부터 → 왼쪽부터 오래된 순서로
                bool last = i == n - 1;
                FormChip(bottom, 84 + i * 50, r.gf > r.ga ? 0 : r.gf == r.ga ? 1 : 2, last);
            }
            var goals = PixelUI.Label(bottom, font, "득점 <color=#F2F5FC><size=28>" + v.gf + "</size></color>   실점 <color=#F2F5FC><size=28>" + v.ga + "</size></color>", 20, PixelTheme.TextDim, .5f, 0f, 1f, 1f, TextAnchor.MiddleRight);
            goals.rectTransform.offsetMax = new Vector2(-18, 0);
        }

        // 머리 배경 위 무늬: 줄무늬(세로), 후프(가로), 반반(오른쪽 절반), 어깨띠(사선 띠). 단색은 무늬 없음.
        // 눈이 피로하지 않게 무늬는 아주 옅게(.14) 깔고, 그 위를 살짝 어둡게 덮어 글자가 잘 보이게 함
        void KitPatternOverlay(RectTransform band, KitPattern pattern, Color second)
        {
            var tint = new Color(second.r, second.g, second.b, .14f);
            if (pattern == KitPattern.Halves) PixelUI.Img(band, tint, .5f, 0f, 1f, 1f);
            else if (pattern == KitPattern.Sash) { var s = PixelUI.Slant(band, tint, .22f, 0f, .62f, 1f); s.Parallelogram(150); }
            else if (pattern == KitPattern.Stripes || pattern == KitPattern.Hoops)
            {
                var img = PixelUI.Img(band, tint, 0f, 0f, 1f, 1f);
                img.type = Image.Type.Tiled;
                img.sprite = StripeSprite(pattern == KitPattern.Stripes);
            }
            PixelUI.Img(band, new Color(0f, 0f, 0f, .18f), 0f, 0f, 1f, 1f);   // 전체를 살짝 어둡게
        }

        // 줄무늬 한 칸 (흰색, Image.color로 물들임): 26칸 칠하고 52칸 비움. vertical이면 세로 줄무늬
        static Sprite vStripe, hStripe;
        static Sprite StripeSprite(bool vertical)
        {
            var cached = vertical ? vStripe : hStripe;
            if (cached != null) return cached;
            const int period = 78, on = 26;
            int w = vertical ? period : 4, h = vertical ? 4 : period;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, (vertical ? x : y) < on ? Color.white : new Color(1f, 1f, 1f, 0f));
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
            if (vertical) vStripe = s; else hStripe = s;
            return s;
        }

        // 머리 배경의 작은 칩 (부, 시즌)
        Text HeadChip(Transform row, string text, Color fill, Color textColor)
        {
            var c = NewRect("Chip", row);
            c.gameObject.AddComponent<Image>().color = fill;
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(14, 14, 2, 2); h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            var t = TextNode(text, c, 22); t.color = textColor; t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        // 걸친 카드 윗줄의 한 칸: 큰 숫자 + 아래 이름. 왼쪽에 검은 구분선 (첫 칸 제외)
        Text HeadCell(RectTransform row, float x0, float x1, Color fill, string value, Color valueColor, string label, Color labelColor, int valueSize = 52)
        {
            var c = NewRect("Cell", row); c.anchorMin = new Vector2(x0, 0f); c.anchorMax = new Vector2(x1, 1f); c.offsetMin = c.offsetMax = Vector2.zero;
            c.gameObject.AddComponent<Image>().color = fill;
            if (x0 > 0f)
            {
                var sep = NewRect("Sep", c); sep.anchorMin = Vector2.zero; sep.anchorMax = new Vector2(0f, 1f); sep.offsetMin = Vector2.zero; sep.offsetMax = new Vector2(3, 0);
                sep.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            }
            var v = PixelUI.Fit(PixelUI.Label(c, font, value, valueSize, valueColor, 0f, .34f, 1f, 1f, TextAnchor.MiddleCenter), 20);
            PixelUI.Label(c, font, label, 18, labelColor, 0f, .04f, 1f, .36f, TextAnchor.MiddleCenter);
            return v;
        }

        // 최근 경기 칩: 0 승(초록) 1 무(회색) 2 패(빨강). 최신 경기는 노란 테두리
        void FormChip(RectTransform row, float x, int result, bool latest)
        {
            var c = NewRect("Form", row);
            c.anchorMin = c.anchorMax = new Vector2(0f, .5f); c.pivot = new Vector2(0f, .5f);
            c.anchoredPosition = new Vector2(x, 0); c.sizeDelta = new Vector2(42, 42);
            c.gameObject.AddComponent<Image>().color = latest ? PixelTheme.Accent : PixelTheme.Outline;
            var f = NewRect("Fill", c); Stretch(f); f.offsetMin = new Vector2(3, 3); f.offsetMax = new Vector2(-3, -3);
            Color fill = result == 0 ? PixelTheme.Win : result == 1 ? PixelTheme.Draw : PixelTheme.Loss;
            f.gameObject.AddComponent<Image>().color = fill;
            Color text = result == 0 ? new Color(.04f, .14f, .08f) : result == 1 ? PixelTheme.TextDark : new Color(.16f, .02f, .03f);
            PixelUI.Label(f, font, result == 0 ? "승" : result == 1 ? "무" : "패", 20, text, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        // 02 나만의 팀: 선수 키우기 카드와 같은 모양 (유니폼 색·무늬 배경 + 부 · 시즌 칩, 팀 이름, 유니폼 / 노란 순위 · 전력 · 트로피 줄)
        // 창단 전이면 배경은 보라(창단 가능)나 회색, 유니폼 자리에 자물쇠, 아래 줄은 은퇴 선수 진행 칸
        void ClubModeCard(ModeSelectView v)
        {
            bool open = v.hasClub, canFound = !v.hasClub && v.legends >= v.legendNeed;
            var slot = ModeSlot(content);
            var outer = NewRect("ClubCard", slot);
            outer.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            ConfigureStack(outer.gameObject, 3, 3, 3, 3, 0);
            var sh = outer.gameObject.AddComponent<Shadow>(); sh.effectColor = PixelTheme.Outline; sh.effectDistance = new Vector2(9, -9);
            var body = NewRect("Body", outer);
            body.gameObject.AddComponent<Image>().color = PixelTheme.Panel;
            ConfigureStack(body.gameObject, 0, 0, 0, 0, 0);

            // 머리 배경: 우리 팀 유니폼 색·무늬 (창단 가능: 보라, 아직: 어두운 회색)
            var band = NewRect("Band", body); Height(band.gameObject, 130);
            Color shirt, second; KitPattern pattern = KitPattern.Solid;
            if (open) TeamKits.ClubDesignColors(v.clubKitDesign, out shirt, out second, out pattern);
            else if (canFound) { shirt = PixelTheme.PurpleFill; second = PixelTheme.PurpleEdge; }
            else { shirt = PixelTheme.QuietFill; second = PixelTheme.QuietEdge; }
            band.gameObject.AddComponent<Image>().color = shirt;
            KitPatternOverlay(band, pattern, second);

            // 오른쪽: 유니폼 (창단 전이면 자물쇠)
            var art = NewRect("KitArt", band);
            art.anchorMin = art.anchorMax = new Vector2(1f, 0f); art.pivot = new Vector2(1f, 0f);
            art.sizeDelta = new Vector2(112, 112); art.anchoredPosition = new Vector2(-22, 9);
            if (open && v.clubKit > 0)
            {
                var ki = TeamKits.PreviewImage(art, v.clubKit, 0f, 0f, 1f, 1f);
                if (ki != null) { var ks = ki.gameObject.AddComponent<Shadow>(); ks.effectColor = PixelTheme.Outline; ks.effectDistance = new Vector2(5, -5); }
            }
            else
            {
                var lk = PixelUI.Img(art, canFound ? Color.white : PixelTheme.TextDim, .16f, .1f, .84f, .78f);
                lk.sprite = PixelUI.Icon("lock"); lk.preserveAspect = true;
            }

            // 부 · 시즌 칩 (번호 태그 아래)
            var chips = NewRect("Chips", band);
            chips.anchorMin = new Vector2(0f, 1f); chips.anchorMax = Vector2.one; chips.pivot = new Vector2(0f, 1f);
            chips.offsetMin = new Vector2(22, -64); chips.offsetMax = new Vector2(-150, -30);
            var ch = chips.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 8; ch.childAlignment = TextAnchor.UpperLeft;
            ch.childControlWidth = true; ch.childControlHeight = true; ch.childForceExpandWidth = false; ch.childForceExpandHeight = true;
            var line = HeadChip(chips, open ? v.clubLine : "선수 커리어에서 은퇴한 선수로 창단", new Color(0f, 0f, 0f, .45f), Color.white);
            line.fontSize = 20; line.resizeTextForBestFit = true; line.resizeTextMinSize = 12; line.resizeTextMaxSize = 20;

            // 팀 이름 (창단 전이면 안내)
            string title = open ? v.clubName : canFound ? "창단할 수 있습니다!" : "창단 전";
            var name = PixelUI.Fit(PixelUI.Label(band, font, title, 40, open || canFound ? Color.white : PixelTheme.TextDim, 0f, 0f, 1f, 0f, TextAnchor.MiddleLeft), 20);
            name.rectTransform.offsetMin = new Vector2(22, 6); name.rectTransform.offsetMax = new Vector2(-150, 62);
            var ns = name.gameObject.AddComponent<Shadow>(); ns.effectColor = PixelTheme.Outline; ns.effectDistance = new Vector2(4, -4);

            // 검은 선 + 아래 줄
            var cut = NewRect("Line", body); Height(cut.gameObject, 3);
            cut.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var row = NewRect("Stats", body); Height(row.gameObject, 96);
            if (open)
            {
                // 노란 순위 | 전력 | 트로피
                HeadCell(row, 0f, .34f, PixelTheme.Accent, v.clubRank, PixelTheme.TextDark, "리그 순위", PixelTheme.TextDark, 44);
                HeadCell(row, .34f, .67f, PixelTheme.Panel, v.clubStrength.ToString(), PixelTheme.Text, "전력", PixelTheme.TextDim, 36);
                HeadCell(row, .67f, 1f, PixelTheme.Panel, v.clubTrophies.ToString(), PixelTheme.Text, "트로피", PixelTheme.TextDim, 36);
            }
            else
            {
                // 은퇴 선수 진행 칸: 모인 만큼 노랑 + 'N / 필요'
                row.gameObject.AddComponent<Image>().color = PixelTheme.Background;
                var cap = PixelUI.Label(row, font, "은퇴 선수", 20, PixelTheme.TextDim, 0f, 0f, 0f, 1f, TextAnchor.MiddleLeft);
                cap.rectTransform.offsetMin = new Vector2(22, 0); cap.rectTransform.offsetMax = new Vector2(130, 0);
                var prog = NewRect("Progress", row);
                prog.anchorMin = new Vector2(0f, .5f); prog.anchorMax = new Vector2(1f, .5f);
                prog.offsetMin = new Vector2(134, -15); prog.offsetMax = new Vector2(-124, 15);
                var ph = prog.gameObject.AddComponent<HorizontalLayoutGroup>();
                ph.spacing = 6; ph.childAlignment = TextAnchor.MiddleLeft;
                ph.childControlWidth = true; ph.childControlHeight = true; ph.childForceExpandWidth = true; ph.childForceExpandHeight = true;
                int need = Mathf.Max(1, v.legendNeed), have = Mathf.Clamp(v.legends, 0, need);
                for (int i = 0; i < need; i++)
                {
                    var seg = NewRect("Seg", prog);
                    seg.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
                    var f = NewRect("Fill", seg); Stretch(f); f.offsetMin = new Vector2(3, 3); f.offsetMax = new Vector2(-3, -3);
                    f.gameObject.AddComponent<Image>().color = i < have ? PixelTheme.Accent : PixelTheme.BarBack;
                }
                var count = PixelUI.Label(row, font, have + " / " + need, 30, PixelTheme.Accent, 1f, 0f, 1f, 1f, TextAnchor.MiddleRight);
                count.rectTransform.offsetMin = new Vector2(-116, 0); count.rectTransform.offsetMax = new Vector2(-22, 0);
            }

            // 아래: 가는 선 + 버튼 (팀 있음: 파랑 시작, 창단 가능: 보라 만들기, 아직: 어두운 안내)
            var sep = NewRect("Line", body); Height(sep.gameObject, 3);
            sep.gameObject.AddComponent<Image>().color = PixelTheme.Outline;
            var foot = NewRect("Foot", body);
            ConfigureStack(foot.gameObject, 14, 14, 14, 16, 0);
            if (open) PixelButton("감독 커리어 시작 ▶", () => { if (OnPickClub != null) OnPickClub(); }, foot, 84f, PixelTheme.TabActive, PixelTheme.Bar);
            else if (canFound) PixelButton("내 팀 창단 ▶", () => ShowFoundDialog(), foot, 84f, PixelTheme.PurpleFill, PixelTheme.PurpleEdge);   // 감독 커리어가 없을 때 여기서 창단
            else
            {
                var locked = PixelButton("은퇴 선수 " + v.legendNeed + "명이 모이면 창단", () => SetStatus("은퇴 선수 " + v.legendNeed + "명이 모이면 내 팀을 만들 수 있습니다."), foot, 84f, PixelTheme.QuietFill, PixelTheme.QuietEdge);
                var lt = locked.GetComponentInChildren<Text>(); lt.color = PixelTheme.TextDim; lt.fontSize = 22;
            }

            ModeTag(slot, "02", "감독 커리어", open ? PixelTheme.Our : canFound ? PixelTheme.PurpleFill : PixelTheme.QuietEdge, Color.white, !open && !canFound);
        }
    }
}
