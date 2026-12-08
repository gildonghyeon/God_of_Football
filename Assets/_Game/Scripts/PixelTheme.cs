using UnityEngine;
namespace MyFootballCareer
{
    // 화면 색 모음 (중계 방송 + 선수 카드 + 감독 표 디자인)
    // 모든 화면은 여기 색만 씁니다. 색을 바꿀 때는 여기만 고치면 됩니다.
    //  · 노랑(Primary/Accent): 주요 동작과 강조   · 초록(Button/Up): 강화·성장·확인
    //  · 빨강(Live/Danger): 속보·위험한 동작      · 금색 카드(Card*): 내 선수   · 파랑(Our/Bar): 우리 팀
    public static class PixelTheme
    {
        static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

        // 바탕과 칸
        public static readonly Color Background = Hex(0x0A1430);
        public static readonly Color Panel = Hex(0x0F2160);
        public static readonly Color PanelEdge = Hex(0x24356B);      // 칸 안의 구분선, 막대 테두리
        public static readonly Color Outline = Hex(0x03060F);        // 모든 칸·버튼의 검은 외곽선
        public static readonly Color Tile = Hex(0x0A1430);           // 칸 안의 작은 타일 (기록 숫자 등)
        public static readonly Color RowA = Hex(0x0F2160);           // 표 줄 (번갈아)
        public static readonly Color RowB = Hex(0x0D1C52);
        public static readonly Color MeRow = Hex(0x4A3A08);          // 표에서 내 줄 / 우리 팀 줄

        // 버튼 (채움 / 테두리 빛)
        public static readonly Color ButtonFill = Hex(0x1F7A45);     // 기본(확인·강화): 초록
        public static readonly Color ButtonEdge = Hex(0x5FE08A);
        public static readonly Color QuietFill = Hex(0x1C2D5E);      // 보조·닫기·비활성
        public static readonly Color QuietEdge = Hex(0x3D5292);
        public static readonly Color AccentFill = Hex(0x6B5208);     // 보상·강조 (어두운 금색, 글자는 밝게)
        public static readonly Color Accent = Hex(0xD4AF37);            // 강조색: 클래식 메탈 골드 (예전 FFD400은 너무 쨍해서 바꿈)
        public static readonly Color PurpleFill = Hex(0x4A2A6B);     // 이적·은퇴 같은 특별한 동작
        public static readonly Color PurpleEdge = Hex(0xB88AE8);
        public static readonly Color DangerFill = Hex(0x8A1424);     // 지우기·초기화
        public static readonly Color DangerEdge = Hex(0xFF5A6E);
        public static readonly Color Primary = Hex(0xD4AF37);        // 가장 중요한 버튼 하나 (경기 시작 등): 메탈 골드 + 어두운 글자
        public static readonly Color PrimaryEdge = Hex(0xEBD48A);
        public static readonly Color TabActive = Hex(0x1F4FC0);      // 고른 칸 (부 고르기 등)

        // 글자
        public static readonly Color Text = Hex(0xF2F5FC);
        public static readonly Color TextDim = Hex(0x8FA0C8);
        public static readonly Color TextDark = Hex(0x0A1430);       // 밝은 바탕 위 글자

        // 막대
        public static readonly Color Bar = Hex(0x2A6BFF);
        public static readonly Color BarBack = Hex(0x081030);

        // 중계 방송 요소
        public static readonly Color Live = Hex(0xE4002B);           // 속보 띠, 'FULL TIME' 띠
        public static readonly Color TabBar = Hex(0xF2F5FC);         // 아래 탭 막대 (흰 바탕)

        // 결과·변화
        public static readonly Color Win = Hex(0x2F9E5A);
        public static readonly Color Loss = Hex(0xD9434F);
        public static readonly Color Draw = Hex(0x8FA0C8);
        public static readonly Color Up = Hex(0x5FE08A);             // 오름·승격권
        public static readonly Color Down = Hex(0xFF6B6B);           // 내림·강등권
        public static readonly Color UpFill = Hex(0x17543A);
        public static readonly Color DownFill = Hex(0x6B1420);
        public static readonly Color Our = Hex(0x2A6BFF);            // 우리 팀
        public static readonly Color Their = Hex(0xE4002B);          // 상대 팀
        public static readonly Color OurText = Hex(0x9FC0FF);
        public static readonly Color TheirText = Hex(0xFFB0B0);

        // 선수 카드 (내 선수·MVP)
        public static readonly Color CardGold = Hex(0xF2C14E);
        public static readonly Color CardLight = Hex(0xF7DC8A);
        public static readonly Color CardMid = Hex(0xB8862A);
        public static readonly Color CardDark = Hex(0x3A2A05);
        public static readonly Color CardSub = Hex(0x6E5019);       // 카드 위 보조 글자
        public static readonly Color GoldRow = Hex(0x2E2508);        // 금색 계열의 어두운 줄

        // 포지션 색 (GK·DF·MF·FW)
        public static readonly Color GkColor = Hex(0xE0A526);
        public static readonly Color DfColor = Hex(0x2A6BFF);
        public static readonly Color MfColor = Hex(0x2F9E5A);
        public static readonly Color FwColor = Hex(0xE4475A);

        // 밝은 바탕인지 (버튼 글자색을 고를 때)
        public static bool IsLight(Color c) { return c.r * .299f + c.g * .587f + c.b * .114f > .6f; }
        public static Color Darker(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
        public static Color Lighter(Color c, float k) { return Color.Lerp(c, Color.white, k); }
    }
}
