import math, random, sys
from PIL import Image

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
N = 64
random.seed(7)

def hexc(h): h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) for i in (0, 2, 4))
BG = [hexc(c) for c in ("#07050c", "#0d0918", "#150f25", "#1f1636", "#2b1e4a", "#3a2862")]
RUNE, RUNE_HI = hexc("#6b42b8"), hexc("#b48cff")
MIST = hexc("#3b3258")
TEAL_DIM, TEAL, TEAL_HI = hexc("#0f4a44"), hexc("#16a387"), hexc("#7df5cf")
RIM = hexc("#8d70cc")
OUTLINE = hexc("#040307")
BRASS, BRASS_HI = hexc("#9a7440"), hexc("#e0b86a")
FRAME_IN = hexc("#4a3474")

BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
def dith(x, y, v):
    """Ordered dithering: True with probability v (0..1)."""
    return v * 16 > BAYER[y % 4][x % 4] + 0.5

def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))

canvas = [[BG[0] for _ in range(N)] for _ in range(N)]
def put(x, y, c):
    if 0 <= x < N and 0 <= y < N: canvas[y][x] = c

# 1. Radial night gradient, dithered between palette steps.
cx, cy = 31, 30
for y in range(N):
    for x in range(N):
        d = math.hypot(x - cx, (y - cy) * 1.05) / 44.0
        v = max(0.0, 1.0 - d) * (len(BG) - 1)
        i = int(v); f = v - i
        canvas[y][x] = BG[min(i + 1, len(BG) - 1)] if dith(x, y, f) else BG[i]

# 2. Soft halo behind the hood.
hx, hy = 27, 21
for y in range(N):
    for x in range(N):
        d = math.hypot(x - hx, y - hy)
        if d < 15 and dith(x, y, (1 - d / 15) * 0.55):
            canvas[y][x] = lerp(canvas[y][x], BG[-1], 0.7)

# 3. Rune seal circle (clean rings + radial ticks + faint aura).
sx, sy = 31, 33
for y in range(N):
    for x in range(N):
        d = math.hypot(x - sx, y - sy)
        a = math.atan2(y - sy, x - sx)
        if abs(d - 26) < 0.5: put(x, y, RUNE)
        elif abs(d - 21.5) < 0.5 and (x + y) % 2 == 0: put(x, y, lerp(RUNE, BG[3], 0.25))
        elif 26.5 < d < 28.5 and dith(x, y, 0.22): put(x, y, lerp(canvas[y][x], RUNE, 0.35))
for k in range(8):
    a = k * math.pi / 4 + math.pi / 8
    for r in (22.6, 23.6, 24.6):
        put(round(sx + math.cos(a) * r), round(sy + math.sin(a) * r), RUNE_HI if r > 24 else RUNE)
for k in range(8):  # small diamond marks between ticks
    a = k * math.pi / 4
    gx, gy = round(sx + math.cos(a) * 23.6), round(sy + math.sin(a) * 23.6)
    put(gx, gy, RUNE)

# 4. Back mist.
for y in range(44, N):
    for x in range(N):
        v = (y - 44) / 20.0 * (0.55 + 0.25 * math.sin(x * 0.35 + y * 0.2))
        if dith(x, y, v): canvas[y][x] = lerp(canvas[y][x], MIST, 0.75)

# 4b. Sword sweep trail behind the hero, from the blade tip down the right side.
for y in range(N):
    for x in range(N):
        d = math.hypot(x - sx, y - sy)
        a = math.degrees(math.atan2(y - sy, x - sx))
        if -26 <= a <= 85 and 23.2 <= d <= 26.2:
            t = 1 - (a + 26) / 111.0
            core = abs(d - 24.6) < 0.7
            if core and dith(x, y, 0.5 + 0.5 * t): put(x, y, TEAL_HI if t > 0.7 else TEAL)
            elif dith(x, y, 0.75 * t): put(x, y, lerp(canvas[y][x], TEAL_DIM, 0.85))

# 5. Character (front-facing frame recovered from the in-game walk sheet).
spr = Image.open("native_front.png").convert("RGBA")
sp = spr.load()
bx0, by0, bx1, by1 = spr.getbbox()
dx, dy = 3, 2
dy -= 0
solid = set()
for y in range(by0, by1):
    for x in range(bx0, bx1):
        if sp[x, y][3]: solid.add((x + dx, y + dy))

# glow around the emerald blade
teal_px = set()
for y in range(by0, by1):
    for x in range(bx0, bx1):
        r, g, b, a = sp[x, y]
        if a and g > r + 25 and g > b - 5: teal_px.add((x + dx, y + dy))
EYE = [(18 + dx, 26 + dy), (19 + dx, 26 + dy), (29 + dx, 26 + dy), (30 + dx, 26 + dy)]
glow_src = teal_px | set(EYE)
for y in range(N):
    for x in range(N):
        if (x, y) in solid: continue
        d = min((math.hypot(x - a, y - b) for a, b in glow_src), default=99)
        if d <= 1.0: canvas[y][x] = lerp(canvas[y][x], TEAL, 0.55)
        elif d <= 2.2 and dith(x, y, 0.5): canvas[y][x] = lerp(canvas[y][x], TEAL_DIM, 0.8)
        elif d <= 3.4 and dith(x, y, 0.18): canvas[y][x] = lerp(canvas[y][x], TEAL_DIM, 0.6)

# dark outline so the silhouette reads on the dark background
for (x, y) in list(solid):
    for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        n = (x + ox, y + oy)
        if n not in solid and (n[0] - dx, n[1] - dy) not in teal_px: put(n[0], n[1], OUTLINE)
# glow pixels stay on top of the outline near the blade
for (x, y) in teal_px:
    for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        n = (x + ox, y + oy)
        if n not in solid: put(n[0], n[1], lerp(BG[2], TEAL, 0.6))

for (x, y) in solid:
    r, g, b, a = sp[x - dx, y - dy]
    c = (r, g, b)
    if (x, y) in teal_px:  # Hồn Tinh blade glows
        c = lerp(c, TEAL_HI if (r + g + b) > 240 else TEAL, 0.8)
    if r > 90 and r > b + 10 and (x, y) not in teal_px:  # face in the hood's shadow
        c = lerp(c, (70, 52, 84), 0.5)
    # violet back-light on the upper-left edges
    if (x - 1, y) not in solid or (x, y - 1) not in solid:
        if (x, y) not in teal_px: c = lerp(c, RIM, 0.45)
    put(x, y, c)
# glowing eye under the hood
put(*EYE[0], TEAL); put(*EYE[1], TEAL_HI); put(*EYE[2], TEAL_HI); put(*EYE[3], TEAL)
for (ex, ey) in EYE:  # faint teal spill on the face around the eyes
    for ox, oy in ((0, 1), (-1, 0), (1, 0)):
        n = (ex + ox, ey + oy)
        if n in solid and n not in EYE: put(n[0], n[1], lerp(canvas[n[1]][n[0]], TEAL, 0.25))

# 6. Sparks and embers.
for (x, y, c) in [(57, 18, TEAL_HI), (59, 24, TEAL), (53, 14, TEAL), (60, 31, TEAL_HI), (50, 47, TEAL),
                  (55, 52, TEAL_HI), (46, 57, TEAL), (8, 14, RUNE_HI), (6, 30, RUNE), (12, 8, RUNE),
                  (46, 8, RUNE_HI), (41, 5, RUNE), (7, 46, RUNE_HI), (4, 22, RUNE)]:
    if (x, y) not in solid: put(x, y, c)
for (x, y) in [(57, 18), (60, 31), (8, 14), (46, 8)]:  # tiny cross flares
    for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        if (x + ox, y + oy) not in solid: put(x + ox, y + oy, lerp(canvas[y + oy][x + ox], canvas[y][x], 0.5))

# 7. Front mist over the feet.
for y in range(47, N):
    for x in range(N):
        v = ((y - 46) / 17.0) ** 1.6 * (0.7 + 0.4 * math.sin(x * 0.42 + y * 0.35) + 0.15 * math.sin(x * 1.3))
        if dith(x + 1, y, v): canvas[y][x] = lerp(canvas[y][x], MIST, 0.55 + 0.25 * (y - 48) / 15.0)

# 8. Frame: dark edge, violet inner line, brass corners, rounded outer corners.
for i in range(N):
    for (x, y) in ((i, 0), (i, N - 1), (0, i), (N - 1, i)): put(x, y, OUTLINE)
    for (x, y) in ((i, 1), (i, N - 2), (1, i), (N - 2, i)):
        if 1 <= i <= N - 2: put(x, y, lerp(FRAME_IN, BG[1], i / N * 0.6))
for (cxr, cyr, sxn, syn) in ((1, 1, 1, 1), (N - 2, 1, -1, 1), (1, N - 2, 1, -1), (N - 2, N - 2, -1, -1)):
    for k in range(5):
        put(cxr + sxn * k, cyr, BRASS_HI if k == 0 else BRASS)
        put(cxr, cyr + syn * k, BRASS_HI if k == 0 else BRASS)
    put(cxr + sxn * 2, cyr + syn * 2, BRASS)

img = Image.new("RGBA", (N, N))
px = img.load()
for y in range(N):
    for x in range(N):
        px[x, y] = canvas[y][x] + (255,)
for (x, y) in ((0, 0), (N - 1, 0), (0, N - 1), (N - 1, N - 1)):
    px[x, y] = (0, 0, 0, 0)

img.save(f"{OUT}/player_icon_64.png")
img.resize((512, 512), Image.NEAREST).save(f"{OUT}/preview.png")
for s in (128, 256, 512, 1024):
    img.resize((s, s), Image.NEAREST).save(f"{OUT}/player_icon_{s}.png")
img.resize((256, 256), Image.NEAREST).save(f"{OUT}/player_icon.ico",
    sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print("ok")
