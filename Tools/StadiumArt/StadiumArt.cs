using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// 리그(부)별 경기장 그림 만들기.
// stadium.png(5부, 동네 구장)의 잔디·흰 선·골대는 그대로 두고, 바깥(관중석·광고판·조명)만 새로 그립니다.
// 그래서 경기 영상의 좌표 계산(MatchReplayView의 Field* 값)은 모든 그림에서 같습니다.
//   stadium_4.png: 4부 - 양옆에 낮은 나무 의자 관중석 (관중 드문드문), 위아래는 원래 숲과 벤치
//   stadium_3.png: 3부 - 사방 콘크리트 관중석 (파란 좌석, 관중 절반), 흰 광고판, 모서리 조명탑
//   stadium_2.png: 2부 - 빨간 좌석에 관중 대부분, 색 광고판, 바깥 지붕
//   stadium_1.png: 1부 - 꽉 찬 관중 (홈 응원석 카드섹션), LED 광고판, 조명이 달린 큰 지붕
public static class StadiumArt
{
    const int W = 912, H = 1490;
    // 원본 그대로 둘 잔디 영역 (흰 선 바깥 여백까지)
    const int GL = 50, GR = 862, GT = 118, GB = 1370;
    // 관중석이 시작하는 안쪽 경계 (이 바깥이 관중석). 사이에 광고판과 통로
    const int SL = 34, SR = 878, ST = 102, SB = 1388;
    const int RowPx = 11;   // 관중석 한 줄의 깊이 (계단 3 + 좌석 8)
    const int SeatPx = 8;   // 한 사람이 차지하는 폭

    static int[] px;
    static Random rng;

    public static void Make(string src, string outDir)
    {
        for (int tier = 1; tier <= 4; tier++)
        {
            using (var bmp = new Bitmap(src))
            {
                if (bmp.Width != W || bmp.Height != H) throw new Exception("stadium.png 크기가 912x1490이 아닙니다.");
                px = Read(bmp);
                rng = new Random(1000 + tier);
                if (tier == 4) PaintLocal(); else PaintStadium(tier);
                using (var outBmp = Write(px)) outBmp.Save(System.IO.Path.Combine(outDir, "stadium_" + tier + ".png"), ImageFormat.Png);
            }
        }
    }

    // ---------- 4부: 양옆만 낮은 관중석 ----------
    static void PaintLocal()
    {
        int y0 = 132, y1 = 1358;
        // 왼쪽 x 0~43, 오른쪽 x 868~911 (원래 울타리 선은 남김)
        for (int side = 0; side < 2; side++)
        {
            int xa = side == 0 ? 0 : 868, xb = side == 0 ? 44 : W;
            Fill(xa, y0, xb, y1, Rgb(138, 134, 126));
            // 계단 3줄: 바깥으로 갈수록 높음. 줄마다 나무 의자 판
            for (int r = 0; r < 3; r++)
            {
                int inner = side == 0 ? 43 - r * 13 : 868 + r * 13;
                int sx0 = side == 0 ? inner - 12 : inner, sx1 = sx0 + 13;
                Fill(sx0, y0, sx1, y1, r % 2 == 0 ? Rgb(150, 146, 138) : Rgb(128, 124, 117));
                int bx0 = side == 0 ? sx0 + 3 : sx0 + 4;
                for (int y = y0 + 6; y < y1 - 6; y += 92)
                {
                    int len = 70;
                    Fill(bx0, y, bx0 + 6, Math.Min(y1 - 6, y + len), Rgb(150, 98, 56));
                    Fill(bx0, y, bx0 + 6, y + 1, Rgb(178, 124, 76));
                    for (int a = y + 2; a + SeatPx <= y + len; a += SeatPx)
                        if (rng.NextDouble() < .28)
                        {
                            if (side == 0) Person(bx0 + 5, a, -1, 0, Fan(0));
                            else Person(bx0, a, 1, 0, Fan(0));
                        }
                }
            }
            // 잔디 앞 울타리 (원래 그림의 벤치 조각을 덮음)
            int fx0 = side == 0 ? 44 : GR;
            Fill(fx0, y0, fx0 + 6, y1, Rgb(70, 80, 92));
            Fill(fx0 + 2, y0, fx0 + 4, y1, Rgb(112, 124, 136));
            for (int y = y0; y < y1; y += 40) Fill(fx0, y, fx0 + 6, y + 3, Rgb(44, 50, 60));
            // 바깥 가장자리: 나무 그늘
            int ex0 = side == 0 ? 0 : W - 4;
            Fill(ex0, y0, ex0 + 4, y1, Rgb(46, 96, 44));
            // 가운데 지붕 달린 작은 관람대 (흰 지붕)
            int cy = 745;
            int rx0 = side == 0 ? 2 : 870, rx1 = rx0 + 40;
            Fill(rx0, cy - 70, rx1, cy + 70, Rgb(214, 214, 206));
            Fill(rx0, cy - 70, rx1, cy - 67, Rgb(240, 240, 232));
            for (int y = cy - 60; y < cy + 70; y += 14) Fill(rx0, y, rx1, y + 1, Rgb(186, 186, 178));
        }
    }

    // ---------- 3부 ~ 1부: 사방 관중석 ----------
    static void PaintStadium(int tier)
    {
        int ground = tier == 3 ? Rgb(118, 120, 122) : tier == 2 ? Rgb(84, 86, 92) : Rgb(40, 42, 52);
        int moat = tier == 3 ? Rgb(96, 128, 72) : tier == 2 ? Rgb(62, 92, 58) : Rgb(30, 34, 42);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (!Keep(x, y)) px[y * W + x] = ground;
        // 광고판 앞 통로
        Ring(SL, ST, SR, SB, GL, GT, GR, GB, moat);
        Stands(tier);
        Boards(tier);
        if (tier <= 2) Roof(tier);
        Lights(tier);
    }

    // 관중석: 안쪽 경계에서 바깥으로 줄을 쌓음. side 0 왼쪽, 1 오른쪽, 2 위, 3 아래
    static void Stands(int tier)
    {
        int seat = tier == 3 ? Rgb(44, 84, 160) : tier == 2 ? Rgb(150, 40, 46) : Rgb(52, 54, 66);
        int seatHi = tier == 3 ? Rgb(66, 108, 186) : tier == 2 ? Rgb(178, 62, 66) : Rgb(70, 72, 86);
        int riser = tier == 3 ? Rgb(150, 150, 146) : tier == 2 ? Rgb(110, 110, 114) : Rgb(34, 36, 44);
        int stair = tier == 3 ? Rgb(176, 176, 170) : tier == 2 ? Rgb(136, 136, 138) : Rgb(80, 82, 94);
        double crowd = tier == 3 ? .45 : tier == 2 ? .76 : .97;
        for (int side = 0; side < 4; side++)
        {
            int depthMax = side == 0 ? SL : side == 1 ? W - SR : side == 2 ? ST : H - SB;
            int alongMin = side < 2 ? ST : 0, alongMax = side < 2 ? SB : W;
            int aisleGap = side < 2 ? 170 : 152;
            for (int d = 0; d < depthMax; d++)
            {
                int inRow = d % RowPx;
                for (int a = alongMin; a < alongMax; a++)
                {
                    bool aisle = (a - alongMin + aisleGap / 2) % aisleGap < 6;
                    int c = aisle ? ((d / 3) % 2 == 0 ? stair : riser) : inRow < 3 ? riser : (inRow == 3 ? seatHi : seat);
                    Put(side, d, a, c);
                }
            }
            // 관중: 줄마다 자리 칸에 사람
            for (int row = 0; row * RowPx + RowPx <= depthMax; row++)
            {
                for (int a = alongMin + 2; a + SeatPx <= alongMax - 2; a += SeatPx)
                {
                    int mid = a + SeatPx / 2;
                    if ((mid - alongMin + aisleGap / 2) % aisleGap < 10) continue;   // 통로 계단
                    if (rng.NextDouble() >= crowd) continue;
                    int fan = Fan(tier);
                    // 1부: 아래쪽(홈 응원석)은 카드섹션 줄무늬
                    if (tier == 1 && side == 3) fan = ((mid / 42) % 2 == 0) == (row % 2 == 0) ? Rgb(230, 196, 40) : Rgb(32, 70, 170);
                    // 2부: 아래쪽 응원석은 같은 색 옷이 많음
                    if (tier == 2 && side == 3 && rng.NextDouble() < .6) fan = rng.NextDouble() < .5 ? Rgb(244, 244, 240) : Rgb(236, 200, 52);
                    int bx, by;
                    Map(side, row * RowPx + 3, a, out bx, out by);
                    int ox = side == 0 ? -1 : side == 1 ? 1 : 0, oy = side == 2 ? -1 : side == 3 ? 1 : 0;
                    Person(bx, by, ox, oy, fan);
                }
            }
            // 1부: 응원석 깃발 몇 개
            if (tier == 1 && side >= 2)
                for (int i = 0; i < 6; i++)
                {
                    int a = 120 + i * 130 + rng.Next(30), d = 20 + rng.Next(40);
                    int col = i % 2 == 0 ? Rgb(230, 196, 40) : Rgb(240, 240, 240);
                    for (int dy = 0; dy < 10; dy++) for (int dx = 0; dx < 16; dx++) Put(side, d + dy, a + dx, (dx / 4 + dy / 5) % 2 == 0 ? col : Rgb(32, 70, 170));
                }
        }
    }

    // 광고판: 잔디 바로 바깥 띠
    static void Boards(int tier)
    {
        int[] colors = tier == 3
            ? new[] { Rgb(236, 236, 230), Rgb(222, 222, 216) }
            : tier == 2
                ? new[] { Rgb(36, 92, 186), Rgb(214, 54, 54), Rgb(236, 190, 40), Rgb(40, 150, 80), Rgb(236, 236, 230) }
                : new[] { Rgb(0, 200, 255), Rgb(255, 70, 160), Rgb(255, 214, 0), Rgb(90, 255, 120), Rgb(255, 120, 30) };
        int panel = 64;
        // 왼쪽·오른쪽 (세로 띠), 위·아래 (가로 띠)
        for (int side = 0; side < 4; side++)
        {
            int along0 = side < 2 ? GT - 12 : SL, along1 = side < 2 ? GB + 12 : SR;
            for (int a = along0; a < along1; a++)
            {
                int k = (a - along0) / panel, inPanel = (a - along0) % panel;
                int c = colors[(k + side) % colors.Length];
                for (int t = 0; t < 12; t++)
                {
                    int x, y;
                    if (side == 0) { x = 38 + t; y = a; }
                    else if (side == 1) { x = GR + t; y = a; }
                    else if (side == 2) { x = a; y = 106 + t; }
                    else { x = a; y = GB + t; }
                    if (x < 0 || y < 0 || x >= W || y >= H || Keep(x, y)) continue;
                    int v = c;
                    bool edge = inPanel == 0;
                    bool front = side == 0 ? t == 11 : side == 1 ? t == 0 : side == 2 ? t == 11 : t == 0;
                    bool logo = inPanel > 14 && inPanel < panel - 14 && t > 3 && t < 8;
                    if (edge) v = Rgb(30, 30, 36);
                    else if (logo) v = tier == 3 ? Rgb(120, 124, 132) : tier == 2 ? Rgb(250, 250, 250) : Mix(c, Rgb(255, 255, 255), .7);
                    else if (front) v = tier == 1 ? Mix(c, Rgb(255, 255, 255), .5) : Mix(c, Rgb(0, 0, 0), .25);
                    else if (tier == 1 && (a + t) % 4 == 0) v = Mix(c, Rgb(0, 0, 0), .2);   // LED 점무늬
                    px[y * W + x] = v;
                }
            }
        }
        // 1부: LED 빛이 잔디 가장자리에 살짝 번짐
        if (tier == 1)
            for (int y = GT; y < GB; y++) for (int x = GL; x < GR; x++)
            {
                int dist = Math.Min(Math.Min(x - GL, GR - 1 - x), Math.Min(y - GT, GB - 1 - y));
                if (dist >= 3 || IsGoal(x, y)) continue;
                px[y * W + x] = Mix(px[y * W + x], Rgb(255, 255, 255), .10 * (3 - dist));
            }
    }

    // 지붕: 관중석 가장 바깥 띠
    static void Roof(int tier)
    {
        int roof = tier == 2 ? Rgb(196, 198, 204) : Rgb(26, 28, 36);
        int edge = tier == 2 ? Rgb(228, 230, 236) : Rgb(64, 68, 84);
        int sideW = tier == 2 ? 8 : 12, endW = tier == 2 ? 18 : 26;
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            int dx = Math.Min(x, W - 1 - x), dy = Math.Min(y, H - 1 - y);
            bool inRoof = dx < sideW || dy < endW;
            if (!inRoof) continue;
            bool rim = dx == sideW - 1 && dy >= endW || dy == endW - 1 && dx >= sideW - 1;
            int c = rim ? edge : roof;
            // 지붕 골판 줄무늬
            if (!rim && ((dx < sideW ? y : x) % 12 == 0)) c = Mix(c, Rgb(0, 0, 0), .18);
            px[y * W + x] = c;
        }
        // 1부: 지붕 안쪽 가장자리의 조명 줄
        if (tier == 1)
        {
            for (int x = 30; x < W - 30; x += 22) Lamp(x, endW - 7, 8, 4);
            for (int x = 30; x < W - 30; x += 22) Lamp(x, H - endW + 3, 8, 4);
            for (int y = 60; y < H - 60; y += 22) Lamp(sideW - 7, y, 4, 8);
            for (int y = 60; y < H - 60; y += 22) Lamp(W - sideW + 3, y, 4, 8);
        }
    }

    // 모서리 조명탑
    static void Lights(int tier)
    {
        int s = tier == 1 ? 30 : 24;
        int[,] at = { { 2, 2 }, { W - 2 - s, 2 }, { 2, H - 2 - s }, { W - 2 - s, H - 2 - s } };
        for (int i = 0; i < 4; i++)
        {
            int x0 = at[i, 0], y0 = at[i, 1];
            Fill(x0, y0, x0 + s, y0 + s, Rgb(36, 38, 46));
            Fill(x0 + 1, y0 + 1, x0 + s - 1, y0 + s - 1, Rgb(70, 74, 86));
            int n = tier == 1 ? 4 : 3;
            int cell = (s - 4) / n;
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) Lamp(x0 + 3 + c * cell, y0 + 3 + r * cell, cell - 2, cell - 2);
        }
    }

    static void Lamp(int x, int y, int w, int h)
    {
        Fill(x, y, x + w, y + h, Rgb(255, 246, 196));
        Fill(x, y, x + w, y + 1, Rgb(255, 255, 240));
    }

    // 사람 한 명 (위에서 본 모습). (bx, by)는 자리 안쪽 모서리, (ox, oy)는 경기장에서 멀어지는 방향.
    // 몸(옷) 깊이 5 x 폭 6, 머리 4 x 4는 몸 바깥쪽에 겹쳐 그리고 가장 바깥 줄은 머리카락
    static void Person(int bx, int by, int ox, int oy, int shirt)
    {
        int ax = oy != 0 ? 1 : 0, ay = ox != 0 ? 1 : 0;   // 자리를 따라가는 방향
        int shade = Mix(shirt, Rgb(0, 0, 0), .3);
        for (int d = 0; d < 5; d++) for (int a = 0; a < 6; a++)
        {
            if ((d == 0 || d == 4) && (a == 0 || a == 5)) continue;
            Set(bx + ox * d + ax * a, by + oy * d + ay * a, d == 0 ? shade : shirt);
        }
        int skin = Skin(), hair = Hair();
        for (int d = 3; d < 7; d++) for (int a = 1; a < 5; a++)
        {
            if ((d == 3 || d == 6) && (a == 1 || a == 4)) continue;
            Set(bx + ox * d + ax * a, by + oy * d + ay * a, d >= 5 ? hair : skin);
        }
    }

    static int Fan(int tier)
    {
        int[] pal = {
            Rgb(214, 58, 58), Rgb(52, 104, 210), Rgb(236, 200, 52), Rgb(240, 240, 236), Rgb(52, 160, 90),
            Rgb(40, 40, 46), Rgb(232, 120, 40), Rgb(150, 80, 190), Rgb(90, 180, 220), Rgb(120, 86, 60) };
        return pal[rng.Next(pal.Length)];
    }
    static int Skin()
    {
        int[] s = { Rgb(240, 200, 160), Rgb(222, 176, 132), Rgb(190, 138, 96), Rgb(140, 96, 64) };
        return s[rng.Next(s.Length)];
    }
    static int Hair()
    {
        int[] s = { Rgb(30, 24, 20), Rgb(70, 46, 30), Rgb(120, 86, 46), Rgb(200, 170, 110) };
        return s[rng.Next(s.Length)];
    }

    // ---------- 도구 ----------
    static void Map(int side, int d, int a, out int x, out int y)
    {
        if (side == 0) { x = SL - 1 - d; y = a; }
        else if (side == 1) { x = SR + d; y = a; }
        else if (side == 2) { x = a; y = ST - 1 - d; }
        else { x = a; y = SB + d; }
    }
    static void Put(int side, int d, int a, int c) { int x, y; Map(side, d, a, out x, out y); Set(x, y, c); }
    static void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < W && y < H && !Keep(x, y)) px[y * W + x] = c; }
    static void Fill(int x0, int y0, int x1, int y1, int c) { for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) Set(x, y, c); }
    // 바깥 사각형과 안쪽 사각형 사이 띠
    static void Ring(int ox0, int oy0, int ox1, int oy1, int ix0, int iy0, int ix1, int iy1, int c)
    {
        for (int y = oy0; y < oy1; y++) for (int x = ox0; x < ox1; x++) if (x < ix0 || x >= ix1 || y < iy0 || y >= iy1) Set(x, y, c);
    }
    static bool IsGoal(int x, int y) { return x >= 384 && x < 527 && (y >= 90 && y < 152 || y >= 1328 && y < 1377); }
    static bool Keep(int x, int y) { return x >= GL && x < GR && y >= GT && y < GB || IsGoal(x, y); }

    static int Rgb(int r, int g, int b) { return unchecked((int)0xFF000000) | r << 16 | g << 8 | b; }
    static int Mix(int a, int b, double t)
    {
        int r = (int)(((a >> 16) & 255) * (1 - t) + ((b >> 16) & 255) * t);
        int g = (int)(((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t);
        int bl = (int)((a & 255) * (1 - t) + (b & 255) * t);
        return Rgb(r, g, bl);
    }

    static int[] Read(Bitmap bmp)
    {
        var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var buf = new int[W * H];
        for (int y = 0; y < H; y++) Marshal.Copy(data.Scan0 + y * data.Stride, buf, y * W, W);
        bmp.UnlockBits(data);
        return buf;
    }
    static Bitmap Write(int[] buf)
    {
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < H; y++) Marshal.Copy(buf, y * W, data.Scan0 + y * data.Stride, W);
        bmp.UnlockBits(data);
        return bmp;
    }
}
