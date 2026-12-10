// ============================================================================
//  FourSeasonsWorldGen.cs
//  Sinh DỮ LIỆU map 4 mùa (thuần C#, không dùng UnityEngine) theo ảnh minimap.
//  File này chỉ tính toán: mùa, sông/hồ, đường, vách đá, cầu, cây/bụi/đá...
//  Việc đặt tile/sprite vào scene do FourSeasonsMapBuilder.cs đảm nhiệm.
// ============================================================================
using System;
using System.Collections.Generic;

namespace FourSeasonsWorld
{
    public enum Season : byte { Center = 0, Spring = 1, Summer = 2, Autumn = 3, Winter = 4 }

    public enum PropClass : byte { Tree = 0, Bush = 1, Rock = 2, Cover = 3, Decor = 4, Forage = 5 }   // Decor: đồ trang trí tĩnh (không lay)

    [Serializable]
    public class GenSettings
    {
        public int seed = 20260607;
        public int worldSize = 200;                 // số ô mỗi cạnh toàn map (4 vùng ~ 100x100)
        public int centerX = -1, centerY = 3;       // tâm quảng trường hiện tại
        // Khung quảng trường đang có sẵn trong scene (không bị ghi đè, không mọc cây đè lên)
        public int plazaMinX = -17, plazaMaxX = 15, plazaMinY = -15, plazaMaxY = 21;
        public float treeDensity = 1f;
        public float bushDensity = 1f;
        public float coverDensity = 1f;
        public float rockDensity = 1f;
        public bool generateWater = true;
        public bool generateCliffs = true;
        public bool generatePaths = true;
        public bool grassClumps = true;
        public bool generateBiomes = true;    // rừng sâu, đầm lầy, đồng cỏ, phế tích, cây cổ thụ, cây chết, đá tảng, điểm thu thập
        public float biomeDensity = 1f;       // rải cỏ thành cụm 3-6 búi (giống mảng cỏ cao trong ảnh tham chiếu)
        public bool generateBridges = true;
    }

    public class PropSpawn
    {
        public float x, y;
        public Season season;      // mùa dùng để gán vào nhóm cha
        public PropClass cls;
        public string key;         // đường dẫn asset tương đối (không đuôi .png)
        public float colliderR;    // 0 = không collider
        public float scale = 1f;   // phóng to sprite (đá tảng, cây cổ thụ...)
        public int order;          // sortingOrder (đồ phẳng trên mặt đất dùng -2)
        public float softShadow;   // >0: thêm bóng elip mềm, rộng = softShadow * bề rộng sprite
        public byte shade;         // 0..255 độ tối do vùng rừng sâu / đầm lầy
        public byte shadeKind;     // 1 rừng sâu, 2 đầm lầy
        public string item;        // Forage: mã vật phẩm
        public int amount;         // Forage: số lượng
        public string depleted;    // Forage: sprite sau khi hái (null = ẩn)
        public float respawn;      // Forage: giây hồi lại
    }

    public class ZoneSpawn { public string type; public float x, y, rx, ry; }

    public struct BridgeSpawn { public int xl, xr, y; }       // cầu ngang: phủ [xl..xr], tấm ván ở hàng y và y+1
    public struct CliffSpawn { public int x, y; public byte part; } // part: 0 trái, 1 giữa, 2 phải

    public class WorldData
    {
        public int minX, minY, w, h;
        public Season[,] season;
        public byte[,] water;       // 0 không, 1 sông (bộ Spring), 2 suối/hồ (bộ Summer)
        public bool[,] path;
        public bool[,] bridge;
        public bool[,] cliff;
        public byte[,] clearing;    // 0 = rừng, >0 = id bãi đất trống
        public byte[,] rnd;         // số ngẫu nhiên cố định mỗi ô (chọn biến thể tile)
        public List<BridgeSpawn> bridges = new List<BridgeSpawn>();
        public List<CliffSpawn> cliffs = new List<CliffSpawn>();
        public List<PropSpawn> props = new List<PropSpawn>();
        public List<ZoneSpawn> zones = new List<ZoneSpawn>();
        public byte[,] shade, shadeKind, meadow;   // độ tối + loại vùng cho từng ô (nền và vật thể)
        public bool InB(int x, int y) { return x >= minX && y >= minY && x < minX + w && y < minY + h; }
    }

    public class WorldGenerator
    {
        // Bảng mask -> chỉ số tile (RiverBank_tile_layout.json). N=1 NE=2 E=4 SE=8 S=16 SW=32 W=64 NW=128
        public static readonly int[] RiverMasks = {
            0,1,4,5,7,16,17,20,21,23,28,29,31,64,65,68,69,71,80,81,84,85,87,92,93,95,
            112,113,116,117,119,124,125,127,193,197,199,209,213,215,221,223,241,245,247,253,255 };

        const float MM = 1254f; // kích thước ảnh minimap (px)

        GenSettings S;
        WorldData D;
        float W;                 // worldSize dạng float
        int cx, cy;
        int seedOff;

        // ------------------------------------------------------------------ noise
        static uint Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return h;
            }
        }
        float R01(int x, int y, int salt) { return (Hash(x, y, S.seed + salt) & 0xFFFFFF) / (float)0x1000000; }
        float Rf(float x, float y, int salt) { return R01((int)Math.Floor(x * 16f), (int)Math.Floor(y * 16f), salt); }
        static float Smooth(float t) { return t * t * (3f - 2f * t); }
        float VNoise(float x, float y, int salt)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = Smooth(x - x0), fy = Smooth(y - y0);
            float a = R01(x0, y0, salt), b = R01(x0 + 1, y0, salt), c = R01(x0, y0 + 1, salt), d = R01(x0 + 1, y0 + 1, salt);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }
        float Fbm(float x, float y, int salt)
        {
            float v = 0, amp = 0.5f, f = 1f, sum = 0;
            for (int i = 0; i < 4; i++) { v += amp * VNoise(x * f, y * f, salt + i * 17); sum += amp; amp *= 0.5f; f *= 2f; }
            return v / sum;
        }

        // Số ngẫu nhiên theo MẢNG (liền khối) thay cho nhiễu muối tiêu -> ranh giới mùa chuyển mượt hơn
        float Cluster(int x, int y, int salt)
        {
            float f = Fbm(x * 0.16f + 31f, y * 0.16f + 17f, salt);
            float c = Math.Min(1f, Math.Max(0f, 0.5f + (f - 0.5f) * 3.4f));
            return c * 0.82f + R01(x, y, salt + 3) * 0.18f;
        }

        // --------------------------------------------------- minimap px -> world
        float MX(float px) { return cx + (px / MM - 0.5f) * W; }
        float MY(float py) { return cy + (0.5f - py / MM) * W; }
        float Sc { get { return W / 200f; } }  // hệ số tỉ lệ so với map chuẩn 200 ô

        // ------------------------------------------------------------------ main
        public WorldData Generate(GenSettings settings)
        {
            S = settings; W = S.worldSize; cx = S.centerX; cy = S.centerY; seedOff = S.seed % 1000;
            D = new WorldData();
            D.w = D.h = S.worldSize;
            D.minX = cx - S.worldSize / 2; D.minY = cy - S.worldSize / 2;
            int n = S.worldSize;
            D.season = new Season[n, n]; D.water = new byte[n, n]; D.path = new bool[n, n];
            D.bridge = new bool[n, n]; D.cliff = new bool[n, n]; D.clearing = new byte[n, n]; D.rnd = new byte[n, n];
            D.shade = new byte[n, n]; D.shadeKind = new byte[n, n]; D.meadow = new byte[n, n];

            for (int ix = 0; ix < n; ix++)
                for (int iy = 0; iy < n; iy++)
                    D.rnd[ix, iy] = (byte)(Hash(ix + D.minX, iy + D.minY, S.seed) & 0xFF);

            AssignSeasons();
            MarkClearings();
            if (S.generateWater) BuildWater();
            if (S.generatePaths) BuildPaths();
            if (S.generateBridges && S.generateWater) BuildBridges();
            if (S.generateCliffs) BuildCliffs();
            if (S.generateBiomes) BuildZonesAndSites();
            BuildProps();
            if (S.generateBiomes) BuildFeatures();
            ApplyShadeToProps();
            return D;
        }

        // cell helpers
        bool In(int x, int y) { return D.InB(x, y); }
        int IX(int x) { return x - D.minX; }
        int IY(int y) { return y - D.minY; }
        bool Wat(int x, int y) { return In(x, y) && D.water[IX(x), IY(y)] != 0; }
        bool Pth(int x, int y) { return In(x, y) && D.path[IX(x), IY(y)]; }
        bool InPlaza(int x, int y, int m)
        {
            return x >= S.plazaMinX - m && x <= S.plazaMaxX + m && y >= S.plazaMinY - m && y <= S.plazaMaxY + m;
        }

        // ------------------------------------------------------------- seasons
        void AssignSeasons()
        {
            float sc = Sc;
            // Neo (tương đối so với tâm) – chỉnh theo hình dạng ranh giới trên minimap
            float[] ax = { -60 * sc, 45 * sc, 62 * sc, -62 * sc };
            float[] ay = { 58 * sc, 62 * sc, -45 * sc, -30 * sc };
            Season[] ss = { Season.Spring, Season.Summer, Season.Autumn, Season.Winter };
            float centerR = 21f * sc, blend = 11f * sc;

            for (int ix = 0; ix < D.w; ix++)
                for (int iy = 0; iy < D.h; iy++)
                {
                    int x = ix + D.minX, y = iy + D.minY;
                    float wx = x - cx + (Fbm(x * 0.035f, y * 0.035f, 11) - 0.5f) * 26f * sc;
                    float wy = y - cy + (Fbm(x * 0.035f + 40f, y * 0.035f + 40f, 12) - 0.5f) * 26f * sc;
                    float b1 = 1e9f, b2 = 1e9f; int i1 = 0, i2 = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        float dx = wx - ax[k], dy = wy - ay[k];
                        float d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d < b1) { b2 = b1; i2 = i1; b1 = d; i1 = k; }
                        else if (d < b2) { b2 = d; i2 = k; }
                    }
                    int pick = i1;
                    float diff = b2 - b1;
                    float rr = Cluster(x, y, 5);
                    if (diff < blend && rr < 0.5f * (1f - diff / blend)) pick = i2;
                    Season s = ss[pick];

                    float cd = (float)Math.Sqrt((double)((x - cx) * (x - cx) + (y - cy) * (y - cy)))
                               + (Fbm(x * 0.05f, y * 0.05f, 13) - 0.5f) * 14f * sc - centerR;
                    if (cd < -4f * sc) s = Season.Center;
                    else if (cd < 4f * sc)
                    {
                        float p = (cd + 4f * sc) / (8f * sc);  // 0 = center, 1 = season
                        if (Cluster(x, y, 6) > p) s = Season.Center;
                    }
                    D.season[ix, iy] = s;
                }
        }

        // --------------------------------------------------------- clearings
        struct Ell { public float px, py, rx, ry; public Season s; }
        static readonly Ell[] ClearEll = {
            new Ell{px=150,py=105,rx=58,ry=44,s=Season.Spring},
            new Ell{px=200,py=435,rx=100,ry=62,s=Season.Spring},
            new Ell{px=450,py=200,rx=70,ry=46,s=Season.Spring},
            new Ell{px=1075,py=100,rx=72,ry=46,s=Season.Summer},
            new Ell{px=1060,py=490,rx=92,ry=44,s=Season.Summer},
            new Ell{px=785,py=235,rx=58,ry=38,s=Season.Summer},
            new Ell{px=985,py=735,rx=105,ry=55,s=Season.Autumn},
            new Ell{px=790,py=935,rx=75,ry=60,s=Season.Autumn},
            new Ell{px=1105,py=1105,rx=88,ry=55,s=Season.Autumn},
            new Ell{px=150,py=725,rx=62,ry=55,s=Season.Winter},
            new Ell{px=265,py=1010,rx=85,ry=55,s=Season.Winter},
        };

        void MarkClearings()
        {
            for (int k = 0; k < ClearEll.Length; k++)
            {
                Ell e = ClearEll[k];
                float ecx = MX(e.px), ecy = MY(e.py), rx = e.rx / MM * W, ry = e.ry / MM * W;
                int x0 = (int)(ecx - rx - 3), x1 = (int)(ecx + rx + 3), y0 = (int)(ecy - ry - 3), y1 = (int)(ecy + ry + 3);
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                    {
                        if (!In(x, y)) continue;
                        float dx = (x - ecx) / rx, dy = (y - ecy) / ry;
                        float wob = 1f + (Fbm(x * 0.08f, y * 0.08f, 20 + k) - 0.5f) * 0.45f;
                        if (dx * dx + dy * dy < wob * wob) D.clearing[IX(x), IY(y)] = (byte)(k + 1);
                    }
            }
        }

        // -------------------------------------------------------------- water
        static readonly float[][] RiverMain = {
            new float[]{205,0},new float[]{247,50},new float[]{292,95},new float[]{298,135},new float[]{255,175},new float[]{195,215},
            new float[]{250,262},new float[]{300,318},new float[]{360,362},new float[]{386,405},new float[]{372,445},new float[]{362,470},
            new float[]{395,525},new float[]{430,590},new float[]{440,660},new float[]{465,715},new float[]{490,790},new float[]{520,835},
            new float[]{505,872},new float[]{478,885},new float[]{520,935},new float[]{575,990},new float[]{592,1042},new float[]{562,1095},
            new float[]{522,1150},new float[]{552,1200},new float[]{578,1254} };
        static readonly float[][] RiverTop = {
            new float[]{705,0},new float[]{665,38},new float[]{622,75},new float[]{575,100},new float[]{545,110} };
        static readonly float[][] StreamE = {
            new float[]{1063,262},new float[]{1030,300},new float[]{1000,330} };
        static readonly float[][] StreamS = {
            new float[]{890,395},new float[]{852,425},new float[]{832,462},new float[]{822,520},new float[]{800,575},new float[]{775,625},
            new float[]{748,685},new float[]{728,735},new float[]{745,775},new float[]{790,795},new float[]{775,822},new float[]{730,855},
            new float[]{690,885},new float[]{640,905} };

        void Disk(float x, float y, float r, byte id)
        {
            int x0 = (int)Math.Floor(x - r), x1 = (int)Math.Ceiling(x + r), y0 = (int)Math.Floor(y - r), y1 = (int)Math.Ceiling(y + r);
            for (int xx = x0; xx <= x1; xx++)
                for (int yy = y0; yy <= y1; yy++)
                {
                    if (!In(xx, yy) || InPlaza(xx, yy, 2)) continue;
                    float dx = xx - x, dy = yy - y;
                    if (dx * dx + dy * dy <= r * r) D.water[IX(xx), IY(yy)] = id;
                }
        }

        List<float[]> Spline(float[][] pts, float step)
        {
            // pts: toạ độ minimap px. Trả về danh sách điểm world (x,y) bằng Catmull-Rom
            var res = new List<float[]>();
            int n = pts.Length;
            for (int i = 0; i < n - 1; i++)
            {
                float[] p0 = pts[Math.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.Min(n - 1, i + 2)];
                float segLen = (float)Math.Sqrt((p2[0] - p1[0]) * (p2[0] - p1[0]) + (p2[1] - p1[1]) * (p2[1] - p1[1])) / MM * W;
                int steps = Math.Max(2, (int)(segLen / step));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    float px = 0.5f * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3);
                    float py = 0.5f * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3);
                    res.Add(new float[] { MX(px), MY(py) });
                }
            }
            float[] last = pts[n - 1];
            res.Add(new float[] { MX(last[0]), MY(last[1]) });
            return res;
        }

        void River(float[][] pts, float radius, byte id, int salt)
        {
            var sp = Spline(pts, 0.6f);
            for (int i = 0; i < sp.Count; i++)
            {
                float r = radius * (0.85f + 0.4f * Fbm(i * 0.07f, salt, 30 + salt));
                Disk(sp[i][0], sp[i][1], r, id);
            }
        }

        void BuildWater()
        {
            River(RiverMain, 3.0f, 1, 1);
            River(RiverTop, 1.35f, 1, 2);
            River(StreamE, 1.2f, 2, 3);
            River(StreamS, 1.35f, 2, 4);

            // hồ + vài ao nhỏ (bộ Summer)
            Blob(MX(960), MY(355), 76f / MM * W, 48f / MM * W, 2, 41, 0.5f);
            Blob(MX(1078), MY(332), 8f / MM * W, 6f / MM * W, 2, 42, 0.3f);
            Blob(MX(1100), MY(349), 5.5f / MM * W, 4.5f / MM * W, 2, 43, 0.3f);
            Blob(MX(1143), MY(372), 7f / MM * W, 5f / MM * W, 2, 44, 0.3f);
            Blob(MX(1018), MY(378), 12f / MM * W, 8f / MM * W, 2, 45, 0.4f);
        }

        void Blob(float ex, float ey, float rx, float ry, byte id, int salt, float wobble)
        {
            int x0 = (int)(ex - rx * 1.6f) - 2, x1 = (int)(ex + rx * 1.6f) + 2, y0 = (int)(ey - ry * 1.6f) - 2, y1 = (int)(ey + ry * 1.6f) + 2;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    if (!In(x, y) || InPlaza(x, y, 2)) continue;
                    float dx = (x - ex) / rx, dy = (y - ey) / ry;
                    float wob = 1f + (Fbm(x * 0.12f, y * 0.12f, salt) - 0.5f) * wobble * 2f;
                    if (dx * dx + dy * dy < wob * wob) D.water[IX(x), IY(y)] = id;
                }
        }

        // mask autotile của ô nước (x,y). Bit góc chỉ bật khi cả 2 cạnh kề là nước.
        public static int WaterMask(Func<int, int, bool> isW, int x, int y)
        {
            bool n = isW(x, y + 1), e = isW(x + 1, y), s = isW(x, y - 1), w = isW(x - 1, y);
            bool ne = isW(x + 1, y + 1), se = isW(x + 1, y - 1), sw = isW(x - 1, y - 1), nw = isW(x - 1, y + 1);
            int m = 0;
            if (n) m |= 1; if (e) m |= 4; if (s) m |= 16; if (w) m |= 64;
            if (ne && n && e) m |= 2; if (se && s && e) m |= 8; if (sw && s && w) m |= 32; if (nw && n && w) m |= 128;
            return m;
        }

        // -------------------------------------------------------------- paths
        static readonly float[][][] PathLines = {
            // trục từ quảng trường -> cầu sông (trái-trên) -> xuống phía Xuân
            new float[][]{ new float[]{585,585},new float[]{540,560},new float[]{490,525},new float[]{440,485},new float[]{398,465},new float[]{357,458},new float[]{310,456},new float[]{262,468},new float[]{225,492},new float[]{175,498},new float[]{130,488},new float[]{118,465} },
            new float[][]{ new float[]{290,458},new float[]{300,410},new float[]{285,370},new float[]{300,320},new float[]{318,262},new float[]{335,232},new float[]{385,198},new float[]{392,160},new float[]{385,120},new float[]{430,112},new float[]{490,100} },
            new float[][]{ new float[]{335,232},new float[]{285,250},new float[]{225,285},new float[]{205,340},new float[]{185,395},new float[]{150,440},new float[]{125,480} },
            new float[][]{ new float[]{120,160},new float[]{135,205},new float[]{175,225},new float[]{225,225},new float[]{285,200},new float[]{325,235} },
            // trục Hạ (phải-trên)
            new float[][]{ new float[]{688,562},new float[]{735,518},new float[]{790,475},new float[]{828,462},new float[]{880,478},new float[]{940,498},new float[]{1010,512},new float[]{1080,500},new float[]{1135,470},new float[]{1170,440} },
            new float[][]{ new float[]{828,462},new float[]{808,400},new float[]{800,330},new float[]{820,268},new float[]{880,235},new float[]{960,222},new float[]{1010,205},new float[]{1030,165},new float[]{1020,120},new float[]{1060,70},new float[]{1120,55},new float[]{1190,70} },
            // trục Thu (phải-dưới)
            new float[][]{ new float[]{688,668},new float[]{722,722},new float[]{775,772},new float[]{805,788},new float[]{842,818},new float[]{848,880},new float[]{845,955},new float[]{900,985},new float[]{970,992},new float[]{1022,1020},new float[]{1032,1090},new float[]{1062,1150},new float[]{1130,1140} },
            new float[][]{ new float[]{805,788},new float[]{880,790},new float[]{960,780},new float[]{1040,765},new float[]{1090,715},new float[]{1070,672},new float[]{990,660},new float[]{925,690},new float[]{890,740} },
            new float[][]{ new float[]{848,925},new float[]{900,935},new float[]{960,925} },
            // trục Đông (trái-dưới)
            new float[][]{ new float[]{575,700},new float[]{522,735},new float[]{462,768},new float[]{412,805},new float[]{398,832},new float[]{330,828},new float[]{255,818},new float[]{175,805},new float[]{110,770},new float[]{88,725},new float[]{105,680},new float[]{160,665},new float[]{225,655} },
            new float[][]{ new float[]{398,832},new float[]{392,900},new float[]{355,945},new float[]{300,955},new float[]{235,975},new float[]{185,1000},new float[]{168,1060},new float[]{180,1112} },
            new float[][]{ new float[]{330,950},new float[]{410,990},new float[]{470,1035} },
        };

        void BuildPaths()
        {
            for (int k = 0; k < PathLines.Length; k++)
            {
                var sp = Spline(PathLines[k], 0.5f);
                for (int i = 0; i < sp.Count; i++)
                {
                    float r = 0.8f + 0.25f * Fbm(i * 0.11f, k * 7.3f, 50 + k);
                    float x = sp[i][0], y = sp[i][1];
                    int x0 = (int)Math.Floor(x - r - 1), x1 = (int)Math.Ceiling(x + r + 1), y0 = (int)Math.Floor(y - r - 1), y1 = (int)Math.Ceiling(y + r + 1);
                    for (int xx = x0; xx <= x1; xx++)
                        for (int yy = y0; yy <= y1; yy++)
                        {
                            if (!In(xx, yy) || D.water[IX(xx), IY(yy)] != 0) continue;
                            float dx = xx - x, dy = yy - y; float d2 = dx * dx + dy * dy;
                            if (d2 <= r * r) D.path[IX(xx), IY(yy)] = true;
                            else if (d2 <= (r + 0.6f) * (r + 0.6f) && R01(xx, yy, 77) < 0.30f) D.path[IX(xx), IY(yy)] = true; // viền lởm chởm
                        }
                }
            }
        }

        // -------------------------------------------------------------- bridges
        static readonly float[][] BridgeAnchors = {
            new float[]{357,461}, new float[]{462,767}, new float[]{829,463}, new float[]{803,790} };

        void BuildBridges()
        {
            foreach (var a in BridgeAnchors)
            {
                int y = (int)Math.Round(MY(a[1])), x = (int)Math.Round(MX(a[0]));
                // tìm ô nước gần nhất theo hàng y trong +-8
                int found = int.MinValue;
                for (int d = 0; d <= 8 && found == int.MinValue; d++)
                {
                    if (Wat(x + d, y) || Wat(x + d, y + 1)) found = x + d;
                    else if (Wat(x - d, y) || Wat(x - d, y + 1)) found = x - d;
                }
                if (found == int.MinValue) continue;
                int xl = found, xr = found;
                while (Wat(xl - 1, y) || Wat(xl - 1, y + 1)) xl--;
                while (Wat(xr + 1, y) || Wat(xr + 1, y + 1)) xr++;
                xl -= 2; xr += 2; // gác lên bờ mỗi bên 2 ô
                // đảm bảo nước dưới cầu liền mạch trên 4 hàng (y-1..y+2) để cầu không "lơ lửng"
                for (int xx = xl; xx <= xr; xx++)
                    for (int yy = y - 1; yy <= y + 2; yy++)
                        if (In(xx, yy)) { D.bridge[IX(xx), IY(yy)] = true; D.path[IX(xx), IY(yy)] = false; }
                D.bridges.Add(new BridgeSpawn { xl = xl, xr = xr, y = y });
                // nối đầu cầu với đường mòn: đoạn đường 2 ô rộng, dài 6 ô mỗi phía
                for (int dir = -1; dir <= 1; dir += 2)
                    for (int st = 1; st <= 6; st++)
                    {
                        int sx = dir < 0 ? xl - st : xr + st;
                        for (int sy = y; sy <= y + 1; sy++)
                            if (In(sx, sy) && D.water[IX(sx), IY(sy)] == 0) D.path[IX(sx), IY(sy)] = true;
                    }
            }
        }

        // --------------------------------------------------------------- cliffs
        void AddCliff(int x, int y, byte part)
        {
            if (!In(x, y) || !In(x, y + 1)) return;
            if (D.water[IX(x), IY(y)] != 0 || D.water[IX(x), IY(y + 1)] != 0) return;
            if (D.bridge[IX(x), IY(y)] || D.path[IX(x), IY(y)] || D.path[IX(x), IY(y + 1)]) return;
            if (InPlaza(x, y, 3)) return;
            D.cliff[IX(x), IY(y)] = true; D.cliff[IX(x), IY(y + 1)] = true;
            D.cliffs.Add(new CliffSpawn { x = x, y = y, part = part });
        }

        void Ridge(int x0, int x1, int y, bool curve, float ecx, float ecy, float rx, float ry)
        {
            // dải vách đá chạy ngang từ x0..x1; nếu curve thì bám theo cung trên của ellipse
            int prevY = int.MinValue;
            for (int x = x0; x <= x1; x++)
            {
                int yy = y;
                if (curve)
                {
                    float t = (x - ecx) / rx; if (t < -0.98f || t > 0.98f) continue;
                    yy = (int)Math.Round(ecy + ry * Math.Sqrt(1 - t * t) * 1.02f);
                }
                if (prevY != int.MinValue && Math.Abs(yy - prevY) > 1) yy = prevY + Math.Sign(yy - prevY);
                prevY = yy;
                byte part = (byte)(x == x0 ? 0 : (x == x1 ? 2 : 1));
                AddCliff(x, yy, part);
            }
        }

        void BuildCliffs()
        {
            // 1) cung bắc của mỗi bãi đất trống (như các dải đá xám trên minimap)
            for (int k = 0; k < ClearEll.Length; k++)
            {
                Ell e = ClearEll[k];
                float ecx = MX(e.px), ecy = MY(e.py), rx = e.rx / MM * W, ry = e.ry / MM * W;
                int a = (int)Math.Round(ecx - rx * 0.78f), b = (int)Math.Round(ecx - rx * 0.78f + rx * (0.9f + 0.5f * R01(k, 3, 91)));
                Ridge(a, b, 0, true, ecx, ecy, rx, ry);
                if (k % 2 == 0)
                {
                    int c = (int)Math.Round(ecx + rx * 0.25f), d = (int)Math.Round(ecx + rx * 0.85f);
                    Ridge(c, d, 0, true, ecx, ecy, rx, ry);
                }
            }
            // 2) vài dải ngang rải rác trong rừng
            float[][] extra = {
                new float[]{110,215,230,60}, new float[]{545,455,0,0}, new float[]{540,830,60,0}, new float[]{830,330,0,0},
                new float[]{1010,975,0,0}, new float[]{550,1160,0,0}, new float[]{960,995,0,0}, new float[]{455,845,0,0} };
            for (int k = 0; k < extra.Length; k++)
            {
                int x = (int)Math.Round(MX(extra[k][0])), y = (int)Math.Round(MY(extra[k][1]));
                int len = 8 + (int)(R01(k, 9, 92) * 8);
                Ridge(x, x + len, y, false, 0, 0, 1, 1);
            }
        }

        // --------------------------------------------------------------- props
        static string Folder(Season s)
        {
            switch (s)
            {
                case Season.Spring: return "01_Spring_Xuan";
                case Season.Summer: return "02_Summer_Ha";
                case Season.Autumn: return "03_Autumn_Thu";
                default: return "04_Winter_Dong";
            }
        }
        static string Suf(Season s)
        {
            switch (s)
            {
                case Season.Spring: return "spring";
                case Season.Summer: return "summer";
                case Season.Autumn: return "autumn";
                default: return "winter";
            }
        }

        struct Sp { public string name; public float w; public float col; public Sp(string n, float w, float c) { name = n; this.w = w; col = c; } }

        // ---- danh mục loài cây lớn theo mùa (ten, trọng số, bán kính collider)
        static Sp[] BigTrees(Season s)
        {
            switch (s)
            {
                case Season.Spring: return new[] { new Sp("sakura_spreading_1", 5f, .38f), new Sp("apple_orchard_1", 1.6f, .35f), new Sp("oak_spreading_1", 1.2f, .45f), new Sp("birch_silver_1", 1f, .3f), new Sp("willow_weeping_1", .25f, .4f) };
                case Season.Summer: return new[] { new Sp("oak_spreading_1", 3.2f, .45f), new Sp("pine_scots_1", 2.2f, .35f), new Sp("spruce_norway_1", 2.4f, .35f), new Sp("birch_silver_1", 1.6f, .3f), new Sp("apple_orchard_1", .5f, .35f) };
                case Season.Autumn: return new[] { new Sp("oak_spreading_1", 3f, .45f), new Sp("sakura_spreading_1", 2.4f, .38f), new Sp("birch_silver_1", 1.6f, .3f), new Sp("apple_orchard_1", 1.2f, .35f), new Sp("pine_scots_1", .5f, .35f) };
                default: return new[] { new Sp("spruce_norway_1", 2.2f, .35f), new Sp("pine_scots_1", 1.3f, .35f), new Sp("birch_silver_1", .8f, .3f), new Sp("oak_spreading_1", .5f, .45f) };
            }
        }
        static Sp[] SmallTrees(Season s)
        {
            switch (s)
            {
                case Season.Spring: return new[] { new Sp("sf_cherry_tree", 3f, .25f), new Sp("sf_birch_tree", 1f, .2f), new Sp("sf_maple_tree", 1f, .2f), new Sp("sf_cherry_sapling", 1.4f, .12f) };
                case Season.Summer: return new[] { new Sp("sf_maple_tree", 2f, .2f), new Sp("sf_birch_tree", 2f, .2f), new Sp("sf_cherry_tree", 1f, .25f), new Sp("sf_birch_sapling", 1.4f, .12f) };
                case Season.Autumn: return new[] { new Sp("sf_maple_tree", 3.2f, .2f), new Sp("sf_cherry_tree", 1.6f, .25f), new Sp("sf_birch_tree", 1.2f, .2f), new Sp("sf_maple_sapling", 1.6f, .12f) };
                default: return new[] { new Sp("sf_birch_tree", 1f, .2f), new Sp("sf_maple_tree", .6f, .2f), new Sp("sf_cherry_tree", .4f, .25f) };
            }
        }
        static Sp[] BushList(Season s)
        {
            switch (s)
            {
                case Season.Spring: return new[] { new Sp("bush_round_1", 2f, 0), new Sp("sf_lilac", 2.2f, 0), new Sp("sf_holly", 1f, 0), new Sp("stump_mossy_1", .5f, 0), new Sp("shelf_fungus_on_a_stump_1", .3f, 0) };
                case Season.Summer: return new[] { new Sp("bush_round_1", 2.5f, 0), new Sp("sf_hydrangea_blue", 1.4f, 0), new Sp("sf_hydrangea_pink", 1.4f, 0), new Sp("sf_holly", 1f, 0), new Sp("stump_mossy_1", .5f, 0), new Sp("shelf_fungus_on_a_stump_1", .3f, 0) };
                case Season.Autumn: return new[] { new Sp("bush_round_1", 2f, 0), new Sp("sf_burning_bush", 2.6f, 0), new Sp("sf_holly", .8f, 0), new Sp("stump_mossy_1", .7f, 0), new Sp("shelf_fungus_on_a_stump_1", .5f, 0) };
                default: return new[] { new Sp("bush_round_1", 1.2f, 0), new Sp("!sf_snowy_bush_1", 1.6f, 0), new Sp("!sf_snowy_bush_2", 1.6f, 0), new Sp("!sf_snowy_bush_wide", 1f, 0), new Sp("sf_holly", .6f, 0), new Sp("stump_mossy_1", .4f, 0) };
            }
        }
        static Sp[] CoverList(Season s)
        {
            switch (s)
            {
                case Season.Spring: return new[] { new Sp("flowers_daisies_1", 2f, 0), new Sp("flowers_daisies_2", 2f, 0), new Sp("flowers_lavender_1", 1f, 0), new Sp("flowers_poppies_1", 1f, 0), new Sp("grass_short_1", 2f, 0), new Sp("grass_short_2", 2f, 0), new Sp("clover_clover_1", 1f, 0), new Sp("!sf_crocus_purple", 1f, 0), new Sp("!sf_crocus_white", 1f, 0), new Sp("!sf_daffodils", 1.2f, 0) };
                case Season.Summer: return new[] { new Sp("flowers_daisies_1", 1.2f, 0), new Sp("flowers_lavender_2", 1f, 0), new Sp("flowers_poppies_2", 1f, 0), new Sp("grass_short_1", 2.5f, 0), new Sp("grass_tall_1", 2f, 0), new Sp("grass_tall_2", 2f, 0), new Sp("clover_clover_2", 1f, 0) };
                case Season.Autumn: return new[] { new Sp("@art/FS_DryGrass_short1", 1.6f, 0), new Sp("@art/FS_DryGrass_short2", 1.2f, 0), new Sp("@art/FS_DryGrass_tall1", 2f, 0), new Sp("@art/FS_DryGrass_tall2", 1.6f, 0), new Sp("@art/FS_RustGrass_tall1", 1f, 0), new Sp("@art/FS_RustGrass_short1", .8f, 0), new Sp("flowers_poppies_1", .6f, 0) };
                default: return new[] { new Sp("@art/FS_FrostGrass_short1", 2f, 0), new Sp("@art/FS_FrostGrass_short2", 2f, 0), new Sp("@art/FS_FrostGrass_tall1", 1.4f, 0), new Sp("@art/FS_FrostGrass_tall2", 1f, 0) };
            }
        }
        static readonly string[] AutumnDecor = { "03_Autumn_Thu/Props_And_Decor/sf_acorn_pile", "03_Autumn_Thu/Props_And_Decor/sf_autumn_mushrooms", "03_Autumn_Thu/Props_And_Decor/sf_pinecone_pile" };
        static readonly string[] WinterDecor = {
            "04_Winter_Dong/Props_And_Ice/frostpine_snow_pile", "04_Winter_Dong/Props_And_Ice/frostpine_snow_pile_s", "04_Winter_Dong/Props_And_Ice/sf_snow_pile_small",
            "04_Winter_Dong/Props_And_Ice/frostpine_rock_s", "04_Winter_Dong/Props_And_Ice/frostpine_rock_m", "04_Winter_Dong/Props_And_Ice/frostpine_rock_l",
            "04_Winter_Dong/Props_And_Ice/sf_icicles_small", "04_Winter_Dong/Props_And_Ice/frostpine_ice_crystal", "04_Winter_Dong/Props_And_Ice/sf_snowy_log" };
        static readonly string[] CommonRocks = {
            "Rock_shadow1_1","Rock_shadow1_2","Rock_shadow1_3","Rock_shadow1_4","Rock_shadow2_1","Rock_shadow2_2","Rock_shadow2_3","Rock_shadow3_1","Rock_shadow3_2","Rock_shadow3_3","Rock_shadow3_4" };

        string TreeKey(Season s, string name)
        {
            return Folder(s) + "/Trees/" + name + "_" + Suf(s);
        }
        string BushKey(Season s, string name)
        {
            return Folder(s) + "/Bushes_And_Stumps/" + (name[0] == '!' ? name.Substring(1) : name + "_" + Suf(s));
        }
        string CoverKey(Season s, string name)
        {
            if (name[0] == '@') return name;
            return Folder(s) + "/GroundCover/" + (name[0] == '!' ? name.Substring(1) : name + "_" + Suf(s));
        }

        static Sp Pick(Sp[] list, float r)
        {
            float sum = 0; for (int i = 0; i < list.Length; i++) sum += list[i].w;
            float t = r * sum;
            for (int i = 0; i < list.Length; i++) { t -= list[i].w; if (t <= 0) return list[i]; }
            return list[list.Length - 1];
        }

        // Season dùng để lấy asset cho ô Center (trung tâm): trộn Xuân / Hạ
        Season PropSeason(int x, int y, Season s)
        {
            if (s != Season.Center) return s;
            return R01(x >> 3, y >> 3, 123) < 0.55f ? Season.Spring : Season.Summer;
        }

        bool[,] fWaterBig, fWaterSmall, fPathBig, fPathSmall, fBridge, fCliff;

        bool[,] Dilate(bool[,] src, float r)
        {
            int n = D.w, m = D.h; var dst = new bool[n, m]; int ri = (int)Math.Ceiling(r);
            for (int x = 0; x < n; x++)
                for (int y = 0; y < m; y++)
                {
                    if (!src[x, y]) continue;
                    for (int dx = -ri; dx <= ri; dx++)
                        for (int dy = -ri; dy <= ri; dy++)
                        {
                            if (dx * dx + dy * dy > r * r) continue;
                            int xx = x + dx, yy = y + dy;
                            if (xx >= 0 && yy >= 0 && xx < n && yy < m) dst[xx, yy] = true;
                        }
                }
            return dst;
        }

        void BuildProps()
        {
            int n = D.w, m = D.h;
            var wat = new bool[n, m]; var pth = new bool[n, m]; var brg = new bool[n, m]; var cl = new bool[n, m]; var clr = new bool[n, m];
            for (int x = 0; x < n; x++) for (int y = 0; y < m; y++)
                {
                    wat[x, y] = D.water[x, y] != 0; pth[x, y] = D.path[x, y]; brg[x, y] = D.bridge[x, y]; cl[x, y] = D.cliff[x, y]; clr[x, y] = D.clearing[x, y] != 0;
                }
            var nearWaterBig = Dilate(wat, 2.6f);
            var nearWaterSmall = Dilate(wat, 1.2f);
            var nearPathBig = Dilate(pth, 2.4f);
            var nearPathSmall = Dilate(pth, 1.1f);
            var nearBridge = Dilate(brg, 2.5f);
            var nearCliff = Dilate(cl, 1.6f);
            fWaterBig = nearWaterBig; fWaterSmall = nearWaterSmall; fPathBig = nearPathBig; fPathSmall = nearPathSmall; fBridge = nearBridge; fCliff = nearCliff;

            Func<int, int, bool> plazaBig = (x, y) => InPlaza(x, y, 4);
            Func<int, int, bool> plazaSmall = (x, y) => InPlaza(x, y, 0);

            // ---------- cây lớn
            float stepBig = 2.7f / (float)Math.Sqrt(Math.Max(0.15f, S.treeDensity));
            for (float gy = D.minY; gy < D.minY + m; gy += stepBig)
                for (float gx = D.minX; gx < D.minX + n; gx += stepBig)
                {
                    float px = gx + (Rf(gx, gy, 201) - 0.5f) * stepBig * 0.95f, py = gy + (Rf(gx, gy, 202) - 0.5f) * stepBig * 0.95f;
                    int x = (int)Math.Floor(px), y = (int)Math.Floor(py);
                    if (!In(x, y)) continue;
                    int ix = IX(x), iy = IY(y);
                    if (clr[ix, iy] || nearWaterBig[ix, iy] || nearPathBig[ix, iy] || nearBridge[ix, iy] || nearCliff[ix, iy] || plazaBig(x, y)) continue;
                    Season s = D.season[ix, iy];
                    float nz = Fbm(px * 0.05f + seedOff, py * 0.05f, 61);
                    float p;
                    switch (s)
                    {
                        case Season.Summer: p = 0.40f + nz * 0.95f; break;
                        case Season.Spring: p = 0.18f + nz * 0.95f; break;
                        case Season.Autumn: p = 0.02f + nz * 0.85f; break;
                        case Season.Winter: p = -0.10f + nz * 0.55f; break;
                        default: p = -0.08f + nz * 0.30f; break;
                    }
                    if (Rf(px, py, 203) > p) continue;
                    Season ps = PropSeason(x, y, s);
                    if (ps == Season.Winter && Rf(px, py, 204) < 0.82f) continue; // mùa đông: cây lớn rất thưa, chủ yếu là thông nhỏ
                    Sp sp = Pick(BigTrees(ps), Rf(px, py, 205));
                    D.props.Add(new PropSpawn { x = px, y = py, season = s, cls = PropClass.Tree, key = TreeKey(ps, sp.name), colliderR = sp.col });
                }

            // ---------- cây nhỏ (sf_*) và thông băng tuyết nhỏ
            float stepSm = 1.9f / (float)Math.Sqrt(Math.Max(0.15f, S.treeDensity));
            for (float gy = D.minY; gy < D.minY + m; gy += stepSm)
                for (float gx = D.minX; gx < D.minX + n; gx += stepSm)
                {
                    float px = gx + (Rf(gx, gy, 211) - 0.5f) * stepSm * 0.95f, py = gy + (Rf(gx, gy, 212) - 0.5f) * stepSm * 0.95f;
                    int x = (int)Math.Floor(px), y = (int)Math.Floor(py);
                    if (!In(x, y)) continue;
                    int ix = IX(x), iy = IY(y);
                    if (clr[ix, iy] || nearWaterSmall[ix, iy] || nearPathSmall[ix, iy] || nearBridge[ix, iy] || nearCliff[ix, iy] || plazaBig(x, y)) continue;
                    Season s = D.season[ix, iy];
                    float nz = Fbm(px * 0.07f + 100f, py * 0.07f, 62);
                    Season ps = PropSeason(x, y, s);
                    if (s == Season.Winter)
                    {
                        // thông băng tuyết nhỏ (frostpine) – nhiều và nhỏ như trên minimap
                        float pw = 0.06f + nz * 0.6f;
                        if (Rf(px, py, 213) > pw) continue;
                        float r = Rf(px, py, 214);
                        string nm = r < 0.28f ? "frostpine_pine_1" : r < 0.56f ? "frostpine_pine_2" : r < 0.84f ? "frostpine_pine_3" : "frostpine_bare_tree";
                        D.props.Add(new PropSpawn { x = px, y = py, season = s, cls = PropClass.Tree, key = "04_Winter_Dong/Trees/" + nm, colliderR = 0.18f });
                    }
                    else
                    {
                        float pp = (s == Season.Center ? 0.02f : 0.04f) + nz * (s == Season.Summer ? 0.42f : 0.34f);
                        if (Rf(px, py, 213) > pp) continue;
                        Sp sp = Pick(SmallTrees(ps), Rf(px, py, 215));
                        D.props.Add(new PropSpawn { x = px, y = py, season = s, cls = PropClass.Tree, key = TreeKey(ps, sp.name), colliderR = sp.col });
                    }
                }

            // ---------- bụi, gốc cây
            float stepB = 3.0f / (float)Math.Sqrt(Math.Max(0.15f, S.bushDensity));
            for (float gy = D.minY; gy < D.minY + m; gy += stepB)
                for (float gx = D.minX; gx < D.minX + n; gx += stepB)
                {
                    float px = gx + (Rf(gx, gy, 221) - 0.5f) * stepB, py = gy + (Rf(gx, gy, 222) - 0.5f) * stepB;
                    int x = (int)Math.Floor(px), y = (int)Math.Floor(py);
                    if (!In(x, y)) continue;
                    int ix = IX(x), iy = IY(y);
                    if (nearWaterSmall[ix, iy] || nearPathSmall[ix, iy] || nearBridge[ix, iy] || cl[ix, iy] || plazaSmall(x, y)) continue;
                    Season s = D.season[ix, iy];
                    float pb = (clr[ix, iy] ? 0.10f : 0.28f) * (s == Season.Winter ? 0.8f : 1f);
                    if (Rf(px, py, 223) > pb) continue;
                    Season ps = PropSeason(x, y, s);
                    Sp sp = Pick(BushList(ps), Rf(px, py, 224));
                    D.props.Add(new PropSpawn { x = px, y = py, season = s, cls = PropClass.Bush, key = BushKey(ps, sp.name), colliderR = 0f });
                }

            // ---------- đá
            float stepR = 6.5f / (float)Math.Sqrt(Math.Max(0.15f, S.rockDensity));
            for (float gy = D.minY; gy < D.minY + m; gy += stepR)
                for (float gx = D.minX; gx < D.minX + n; gx += stepR)
                {
                    float px = gx + (Rf(gx, gy, 231) - 0.5f) * stepR, py = gy + (Rf(gx, gy, 232) - 0.5f) * stepR;
                    int x = (int)Math.Floor(px), y = (int)Math.Floor(py);
                    if (!In(x, y)) continue;
                    int ix = IX(x), iy = IY(y);
                    if (nearWaterSmall[ix, iy] || nearPathBig[ix, iy] || nearBridge[ix, iy] || cl[ix, iy] || plazaBig(x, y)) continue;
                    if (Rf(px, py, 233) > 0.55f) continue;
                    Season s = D.season[ix, iy];
                    Season ps = PropSeason(x, y, s);
                    string key;
                    if (ps == Season.Winter && Rf(px, py, 234) < 0.6f)
                        key = new[] { "04_Winter_Dong/Props_And_Ice/frostpine_rock_s", "04_Winter_Dong/Props_And_Ice/frostpine_rock_m", "04_Winter_Dong/Props_And_Ice/frostpine_rock_l" }[(int)(Rf(px, py, 235) * 3) % 3];
                    else
                        key = "00_Common/Props_And_Ruins/Rocks/" + CommonRocks[(int)(Rf(px, py, 236) * CommonRocks.Length) % CommonRocks.Length];
                    D.props.Add(new PropSpawn { x = px, y = py, season = s, cls = PropClass.Rock, key = key, colliderR = key.Contains("frostpine_rock_s") ? 0.2f : 0.38f });
                }

            // ---------- hoa cỏ nền + vật trang trí theo mùa
            float stepC = 2.1f / (float)Math.Sqrt(Math.Max(0.15f, S.coverDensity));
            for (float gy = D.minY; gy < D.minY + m; gy += stepC)
                for (float gx = D.minX; gx < D.minX + n; gx += stepC)
                {
                    float px = gx + (Rf(gx, gy, 241) - 0.5f) * stepC, py = gy + (Rf(gx, gy, 242) - 0.5f) * stepC;
                    int x = (int)Math.Floor(px), y = (int)Math.Floor(py);
                    if (!In(x, y)) continue;
                    int ix = IX(x), iy = IY(y);
                    if (wat[ix, iy] || brg[ix, iy] || pth[ix, iy] || cl[ix, iy] || plazaSmall(x, y)) continue;
                    Season s = D.season[ix, iy];
                    float pc = clr[ix, iy] ? 0.42f : 0.20f;
                    if (s == Season.Winter) pc *= 0.7f;
                    if (Rf(px, py, 243) > pc) continue;
                    Season ps = PropSeason(x, y, s);
                    float r = Rf(px, py, 244);
                    string key; bool decor = false;
                    if (ps == Season.Autumn && r < 0.22f) { key = AutumnDecor[(int)(Rf(px, py, 245) * AutumnDecor.Length) % AutumnDecor.Length]; decor = true; }
                    else if (ps == Season.Winter && r < 0.30f) { key = WinterDecor[(int)(Rf(px, py, 245) * WinterDecor.Length) % WinterDecor.Length]; decor = true; }
                    else key = CoverKey(ps, Pick(CoverList(ps), Rf(px, py, 246)).name);
                    D.props.Add(new PropSpawn { x = px, y = py, season = s, cls = decor ? PropClass.Decor : PropClass.Cover, key = key, colliderR = 0f });
                    // cụm cỏ: thêm vài búi cùng loại quanh điểm này (chỉ với cỏ, không với hoa lẻ / đồ trang trí)
                    if (S.grassClumps && !decor && (key.Contains("grass_") || key.Contains("Grass_")))
                    {
                        int extra = 2 + (int)(Rf(px, py, 251) * 4f);          // 2..5 búi thêm
                        for (int q = 0; q < extra; q++)
                        {
                            float ang = Rf(px, py, 252 + q) * 6.2832f, rad = 0.25f + Rf(px, py, 260 + q) * 0.9f;
                            float qx = px + (float)Math.Cos(ang) * rad, qy = py + (float)Math.Sin(ang) * rad * 0.7f;
                            int qxi = (int)Math.Floor(qx), qyi = (int)Math.Floor(qy);
                            if (!In(qxi, qyi)) continue;
                            int qix = IX(qxi), qiy = IY(qyi);
                            if (wat[qix, qiy] || brg[qix, qiy] || pth[qix, qiy] || cl[qix, qiy] || plazaSmall(qxi, qyi)) continue;
                            string key2 = CoverKey(ps, Pick(CoverList(ps), Rf(qx, qy, 270 + q)).name);
                            if (!(key2.Contains("grass_") || key2.Contains("Grass_"))) key2 = key;
                            D.props.Add(new PropSpawn { x = qx, y = qy, season = s, cls = PropClass.Cover, key = key2, colliderR = 0f });
                        }
                    }
                }
        }

        // =====================================================================
        //  BIOME PHỤ: rừng sâu / đầm lầy / đồng cỏ + phế tích + cây cổ thụ + cây chết + đá tảng + điểm thu thập
        // =====================================================================
        struct ZoneDef { public string type; public float px, py, rx, ry; public ZoneDef(string t, float a, float b, float c, float d) { type = t; px = a; py = b; rx = c; ry = d; } }
        static readonly ZoneDef[] ZoneDefs = {
            new ZoneDef("DarkForest", 760, 140, 135, 95),
            new ZoneDef("DarkForest", 1130, 300, 95, 75),
            new ZoneDef("Swamp", 930, 445, 85, 45),
            new ZoneDef("Swamp", 680, 1000, 85, 60),
            new ZoneDef("Meadow", 985, 735, 125, 65),
            new ZoneDef("Meadow", 1105, 1105, 105, 58),
            new ZoneDef("Meadow", 790, 935, 85, 62),
        };
        // Điểm phế tích: loại 0 đền tượng, 1 vọng đài, 2 cổng đá
        static readonly float[][] RuinSites = {
            new float[]{740,235,0}, new float[]{1150,205,2}, new float[]{1170,905,1}, new float[]{85,205,0}, new float[]{110,1050,2}, new float[]{700,1130,1} };
        static readonly float[][] GiantSites = { new float[]{700,62}, new float[]{1100,228}, new float[]{420,58} };

        float ZoneStrength(ZoneDef z, int x, int y)
        {
            float ex = MX(z.px), ey = MY(z.py), rx = z.rx / MM * W, ry = z.ry / MM * W;
            float dx = (x - ex) / rx, dy = (y - ey) / ry;
            float wob = 1f + (Fbm(x * 0.07f + 7f, y * 0.07f + 3f, 330) - 0.5f) * 0.5f;
            float d = (float)Math.Sqrt(dx * dx + dy * dy) / wob;
            return Math.Min(1f, Math.Max(0f, (1f - d) / 0.45f));
        }

        bool FreeSpot(int x, int y, bool big)
        {
            if (!In(x, y)) return false;
            int ix = IX(x), iy = IY(y);
            if (D.clearing[ix, iy] != 0) return false;
            if (InPlaza(x, y, big ? 4 : 0)) return false;
            if (big) return !(fWaterBig[ix, iy] || fPathBig[ix, iy] || fBridge[ix, iy] || fCliff[ix, iy]);
            return !(fWaterSmall[ix, iy] || fPathSmall[ix, iy] || fBridge[ix, iy] || D.cliff[ix, iy]);
        }

        bool SiteClear(int x, int y, int r)
        {
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int xx = x + dx, yy = y + dy;
                    if (!In(xx, yy)) return false;
                    int ix = IX(xx), iy = IY(yy);
                    if (D.water[ix, iy] != 0 || D.path[ix, iy] || D.cliff[ix, iy] || D.bridge[ix, iy] || InPlaza(xx, yy, 2)) return false;
                }
            return true;
        }

        bool FindSite(float px, float py, int r, out int sx, out int sy)
        {
            int bx = (int)Math.Round(MX(px)), by = (int)Math.Round(MY(py));
            for (int rad = 0; rad <= 14; rad++)
                for (int dx = -rad; dx <= rad; dx++)
                    for (int dy = -rad; dy <= rad; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != rad) continue;
                        if (SiteClear(bx + dx, by + dy, r)) { sx = bx + dx; sy = by + dy; return true; }
                    }
            sx = sy = 0; return false;
        }

        void MarkReserve(int x, int y, int r, byte id)
        {
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    if (dx * dx + dy * dy <= r * r && In(x + dx, y + dy) && D.clearing[IX(x + dx), IY(y + dy)] == 0) D.clearing[IX(x + dx), IY(y + dy)] = id;
        }

        void AddProp(float x, float y, PropClass c, string key, float col = 0f, float scale = 1f, int order = 0, float soft = 0f)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            Season s = In(xi, yi) ? D.season[IX(xi), IY(yi)] : Season.Center;
            D.props.Add(new PropSpawn { x = x, y = y, season = s, cls = c, key = key, colliderR = col, scale = scale, order = order, softShadow = soft });
        }

        struct RuinSite { public int x, y, kind; }
        readonly List<RuinSite> ruinSites = new List<RuinSite>();
        readonly List<int[]> giantSites = new List<int[]>();
        readonly List<ZoneDef> zoneList = new List<ZoneDef>();

        void BuildZonesAndSites()
        {
            // --- vùng (zone) + độ tối nền
            foreach (var z in ZoneDefs)
            {
                zoneList.Add(z);
                D.zones.Add(new ZoneSpawn { type = z.type, x = MX(z.px), y = MY(z.py), rx = z.rx / MM * W, ry = z.ry / MM * W });
                if (z.type == "Meadow")
                {
                    float mx = MX(z.px), my = MY(z.py), mrx = z.rx / MM * W, mry = z.ry / MM * W;
                    for (int x = (int)(mx - mrx * 1.4f); x <= (int)(mx + mrx * 1.4f); x++)
                        for (int y = (int)(my - mry * 1.4f); y <= (int)(my + mry * 1.4f); y++)
                        {
                            if (!In(x, y)) continue;
                            byte mv = (byte)(ZoneStrength(z, x, y) * 255f);
                            if (mv > D.meadow[IX(x), IY(y)]) D.meadow[IX(x), IY(y)] = mv;
                        }
                    continue;
                }
                byte kind = (byte)(z.type == "DarkForest" ? 1 : 2);
                float ex = MX(z.px), ey = MY(z.py), rx = z.rx / MM * W, ry = z.ry / MM * W;
                for (int x = (int)(ex - rx * 1.6f); x <= (int)(ex + rx * 1.6f); x++)
                    for (int y = (int)(ey - ry * 1.6f); y <= (int)(ey + ry * 1.6f); y++)
                    {
                        if (!In(x, y)) continue;
                        float s = ZoneStrength(z, x, y);
                        byte v = (byte)(s * 255f);
                        if (v > D.shade[IX(x), IY(y)]) { D.shade[IX(x), IY(y)] = v; D.shadeKind[IX(x), IY(y)] = kind; }
                    }
            }
            // --- phế tích
            byte rid = 100;
            foreach (var r in RuinSites)
            {
                int sx, sy;
                if (!FindSite(r[0], r[1], 8, out sx, out sy)) continue;
                ruinSites.Add(new RuinSite { x = sx, y = sy, kind = (int)r[2] });
                MarkReserve(sx, sy, 9, rid++);
            }
            // --- cây cổ thụ
            foreach (var g in GiantSites)
            {
                int sx, sy;
                if (!FindSite(g[0], g[1], 9, out sx, out sy)) continue;
                giantSites.Add(new[] { sx, sy });
                MarkReserve(sx, sy, 9, rid++);
            }
        }

        // ---- danh mục
        const string PL = "@plants/";
        static string Art(string n) { return "@art/" + n; }
        static readonly Sp[] DarkTrees = {
            new Sp(PL+"0",2.5f,.3f), new Sp(PL+"1",2.5f,.35f), new Sp(PL+"4",1.5f,.4f), new Sp(PL+"6",1.5f,.3f), new Sp(PL+"9",1.2f,.28f), new Sp(PL+"10",1.2f,.28f),
            new Sp(PL+"31",.8f,.3f), new Sp(PL+"30",.8f,.35f),
            new Sp("02_Summer_Ha/Trees/spruce_norway_1_summer",2.5f,.35f), new Sp("02_Summer_Ha/Trees/pine_scots_1_summer",2f,.35f), new Sp("02_Summer_Ha/Trees/oak_spreading_1_summer",2.5f,.45f) };
        static readonly Sp[] DarkBushes = { new Sp(PL+"32",1f,0), new Sp(PL+"33",1f,0), new Sp(PL+"35",1f,0), new Sp(PL+"37",1f,0), new Sp(PL+"38",1f,0), new Sp("@art/FS_TD_00",1f,0), new Sp("@art/FS_TD_01",1f,0) };
        static readonly Sp[] Ferns = { new Sp("@art/FS_TD_12",1f,0), new Sp("@art/FS_TD_13",1f,0), new Sp("@art/FS_TD_14",1f,0), new Sp("@art/FS_TD_15",1f,0), new Sp("@art/FS_TD_04",.6f,0), new Sp("@art/FS_TD_05",.6f,0) };
        static readonly Sp[] SwampDead = { new Sp("00_Common/Props_And_Ruins/BrokenLogs/Broken_tree2_1-1",2f,.25f), new Sp("00_Common/Props_And_Ruins/BrokenLogs/Broken_tree2_2-1",2f,.25f), new Sp("@art/FS_DeadTreeA",1.5f,.28f), new Sp("@art/FS_DeadTreeB",1.5f,.28f), new Sp("@art/FS_DeadTreeC",1.5f,.28f) };
        static readonly Sp[] Cattails = { new Sp("@art/FS_TD_16",1f,0), new Sp("@art/FS_TD_17",1f,0), new Sp("@art/FS_TD_18",1f,0), new Sp("@art/FS_TD_19",1f,0) };
        static readonly string[] Mushrooms = { "@art/FS_TD_06", "@art/FS_TD_07", "@art/FS_TD_08", "@art/FS_TD_09", "@art/FS_TD_22", "@art/FS_TD_24" };
        static readonly string[] Stumps = { "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree1_4", "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree2_4", "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree3_4", "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree2_3", "@art/FS_TD_02", "@art/FS_TD_03" };
        static readonly string[] Logs = { "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree1_1", "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree2_1", "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree3_1", "@art/FS_TD_02", "@art/FS_TD_03" };
        static readonly string[] Boulders = { "00_Common/Props_And_Ruins/Rocks/Rock_shadow3_1", "00_Common/Props_And_Ruins/Rocks/Rock_shadow3_2", "00_Common/Props_And_Ruins/Rocks/Rock_shadow3_3", "00_Common/Props_And_Ruins/Rocks/Rock_shadow3_4", "00_Common/Props_And_Ruins/Rocks/Rock_shadow1_1", "00_Common/Props_And_Ruins/Rocks/Rock_shadow2_1" };
        static readonly string[] RuinRubble = { "00_Common/Props_And_Ruins/Ruins/Ruin_shadow1_3", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow2_3", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow3_3", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow1_4", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow2_4", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow3_4", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow1_5", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow2_5" };
        static readonly string[] RuinBig = { "00_Common/Props_And_Ruins/Ruins/Ruin_shadow1_1", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow2_1", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow3_1", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow1_2", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow2_2", "00_Common/Props_And_Ruins/Ruins/Ruin_shadow3_2" };

        void AddForage(float x, float y, string key, string item, int amount, string depleted, float respawn, int order = 0)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            Season s = In(xi, yi) ? D.season[IX(xi), IY(yi)] : Season.Center;
            D.props.Add(new PropSpawn { x = x, y = y, season = s, cls = PropClass.Forage, key = key, item = item, amount = amount, depleted = depleted, respawn = respawn, order = order });
        }

        void BuildFeatures()
        {
            float bd = Math.Max(0.2f, S.biomeDensity);
            // ---------- 1) vùng rừng sâu + đầm lầy + đồng cỏ
            foreach (var z in zoneList)
            {
                float ex = MX(z.px), ey = MY(z.py), rx = z.rx / MM * W, ry = z.ry / MM * W;
                int x0 = (int)(ex - rx * 1.2f), x1 = (int)(ex + rx * 1.2f), y0 = (int)(ey - ry * 1.2f), y1 = (int)(ey + ry * 1.2f);
                if (z.type == "DarkForest")
                {
                    for (float gy = y0; gy <= y1; gy += 1.8f / bd)
                        for (float gx = x0; gx <= x1; gx += 1.8f / bd)
                        {
                            float px = gx + (Rf(gx, gy, 301) - 0.5f) * 2f, py = gy + (Rf(gx, gy, 302) - 0.5f) * 2f;
                            int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                            if (!FreeSpot(xi, yi, true)) continue;
                            float s = ZoneStrength(z, xi, yi); if (s <= 0f) continue;
                            if (Rf(px, py, 303) > 0.95f * s) continue;
                            Sp sp = Pick(DarkTrees, Rf(px, py, 304));
                            AddProp(px, py, PropClass.Tree, sp.name, sp.col, 1f, 0, 0.8f);
                        }
                    for (float gy = y0; gy <= y1; gy += 1.5f / bd)
                        for (float gx = x0; gx <= x1; gx += 1.5f / bd)
                        {
                            float px = gx + (Rf(gx, gy, 311) - 0.5f) * 1.4f, py = gy + (Rf(gx, gy, 312) - 0.5f) * 1.4f;
                            int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                            if (!FreeSpot(xi, yi, false)) continue;
                            float s = ZoneStrength(z, xi, yi); if (s <= 0f) continue;
                            float r = Rf(px, py, 313);
                            if (r < 0.20f * s) { Sp sp = Pick(DarkBushes, Rf(px, py, 314)); AddProp(px, py, sp.name.StartsWith(PL) ? PropClass.Bush : PropClass.Bush, sp.name, 0f, 1f, 0, sp.name.StartsWith(PL) ? 0.7f : 0f); }
                            else if (r < 0.46f * s) { Sp sp = Pick(Ferns, Rf(px, py, 315)); AddProp(px, py, PropClass.Cover, sp.name); }
                            else if (r < 0.475f * s) AddForage(px, py, Mushrooms[(int)(Rf(px, py, 316) * Mushrooms.Length) % Mushrooms.Length], "red_mushroom", 1 + (int)(Rf(px, py, 317) * 3f), null, 90f);
                            else if (r < 0.49f * s) AddProp(px, py, PropClass.Decor, Stumps[(int)(Rf(px, py, 318) * Stumps.Length) % Stumps.Length], 0f, 1f, 0, 0.6f);
                            else if (r < 0.497f * s) AddProp(px, py, PropClass.Decor, Logs[(int)(Rf(px, py, 319) * Logs.Length) % Logs.Length], 0.3f, 1f, 0);
                        }
                }
                else if (z.type == "Swamp")
                {
                    for (float gy = y0; gy <= y1; gy += 2.6f / bd)
                        for (float gx = x0; gx <= x1; gx += 2.6f / bd)
                        {
                            float px = gx + (Rf(gx, gy, 321) - 0.5f) * 2.4f, py = gy + (Rf(gx, gy, 322) - 0.5f) * 2.4f;
                            int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                            if (!FreeSpot(xi, yi, true)) continue;
                            float s = ZoneStrength(z, xi, yi); if (s <= 0f) continue;
                            float r = Rf(px, py, 323);
                            if (r < 0.20f * s) { Sp sp = Pick(SwampDead, Rf(px, py, 324)); AddProp(px, py, PropClass.Tree, sp.name, sp.col, 1f, 0, 0.7f); }
                            else if (r < 0.30f * s) AddProp(px, py, PropClass.Tree, "02_Summer_Ha/Trees/willow_weeping_1_summer", 0.35f, 1f, 0, 0.8f);
                        }
                    for (float gy = y0; gy <= y1; gy += 1.3f / bd)
                        for (float gx = x0; gx <= x1; gx += 1.3f / bd)
                        {
                            float px = gx + (Rf(gx, gy, 331) - 0.5f) * 1.2f, py = gy + (Rf(gx, gy, 332) - 0.5f) * 1.2f;
                            int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                            if (!In(xi, yi) || InPlaza(xi, yi, 0)) continue;
                            int ix = IX(xi), iy = IY(yi);
                            if (D.water[ix, iy] != 0 || D.path[ix, iy] || D.bridge[ix, iy] || D.cliff[ix, iy]) continue;
                            float s = ZoneStrength(z, xi, yi); if (s <= 0f) continue;
                            bool nearWater = fWaterBig[ix, iy];
                            float r = Rf(px, py, 333);
                            if (nearWater && r < 0.55f * s) { Sp sp = Pick(Cattails, Rf(px, py, 334)); AddProp(px, py, PropClass.Cover, sp.name); }
                            else if (r < 0.14f * s) { Sp sp = Pick(Ferns, Rf(px, py, 335)); AddProp(px, py, PropClass.Cover, sp.name); }
                            else if (r < 0.165f * s) AddForage(px, py, Mushrooms[(int)(Rf(px, py, 336) * Mushrooms.Length) % Mushrooms.Length], "swamp_mushroom", 1 + (int)(Rf(px, py, 337) * 2f), null, 120f);
                            else if (r < 0.18f * s) AddProp(px, py, PropClass.Decor, Stumps[(int)(Rf(px, py, 338) * Stumps.Length) % Stumps.Length], 0f, 1f, 0, 0.6f);
                            else if (r < 0.185f * s) AddProp(px, py, PropClass.Decor, Logs[(int)(Rf(px, py, 339) * Logs.Length) % Logs.Length], 0.3f, 1f, 0);
                        }
                }
                else // Meadow: đồng cỏ khô cao (mùa Thu)
                {
                    for (float gy = y0; gy <= y1; gy += 0.75f / bd)
                        for (float gx = x0; gx <= x1; gx += 0.75f / bd)
                        {
                            float px = gx + (Rf(gx, gy, 341) - 0.5f) * 0.9f, py = gy + (Rf(gx, gy, 342) - 0.5f) * 0.9f;
                            int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                            if (!In(xi, yi)) continue;
                            int ix = IX(xi), iy = IY(yi);
                            if (D.water[ix, iy] != 0 || D.path[ix, iy] || D.bridge[ix, iy] || D.cliff[ix, iy] || InPlaza(xi, yi, 0) || D.clearing[ix, iy] > 90) continue;
                            float s = ZoneStrength(z, xi, yi); if (s <= 0f) continue;
                            float nz = Fbm(px * 0.12f + 5f, py * 0.12f, 343);
                            if (Rf(px, py, 344) > (0.32f + nz * 0.9f) * s) continue;
                            float rk = Rf(px, py, 345);
                            string nm = rk < 0.30f ? "FS_DryGrass_tall1" : (rk < 0.58f ? "FS_DryGrass_tall2" : (rk < 0.82f ? "FS_RustGrass_tall1" : "FS_RustGrass_tall2"));
                            AddProp(px, py, PropClass.Cover, "@art/" + nm);
                        }
                }
            }

            // ---------- 2) phế tích
            foreach (var rs in ruinSites)
            {
                float cx0 = rs.x + 0.5f, cy0 = rs.y + 0.5f;
                string P = "@art/";
                if (rs.kind == 0)        // đền tượng: 2 tượng đối diện + bia + miếu nhỏ
                {
                    AddProp(cx0, cy0 - 0.6f, PropClass.Decor, P + "FS_PlazaDisc", 0f, 1f, -2);
                    AddProp(cx0 - 2.6f, cy0, PropClass.Decor, P + "FS_StatueA", 0.55f, 1f, 0, 0.9f);
                    AddProp(cx0 + 2.6f, cy0, PropClass.Decor, P + "FS_StatueB", 0.55f, 1f, 0, 0.9f);
                    AddProp(cx0, cy0 + 2.4f, PropClass.Decor, P + "FS_Obelisk", 0.45f, 1f, 0, 0.9f);
                    AddProp(cx0, cy0 - 3.3f, PropClass.Decor, P + "FS_StepStones", 0f, 1f, -2);
                }
                else if (rs.kind == 1)   // vọng đài giữa vòng đá
                {
                    AddProp(cx0, cy0 - 0.2f, PropClass.Decor, P + "FS_StoneCircle", 0f, 1f, -2);
                    AddProp(cx0, cy0 - 0.4f, PropClass.Decor, P + "FS_Gazebo", 1.0f, 1f, 0, 1.0f);
                    AddProp(cx0 + 0.5f, cy0 - 4.2f, PropClass.Decor, P + "FS_StepStones", 0f, 1f, -2);
                    AddProp(cx0 - 3.4f, cy0 + 1.2f, PropClass.Decor, P + "FS_Shrine", 0.4f, 1f, 0, 0.9f);
                }
                else                     // cổng đá + 2 tượng canh + bia rune
                {
                    AddProp(cx0, cy0 + 0.6f, PropClass.Decor, P + "FS_PortalGate", 1.3f, 1f, 0, 0.9f);
                    AddProp(cx0 - 4.2f, cy0 - 0.8f, PropClass.Decor, P + "FS_StatueA", 0.55f, 1f, 0, 0.9f);
                    AddProp(cx0 + 4.2f, cy0 - 0.8f, PropClass.Decor, P + "FS_StatueB", 0.55f, 1f, 0, 0.9f);
                    AddProp(cx0 + 0.2f, cy0 - 3.4f, PropClass.Decor, P + "FS_StoneScatter", 0f, 1f, -2);
                    AddProp(cx0 + 3.1f, cy0 + 2.6f, PropClass.Decor, P + "FS_RuneSlab", 0.45f, 1f, 0, 0.9f);
                }
                // đống đổ nát rải quanh: vùng tối dùng phế tích đen, nơi khác dùng đá/cột màu be
                bool darkSite = In(rs.x, rs.y) && D.shade[IX(rs.x), IY(rs.y)] > 80;
                string[] beige = { "@art/FS_TD_29", "@art/FS_TD_31", "@art/FS_TD_33", "@art/FS_TD_21", "@art/FS_TD_23", "@art/FS_TD_25" };
                int nb = 5 + (int)(Rf(cx0, cy0, 351) * 4f);
                for (int q = 0; q < nb; q++)
                {
                    float a = Rf(cx0, cy0, 352 + q) * 6.2832f, rr = 4.2f + Rf(cx0, cy0, 370 + q) * 3.8f;
                    float px = cx0 + (float)Math.Cos(a) * rr, py = cy0 + (float)Math.Sin(a) * rr * 0.75f;
                    int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                    if (!In(xi, yi) || D.water[IX(xi), IY(yi)] != 0 || D.path[IX(xi), IY(yi)] || D.cliff[IX(xi), IY(yi)]) continue;
                    float r = Rf(px, py, 353);
                    if (darkSite && r < 0.18f) AddProp(px, py, PropClass.Decor, RuinBig[(int)(Rf(px, py, 354) * RuinBig.Length) % RuinBig.Length], 0.9f, 1f, 0, 0.7f);
                    else if (r < 0.32f) AddProp(px, py, PropClass.Decor, "@art/" + (Rf(px, py, 355) < 0.5f ? "FS_BrokenPillar" : "FS_FallenPillar"), 0.4f);
                    else if (darkSite) AddProp(px, py, PropClass.Decor, RuinRubble[(int)(Rf(px, py, 356) * RuinRubble.Length) % RuinRubble.Length], 0.35f);
                    else AddProp(px, py, PropClass.Decor, beige[(int)(Rf(px, py, 356) * beige.Length) % beige.Length], 0.3f);
                }
                // cây leo, dương xỉ mọc quanh phế tích
                for (int q = 0; q < 14; q++)
                {
                    float a = Rf(cx0, cy0, 380 + q) * 6.2832f, rr = 1.5f + Rf(cx0, cy0, 400 + q) * 7f;
                    float px = cx0 + (float)Math.Cos(a) * rr, py = cy0 + (float)Math.Sin(a) * rr * 0.75f;
                    int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                    if (!In(xi, yi) || D.water[IX(xi), IY(yi)] != 0 || D.path[IX(xi), IY(yi)]) continue;
                    Sp sp = Pick(Ferns, Rf(px, py, 357)); AddProp(px, py, PropClass.Cover, sp.name);
                }
            }

            // ---------- 3) cây cổ thụ
            foreach (var g in giantSites)
            {
                AddProp(g[0] + 0.5f, g[1] + 0.5f, PropClass.Tree, "@art/FS_GiantTree", 1.5f, 1f, 0, 0.95f);
                // vài đá + bụi quanh gốc
                for (int q = 0; q < 6; q++)
                {
                    float a = Rf(g[0], g[1], 410 + q) * 6.2832f, rr = 3.5f + Rf(g[0], g[1], 420 + q) * 4f;
                    float px = g[0] + (float)Math.Cos(a) * rr, py = g[1] + (float)Math.Sin(a) * rr * 0.7f;
                    int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                    if (!In(xi, yi) || D.water[IX(xi), IY(yi)] != 0 || D.path[IX(xi), IY(yi)]) continue;
                    if (q % 2 == 0) AddProp(px, py, PropClass.Rock, "00_Common/Props_And_Ruins/Rocks/Rock_shadow1_" + (1 + q % 3), 0.38f);
                    else AddProp(px, py, PropClass.Cover, Ferns[(int)(Rf(px, py, 430) * Ferns.Length) % Ferns.Length].name);
                }
            }

            // ---------- 4) đá tảng (cụm 1-3 tảng, phóng to) + cây chết rải rác + điểm thu thập chung
            float stepB = 8.5f / (float)Math.Sqrt(bd);
            for (float gy = D.minY; gy < D.minY + D.h; gy += stepB)
                for (float gx = D.minX; gx < D.minX + D.w; gx += stepB)
                {
                    float px = gx + (Rf(gx, gy, 441) - 0.5f) * stepB, py = gy + (Rf(gx, gy, 442) - 0.5f) * stepB;
                    int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                    if (!FreeSpot(xi, yi, true)) continue;
                    int ix = IX(xi), iy = IY(yi);
                    Season s = D.season[ix, iy];
                    float p = s == Season.Autumn ? 0.42f : (D.shadeKind[ix, iy] == 1 ? 0.35f : (s == Season.Winter ? 0.22f : 0.14f));
                    if (Rf(px, py, 443) > p) continue;
                    int cnt = 1 + (int)(Rf(px, py, 444) * 2.6f);
                    for (int q = 0; q < cnt; q++)
                    {
                        float bx = px + (q == 0 ? 0f : (Rf(px, py, 445 + q) - 0.5f) * 4.2f), by = py + (q == 0 ? 0f : (Rf(px, py, 450 + q) - 0.5f) * 2.4f);
                        int bxi = (int)Math.Floor(bx), byi = (int)Math.Floor(by);
                        if (!FreeSpot(bxi, byi, false)) continue;
                        float sc = q == 0 ? 1.45f + Rf(px, py, 455) * 0.55f : 0.9f + Rf(bx, by, 456) * 0.4f;
                        string key = Boulders[(int)(Rf(bx, by, 457) * Boulders.Length) % Boulders.Length];
                        AddProp(bx, by, PropClass.Rock, key, 0.9f * sc * 0.5f + 0.2f, sc);
                    }
                }
            // cây chết rải rác (Thu nhiều nhất)
            float stepD = 6.5f / (float)Math.Sqrt(bd);
            for (float gy = D.minY; gy < D.minY + D.h; gy += stepD)
                for (float gx = D.minX; gx < D.minX + D.w; gx += stepD)
                {
                    float px = gx + (Rf(gx, gy, 461) - 0.5f) * stepD, py = gy + (Rf(gx, gy, 462) - 0.5f) * stepD;
                    int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                    if (!FreeSpot(xi, yi, true)) continue;
                    Season s = D.season[IX(xi), IY(yi)];
                    float p = s == Season.Autumn ? 0.30f : (s == Season.Winter ? 0.08f : (s == Season.Summer ? 0.05f : 0.03f));
                    if (Rf(px, py, 463) > p) continue;
                    string key = Rf(px, py, 464) < 0.6f ? Art("FS_DeadTree" + "ABC"[(int)(Rf(px, py, 465) * 3f) % 3]) : "00_Common/Props_And_Ruins/BrokenLogs/Broken_tree2_" + (Rf(px, py, 466) < 0.5f ? "1-1" : "2-1");
                    AddProp(px, py, PropClass.Tree, key, 0.25f, 1f, 0, 0.7f);
                }
            // điểm thu thập chung: bụi quả đỏ (holly), đống hạt / nấm theo mùa
            float stepF = 10f / (float)Math.Sqrt(bd);
            for (float gy = D.minY; gy < D.minY + D.h; gy += stepF)
                for (float gx = D.minX; gx < D.minX + D.w; gx += stepF)
                {
                    float px = gx + (Rf(gx, gy, 471) - 0.5f) * stepF, py = gy + (Rf(gx, gy, 472) - 0.5f) * stepF;
                    int xi = (int)Math.Floor(px), yi = (int)Math.Floor(py);
                    if (!FreeSpot(xi, yi, false)) continue;
                    Season s = D.season[IX(xi), IY(yi)];
                    Season ps = PropSeason(xi, yi, s);
                    if (Rf(px, py, 473) > 0.55f) continue;
                    float r = Rf(px, py, 474);
                    if (ps == Season.Winter)
                    {
                        if (r < 0.5f) AddForage(px, py, "04_Winter_Dong/Props_And_Ice/frostpine_ice_crystal", "ice_crystal", 1 + (int)(Rf(px, py, 475) * 2f), null, 150f);
                    }
                    else if (ps == Season.Autumn && r < 0.5f)
                        AddForage(px, py, AutumnDecor[(int)(Rf(px, py, 476) * AutumnDecor.Length) % AutumnDecor.Length], "forest_nuts", 2 + (int)(Rf(px, py, 477) * 4f), null, 100f);
                    else if (r < 0.6f)
                        AddForage(px, py, BushKey(ps, "sf_holly"), "crimberry", 3 + (int)(Rf(px, py, 478) * 4f), BushKey(ps, "bush_round_1"), 120f);
                    else
                        AddForage(px, py, Mushrooms[(int)(Rf(px, py, 479) * Mushrooms.Length) % Mushrooms.Length], "red_mushroom", 1 + (int)(Rf(px, py, 480) * 3f), null, 90f);
                }
        }

        // độ tối của vùng rừng sâu / đầm lầy cho từng vật thể
        void ApplyShadeToProps()
        {
            foreach (var p in D.props)
            {
                int xi = (int)Math.Floor(p.x), yi = (int)Math.Floor(p.y);
                if (!In(xi, yi)) continue;
                p.shade = D.shade[IX(xi), IY(yi)]; p.shadeKind = D.shadeKind[IX(xi), IY(yi)];
            }
        }
    }
}
