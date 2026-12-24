"""Pixel-art icons for the four Crypt seals (Ấn) and the 'Hạt Sáng' light shard.
Output: Assets/Game/Art/Dungeons/Crypt/Seals/*.png (48x48, point-filtered sprites)."""
import math, os, sys
from PIL import Image

OUT = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Game/Art/Dungeons/Crypt/Seals'
os.makedirs(OUT, exist_ok=True)
N = 48
C = (N - 1) / 2

def blank(): return Image.new('RGBA', (N, N), (0, 0, 0, 0))
def put(im, x, y, c):
    if 0 <= x < N and 0 <= y < N: im.putpixel((int(x), int(y)), c)
def shade(c, k): return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (255,)

def medallion(im, base, rim):
    """Round seal disc: dark outline, bright rim with highlight, shaded face."""
    for y in range(N):
        for x in range(N):
            d = math.hypot(x - C, y - C)
            if d <= 21.5:
                if d > 20.0: put(im, x, y, (20, 14, 22, 255))
                elif d > 17.0:
                    k = 1.25 if (x - C) + (y - C) < -6 else (0.75 if (x - C) + (y - C) > 8 else 1.0)
                    put(im, x, y, shade(rim, k))
                elif d > 16.0: put(im, x, y, shade(rim, 0.45))
                else:
                    k = 1.0 - 0.35 * ((x - C) + (y - C) + 32) / 64
                    put(im, x, y, shade(base, 0.75 + k * 0.45))
    # rim rivets at the four compass points
    for a in range(4):
        ang = a * math.pi / 2 + math.pi / 4
        px, py = C + math.cos(ang) * 18.5, C + math.sin(ang) * 18.5
        for dx in (0, 1):
            for dy in (0, 1): put(im, round(px) + dx - 1, round(py) + dy - 1, shade(rim, 1.5))

def glyph(im, mask, color, outline=(20, 14, 22, 255)):
    pts = set(mask)
    for (x, y) in pts:
        for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)):
            if (x+dx, y+dy) not in pts: put(im, x+dx, y+dy, outline)
    for (x, y) in pts:
        k = 1.25 if y < C - 4 else 1.0
        put(im, x, y, shade(color, k))

def rect(x0, y0, x1, y1): return [(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)]

def gate():   # Ấn Cổng: arched gate with a keystone
    m = []
    for y in range(14, 34):
        for x in range(14, 34):
            dy = y - 22
            outer = (x - 23.5) ** 2 / 100 + (dy) ** 2 / 81 <= 1 if y < 22 else 14 <= x <= 33
            inner = (x - 23.5) ** 2 / 30 + (y - 23) ** 2 / 40 <= 1 if y < 23 else 19 <= x <= 28
            if outer and not inner and y <= 33: m.append((x, y))
    m += rect(12, 32, 35, 34)
    m += rect(22, 11, 25, 15)
    return m

def shadow():  # Ấn Bóng: crescent moon with an eye
    m = []
    for y in range(N):
        for x in range(N):
            if math.hypot(x - 23, y - 23) <= 11 and math.hypot(x - 28, y - 20) > 9: m.append((x, y))
    eye = [(x, y) for x in range(25, 36) for y in range(26, 32) if ((x - 30.5) / 5.5) ** 2 + ((y - 28.5) / 2.8) ** 2 <= 1]
    return m, eye

def curse():   # Ấn Nguyền: horned skull rune
    m = [(x, y) for x in range(N) for y in range(N) if ((x - 23.5) / 8.5) ** 2 + ((y - 22) / 8) ** 2 <= 1]
    m += rect(18, 28, 29, 32)
    holes = [(x, y) for x in range(N) for y in range(N)
             if math.hypot(x - 20, y - 22) <= 2.2 or math.hypot(x - 27, y - 22) <= 2.2] + [(23, 26), (24, 26), (23, 27), (24, 27)]
    holes += [(20, 31), (23, 31), (26, 31)]
    m = [p for p in m if p not in set(holes)]
    for i in range(6):  # horns
        m += [(15 - i // 2, 17 - i), (16 - i // 2, 17 - i), (32 + i // 2, 17 - i), (31 + i // 2, 17 - i)]
    return m

def shrine():  # Ấn Điện: shrine roof with an altar flame
    m = []
    for i in range(12):
        m += [(23 - i + j, 13 + i // 2) for j in range(2 * i + 2) if i % 2 == 0 or j in (0, 2 * i + 1)]
    m += rect(11, 19, 36, 20)
    m += rect(14, 21, 16, 33) + rect(31, 21, 33, 33)
    m += rect(12, 33, 35, 35)
    flame = [(x, y) for x in range(N) for y in range(N) if ((x - 23.5) / 3.6) ** 2 + ((y - 28) / 5) ** 2 <= 1 and y >= 23 - (abs(x - 23.5) < 1.5) * 2]
    return m, flame

def save(im, name):
    big = im.resize((N * 4, N * 4), Image.NEAREST)
    im.save(os.path.join(OUT, name + '.png'))
    return big

previews = []
im = blank(); medallion(im, (120, 86, 40), (222, 176, 82)); glyph(im, gate(), (255, 226, 140)); previews.append(save(im, 'seal_gate'))
im = blank(); medallion(im, (58, 36, 92), (160, 120, 220)); moon, eye = shadow(); glyph(im, moon, (214, 196, 255)); glyph(im, eye, (255, 236, 250))
for (x, y) in [(x, y) for x in range(29, 33) for y in range(27, 31) if math.hypot(x - 30.5, y - 28.5) <= 1.8]: put(im, x, y, (190, 40, 120, 255))
put(im, 30, 28, (255, 255, 255, 255)); previews.append(save(im, 'seal_shadow'))
im = blank(); medallion(im, (30, 74, 44), (110, 200, 110)); glyph(im, curse(), (196, 255, 170)); previews.append(save(im, 'seal_curse'))
im = blank(); medallion(im, (96, 28, 30), (230, 110, 80)); roof, flame = shrine(); glyph(im, roof, (255, 214, 160)); glyph(im, flame, (120, 220, 255)); previews.append(save(im, 'seal_shrine'))

# Hạt Sáng: glowing cyan light shard (crystal with soft halo).
im = blank()
for y in range(N):
    for x in range(N):
        d = math.hypot(x - C, y - C)
        if d < 22:
            a = int(max(0, 1 - d / 22) ** 2 * 150)
            if a > 0: put(im, x, y, (120, 230, 255, a))
crystal = [(x, y) for x in range(N) for y in range(N) if abs(x - 23.5) / 7 + abs(y - 23.5) / 13 <= 1]
glyph(im, crystal, (90, 210, 255))
for (x, y) in crystal:
    if x < 23.5 and abs(x - 23.5) / 7 + abs(y - 23.5) / 13 <= 0.55: put(im, x, y, (230, 252, 255, 255))
for (x, y) in [(23, 6), (24, 6), (23, 41), (24, 41), (8, 23), (8, 24), (39, 23), (39, 24)]: put(im, x, y, (255, 255, 255, 220))
previews.append(save(im, 'light_shard'))

sheet = Image.new('RGBA', (N * 4 * len(previews) + 8 * (len(previews) - 1), N * 4), (40, 36, 52, 255))
for i, p in enumerate(previews): sheet.alpha_composite(p, (i * (N * 4 + 8), 0))
sheet.save(os.path.join(os.path.dirname(__file__), 'preview.png'))
print('ok')
