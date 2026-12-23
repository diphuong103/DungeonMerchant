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
hx, hy = 29, 31
for y in range(N):
    for x in range(N):
        d = math.hypot(x - hx, y - hy)
        if d < 15 and dith(x, y, (1 - d / 15) * 0.55):
            canvas[y][x] = lerp(canvas[y][x], BG[-1], 0.7)

# 3. Rune seal circle (clean rings + radial ticks + faint aura).
sx, sy = 32, 34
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

# 5. Character (native pixels recovered from the in-game slash frame).
spr = Image.open("native.png").convert("RGBA")
sp = spr.load()
bx0, by0, bx1, by1 = spr.getbbox()
dx, dy = 5 - bx0 + 0, 57 - by1 + 1     # left at x=5, feet at y=57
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
        if a and g > 150 and g > r + 40: teal_px.add((x + dx, y + dy))
EYE = [(27 + dx, 41 + dy), (28 + dx, 41 + dy)]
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
    if r > 90 and r > b + 10 and (x, y) not in teal_px:  # face in the hood's shadow
        c = lerp(c, (70, 52, 84), 0.5)
    # violet back-light on the upper-left edges
    if (x - 1, y) not in solid or (x, y - 1) not in solid:
        if (x, y) not in teal_px: c = lerp(c, RIM, 0.45)
    put(x, y, c)
# glowing eye under the hood
put(*EYE[0], TEAL); put(*EYE[1], TEAL_HI)

# 6. Sparks and embers.
for (x, y, c) in [(56, 22, TEAL_HI), (58, 27, TEAL), (53, 18, TEAL), (60, 34, TEAL_HI), (49, 44, TEAL),
                  (57, 47, TEAL_HI), (44, 58, TEAL), (12, 16, RUNE_HI), (8, 26, RUNE), (16, 9, RUNE),
                  (44, 10, RUNE_HI), (39, 14, RUNE), (6, 40, RUNE_HI), (24, 12, RUNE)]:
    if (x, y) not in solid: put(x, y, c)
for (x, y) in [(56, 22), (60, 34), (12, 16), (44, 10)]:  # tiny cross flares
    for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        if (x + ox, y + oy) not in solid: put(x + ox, y + oy, lerp(canvas[y + oy][x + ox], canvas[y][x], 0.5))

# 7. Front mist over the feet.
for y in range(56, N):
    for x in range(N):
        if dith(x + 1, y, (y - 55) / 9.0 * 0.6): canvas[y][x] = lerp(canvas[y][x], MIST, 0.5)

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
for s in (128, 256, 512, 1024):
    img.resize((s, s), Image.NEAREST).save(f"{OUT}/player_icon_{s}.png")
img.resize((256, 256), Image.NEAREST).save(f"{OUT}/player_icon.ico",
    sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
print("ok")
