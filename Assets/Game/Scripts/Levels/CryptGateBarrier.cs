using System.Collections.Generic;
using DungeonMerchant.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMerchant.Levels
{
    // [TÌM] kết giới cổng phép màn 1 | hoạt ảnh cổng khu | thay vạch tím
    // [TIM] ket gioi cong phep man 1 | hoat anh cong khu | thay vach tim
    // Hình ảnh động cho cổng phép giữa các khu của Level 1: dải năng lượng chảy, phù văn nhấp nháy,
    // hai trụ ấn có pha lê và hạt sáng bay lên. Đây chỉ là phần hiển thị: va chạm và logic đóng/mở vẫn
    // nằm ở GameObject cổng do CryptLevelController quản lý; component này đọc gate.activeSelf mỗi khung
    // để chạy hoạt ảnh dựng lên (cổng đóng) hoặc tan biến (cổng mở). Mọi sprite được vẽ bằng code.
    public sealed class CryptGateBarrier : MonoBehaviour
    {
        private const float PixelsPerUnit = 32f;
        private const int BandFrames = 8, BandWidth = 32, BandHeight = 24;
        private const int RuneTileWidth = 128, RuneTileHeight = 16;
        private const float FrameRate = 12f;
        private const int FixedOrder = 20000;

        private static readonly Color Violet = new Color(0.62f, 0.3f, 1f);
        private static readonly Color Lavender = new Color(0.94f, 0.86f, 1f);
        private static Sprite[] bandSprites;
        private static Sprite runeSprite, stoneSprite, crystalSprite, moteSprite;

        private sealed class Mote { public Transform transform; public SpriteRenderer renderer; public float along, side, age, life, speed; }

        private GameObject gate;
        private Transform visuals, bandTransform, runeTransform;
        private SpriteRenderer band, runes;
        private readonly List<SpriteRenderer> crystals = new List<SpriteRenderer>();
        private readonly List<CryptReadability> glows = new List<CryptReadability>();
        private readonly List<Mote> motes = new List<Mote>();
        private float length, presence, flash, phase;
        private bool vertical, initialized, lastClosed;

        // Mô tả: Tạo kết giới cho một cổng: đặt tại tâm cổng, dựng dải năng lượng/phù văn theo chiều dài cổng,
        //   hai trụ ấn ở hai đầu và các hạt sáng. 'gate' là GameObject có collider mà controller bật/tắt.
        public static CryptGateBarrier Create(GameObject gate, Vector2 center, Vector2 size, Transform parent)
        {
            EnsureSprites();
            var go = new GameObject(gate.name + " - Kết giới");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var barrier = go.AddComponent<CryptGateBarrier>();
            barrier.Build(gate, size);
            return barrier;
        }

        // Mô tả: Dựng các phần hình ảnh. Cổng ngang được Y-sort (nhân vật đi trước/sau tự nhiên),
        //   cổng dọc vẽ ở thứ tự cố định cao như vạch cũ.
        private void Build(GameObject target, Vector2 size)
        {
            gate = target;
            vertical = size.y > size.x;
            length = Mathf.Max(size.x, size.y);
            phase = Random.value * 10f;

            visuals = new GameObject("Visuals").transform;
            visuals.SetParent(transform, false);
            int baseOrder = 0;
            if (vertical) baseOrder = FixedOrder;
            else { visuals.gameObject.AddComponent<SortingGroup>(); visuals.gameObject.AddComponent<CryptDepthSorting>(); }

            var axis = new GameObject("Axis").transform;
            axis.SetParent(visuals, false);
            if (vertical) axis.localRotation = Quaternion.Euler(0f, 0f, 90f);

            band = CreateRenderer("Energy Band", axis, bandSprites[0], baseOrder);
            band.drawMode = SpriteDrawMode.Tiled; band.tileMode = SpriteTileMode.Continuous;
            band.size = new Vector2(length, BandHeight / PixelsPerUnit);
            bandTransform = band.transform;

            runes = CreateRenderer("Runes", axis, runeSprite, baseOrder + 1);
            runes.drawMode = SpriteDrawMode.Tiled; runes.tileMode = SpriteTileMode.Continuous;
            runes.size = new Vector2(length, RuneTileHeight / PixelsPerUnit);
            runeTransform = runes.transform;

            int moteCount = Mathf.Clamp(Mathf.RoundToInt(length * 1.6f), 4, 16);
            for (int i = 0; i < moteCount; i++)
            {
                var r = CreateRenderer("Hạt sáng", visuals, moteSprite, baseOrder + 2);
                var mote = new Mote { transform = r.transform, renderer = r };
                Respawn(mote, true);
                motes.Add(mote);
            }

            // Two seal stones anchor the barrier. They stay as props when the gate is open, with the crystal dimmed.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 end = vertical
                    ? new Vector2(0f, s > 0 ? length * 0.5f - 0.5f : -length * 0.5f + 0.25f)
                    : new Vector2(s * (length * 0.5f - 0.25f), 0f);
                var stone = new GameObject("Trụ ấn");
                stone.transform.SetParent(transform, false);
                stone.transform.localPosition = end;
                stone.AddComponent<SortingGroup>();
                stone.AddComponent<CryptDepthSorting>();
                CreateRenderer("Đá", stone.transform, stoneSprite, 0);
                var crystal = CreateRenderer("Pha lê", stone.transform, crystalSprite, 1);
                crystal.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                crystals.Add(crystal);
                var glow = stone.AddComponent<CryptReadability>();
                glow.Radius = 0.9f;
                glows.Add(glow);
            }
        }

        // Mô tả: Tạo một SpriteRenderer con với sprite và sortingOrder cho trước.
        private static SpriteRenderer CreateRenderer(string name, Transform parent, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        // Mô tả: Đặt lại một hạt sáng tại vị trí ngẫu nhiên dọc cổng với thời gian sống/tốc độ bay lên mới.
        private void Respawn(Mote mote, bool randomAge)
        {
            float half = Mathf.Max(0.1f, length * 0.5f - 0.2f);
            mote.along = Random.Range(-half, half);
            mote.side = Random.Range(-0.12f, 0.12f);
            mote.life = Random.Range(0.9f, 1.6f);
            mote.age = randomAge ? Random.Range(0f, mote.life) : 0f;
            mote.speed = Random.Range(0.45f, 0.85f);
        }

        // [TÌM] hoạt ảnh kết giới đóng mở
        // [TIM] hoat anh ket gioi dong mo
        // Mô tả: Mỗi khung (sau khi controller cập nhật cổng): so trạng thái cổng để chạy hiệu ứng dựng lên (0.3s)
        //   hoặc tan biến (0.45s) kèm chớp sáng; đổi khung dải năng lượng (12 fps), nhịp phù văn, pha lê và hạt sáng.
        private void LateUpdate()
        {
            if (gate == null) { Destroy(gameObject); return; }
            bool closed = gate.activeSelf;
            if (!initialized) { initialized = true; lastClosed = closed; presence = closed ? 1f : 0f; }
            else if (closed != lastClosed) { lastClosed = closed; flash = 1f; }

            float dt = Time.deltaTime;
            presence = Mathf.MoveTowards(presence, closed ? 1f : 0f, dt / (closed ? 0.3f : 0.45f));
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);
            float eased = presence * presence * (3f - 2f * presence);
            float t = Time.time + phase;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);

            for (int i = 0; i < crystals.Count; i++)
            {
                float a = Mathf.Lerp(0.3f, 0.75f + 0.25f * pulse, eased) + flash * 0.5f;
                crystals[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                crystals[i].transform.localPosition = new Vector3(0f, 0.78f + 0.04f * Mathf.Sin(t * 2.6f + i), 0f);
                bool lit = presence > 0.5f;
                if (glows[i].enabled != lit) glows[i].enabled = lit;
            }

            bool visible = presence > 0.001f || flash > 0.001f;
            if (visuals.gameObject.activeSelf != visible) visuals.gameObject.SetActive(visible);
            if (!visible) return;

            band.sprite = bandSprites[(int)(t * FrameRate) % BandFrames];
            float thickness = Mathf.Lerp(0.15f, 1f, eased) + flash * 0.5f;
            bandTransform.localScale = new Vector3(1f, thickness, 1f);
            runeTransform.localScale = new Vector3(1f, Mathf.Min(1f, thickness), 1f);
            float flicker = 0.92f + 0.08f * Mathf.Sin(t * 17f);
            band.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(eased, flash * 0.8f) * flicker));
            runes.color = new Color(1f, 1f, 1f, Mathf.Clamp01(eased * (0.35f + 0.55f * pulse) + flash * 0.6f));

            float rise = 1f + flash * 2f;
            foreach (var mote in motes)
            {
                mote.age += dt * rise;
                if (mote.age >= mote.life) Respawn(mote, false);
                float k = mote.age / mote.life;
                Vector2 basePos = vertical ? new Vector2(mote.side, mote.along) : new Vector2(mote.along, mote.side);
                basePos += new Vector2(Mathf.Sin(mote.age * 4f + mote.along) * 0.05f, mote.speed * mote.age);
                mote.transform.localPosition = basePos;
                mote.renderer.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * Mathf.Max(eased, flash));
            }
        }

        // ---------- Procedural pixel art ----------

        // Mô tả: Tạo (một lần, dùng chung) toàn bộ sprite của kết giới: 8 khung dải năng lượng, phù văn, trụ đá, pha lê, hạt sáng.
        private static void EnsureSprites()
        {
            if (bandSprites != null && bandSprites[0] != null && runeSprite != null) return;
            bandSprites = new Sprite[BandFrames];
            for (int f = 0; f < BandFrames; f++) bandSprites[f] = BuildBandFrame(f);
            runeSprite = BuildRunes();
            stoneSprite = BuildStone();
            crystalSprite = BuildCrystal();
            moteSprite = BuildMote();
        }

        // Mô tả: Tạo Texture2D trong suốt, lọc Point (giữ nét pixel), không lưu vào asset.
        private static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixels(new Color[w * h]);
            return tex;
        }

        // Mô tả: Đóng gói texture thành sprite (FullRect để dùng được chế độ vẽ Tiled).
        private static Sprite ToSprite(Texture2D tex, Vector2 pivot)
        {
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Mô tả: Một khung dải năng lượng 32x24 px, lặp liền mạch theo chiều dài. Mỗi khung dịch sóng 4 px
        //   nên 8 khung tạo dòng chảy liên tục; gồm quầng tím mềm, lõi sáng ở giữa và hai tia điện uốn lượn.
        private static Sprite BuildBandFrame(int frame)
        {
            var tex = NewTexture(BandWidth, BandHeight);
            float shift = frame * (BandWidth / (float)BandFrames);
            float pixel = 2f / BandHeight;
            for (int y = 0; y < BandHeight; y++)
            for (int x = 0; x < BandWidth; x++)
            {
                float v = (y + 0.5f) / BandHeight * 2f - 1f;
                float u = (x - shift) / BandWidth * Mathf.PI * 2f;
                float w = (x + shift * 2f) / BandWidth * Mathf.PI * 2f;
                float body = Mathf.Exp(-v * v * 3.5f);
                float core = Mathf.Exp(-v * v * 60f);
                float energy = 0.55f + 0.45f * Mathf.Sin(u * 2f + v * 2f);
                float fil = 0f;
                if (Mathf.Abs(v - 0.38f * Mathf.Sin(u)) < pixel * 0.75f) fil += 0.8f;
                if (Mathf.Abs(v + 0.3f * Mathf.Sin(w * 2f)) < pixel * 0.75f) fil += 0.55f;
                float alpha = Mathf.Clamp01(body * 0.4f * energy + core * 0.85f + fil * body);
                alpha = Mathf.Round(alpha * 10f) / 10f;
                if (alpha <= 0f) continue;
                Color c = Color.Lerp(Violet, Lavender, Mathf.Clamp01(core + fil * 0.7f));
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
            return ToSprite(tex, new Vector2(0.5f, 0.5f));
        }

        private static readonly string[][] Glyphs =
        {
            new[] { "..#.#..", ".#####.", "..#.#..", "..#.#..", "#######", "..#.#..", "..#.#..", ".#####.", "..#.#.." },
            new[] { "...#...", "..#.#..", ".#...#.", "#..#..#", "#.###.#", "#..#..#", ".#...#.", "..#.#..", "...#..." },
            new[] { "#.....#", ".#...#.", "..#.#..", "...#...", "..###..", "...#...", "..#.#..", ".#...#.", "#.....#" },
            new[] { "..###..", ".#...#.", "#..#..#", "...#...", ".#####.", "...#...", "#..#..#", ".#...#.", "..###.." },
        };

        // Mô tả: Dải phù văn 128x16 px (4 ký tự, mỗi ký tự cách 1 đơn vị), nét sáng có viền tím mờ.
        private static Sprite BuildRunes()
        {
            var tex = NewTexture(RuneTileWidth, RuneTileHeight);
            Color halo = Violet; halo.a = 0.35f;
            for (int g = 0; g < Glyphs.Length; g++)
            {
                int left = g * 32 + 13, top = 12;
                string[] rows = Glyphs[g];
                for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != '#') continue;
                    int px = left + c, py = top - r;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int hx = px + dx, hy = py + dy;
                        if (hx < 0 || hy < 0 || hx >= RuneTileWidth || hy >= RuneTileHeight) continue;
                        if (tex.GetPixel(hx, hy).a < halo.a) tex.SetPixel(hx, hy, halo);
                    }
                }
                for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                    if (rows[r][c] == '#') tex.SetPixel(left + c, top - r, Lavender);
            }
            return ToSprite(tex, new Vector2(0.5f, 0.5f));
        }

        // Mô tả: Trụ ấn bằng đá 12x20 px: đế rộng, thân thuôn, mặt trái sáng/phải tối, viền đậm và rãnh phù văn tím giữa thân.
        private static Sprite BuildStone()
        {
            const int w = 12, h = 20;
            var tex = NewTexture(w, h);
            var outline = new Color(0.07f, 0.07f, 0.11f);
            var light = new Color(0.4f, 0.4f, 0.52f);
            var mid = new Color(0.27f, 0.27f, 0.36f);
            var dark = new Color(0.17f, 0.17f, 0.24f);
            var groove = new Color(0.72f, 0.48f, 1f);
            bool Inside(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return false;
                float hw = y < 2 ? 6f : y < 4 ? 5f : y < 14 ? 4f : y < 17 ? 3f : y < 19 ? 2f : 1f;
                return Mathf.Abs(x + 0.5f - w * 0.5f) <= hw;
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!Inside(x, y)) continue;
                bool edge = !Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || !Inside(x, y + 1);
                Color c = edge ? outline : x < 5 ? light : x < 7 ? mid : dark;
                if (!edge && y >= 6 && y <= 11 && (x == 5 || x == 6) && y != 9) c = groove;
                tex.SetPixel(x, y, c);
            }
            return ToSprite(tex, new Vector2(0.5f, 0.1f));
        }

        // Mô tả: Pha lê hình thoi 7x11 px, lõi sáng chuyển dần sang tím ở mép.
        private static Sprite BuildCrystal()
        {
            const int w = 7, h = 11;
            var tex = NewTexture(w, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Abs(x - 3f) / 3.5f + Mathf.Abs(y - 5f) / 5.5f;
                if (d > 1f) continue;
                Color c = Color.Lerp(Lavender, Violet, Mathf.Clamp01(d * 1.3f));
                if (x == 2 && y >= 5 && y <= 7) c = Color.white;
                tex.SetPixel(x, y, c);
            }
            return ToSprite(tex, new Vector2(0.5f, 0.5f));
        }

        // Mô tả: Hạt sáng 4x4 px: tâm 2x2 sáng, viền tím mờ, góc trong suốt.
        private static Sprite BuildMote()
        {
            var tex = NewTexture(4, 4);
            Color edge = Violet; edge.a = 0.55f;
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                bool corner = (x == 0 || x == 3) && (y == 0 || y == 3);
                bool center = x >= 1 && x <= 2 && y >= 1 && y <= 2;
                if (!corner) tex.SetPixel(x, y, center ? Lavender : edge);
            }
            return ToSprite(tex, new Vector2(0.5f, 0.5f));
        }
    }
}
