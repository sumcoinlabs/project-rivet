#!/usr/bin/env python3
"""High-DPI original Flap N Charge art. No trademarks."""
from __future__ import annotations

import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Rivet", "Resources", "RivetArt")
FONT_BOLD = "/usr/share/fonts/truetype/macos/Inter-Bold.ttf"
FONT_REG = "/usr/share/fonts/truetype/macos/Inter-Regular.ttf"
S = 3  # supersample


def font(size, bold=True):
    return ImageFont.truetype(FONT_BOLD if bold else FONT_REG, size)


def canvas(w, h):
    return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))


def save(img, w, h, name):
    out = img.resize((w, h), Image.Resampling.LANCZOS)
    out.save(os.path.join(ROOT, name), "PNG")
    print("wrote", name, out.size)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def poly(draw, pts, fill):
    draw.polygon([(x * S, y * S) for x, y in pts], fill=fill)


def rrect(draw, box, r, fill, outline=None, width=1):
    x0, y0, x1, y1 = [v * S for v in box]
    draw.rounded_rectangle([x0, y0, x1, y1], radius=r * S, fill=fill, outline=outline, width=max(1, width * S))


def ellipse(draw, box, fill, outline=None, width=1):
    x0, y0, x1, y1 = [v * S for v in box]
    draw.ellipse([x0, y0, x1, y1], fill=fill, outline=outline, width=max(1, int(width * S)))


def vshade(img, mask_pts, top, bot):
    overlay = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    ys = [p[1] for p in mask_pts]
    y0, y1 = min(ys) * S, max(ys) * S
    steps = 64
    for i in range(steps):
        t = i / (steps - 1)
        ya = y0 + (y1 - y0) * i / steps
        yb = y0 + (y1 - y0) * (i + 1) / steps + 1
        d.rectangle([0, ya, img.size[0], yb], fill=lerp(top, bot, t))
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon([(x * S, y * S) for x, y in mask_pts], fill=255)
    overlay.putalpha(mask)
    return Image.alpha_composite(img, overlay)


def glow(img, color, radius=16, alpha=90):
    overlay = Image.new("RGBA", img.size, (0, 0, 0, 0))
    tint = Image.new("RGBA", img.size, color + (alpha,))
    overlay.paste(tint, mask=img.split()[-1])
    overlay = overlay.filter(ImageFilter.GaussianBlur(radius))
    return Image.alpha_composite(overlay, img)


def draw_wheel(w=320):
    img = canvas(w, w)
    d = ImageDraw.Draw(img)
    c = w / 2
    r = w * 0.46
    ellipse(d, [c - r, c - r, c + r, c + r], (14, 16, 20, 255))
    ellipse(d, [c - r * 0.86, c - r * 0.86, c + r * 0.86, c + r * 0.86], (36, 40, 48, 255))
    # caliper
    rrect(d, [c + r * 0.18, c - r * 0.22, c + r * 0.52, c + r * 0.22], 6, (196, 28, 42, 255))
    ellipse(d, [c - r * 0.70, c - r * 0.70, c + r * 0.70, c + r * 0.70], (168, 174, 184, 255))
    ellipse(d, [c - r * 0.58, c - r * 0.58, c + r * 0.58, c + r * 0.58], (78, 84, 96, 255))
    for i in range(7):
        a = i * math.tau / 7 - math.pi / 2
        x = c + math.cos(a) * r * 0.38
        y = c + math.sin(a) * r * 0.38
        d.line([(c * S, c * S), (x * S, y * S)], fill=(214, 220, 228, 255), width=max(3, int(r * 0.07 * S)))
        ellipse(d, [x - r * 0.07, y - r * 0.07, x + r * 0.07, y + r * 0.07], (230, 234, 240, 255))
    ellipse(d, [c - r * 0.16, c - r * 0.16, c + r * 0.16, c + r * 0.16], (236, 240, 244, 255))
    ellipse(d, [c - r * 0.07, c - r * 0.07, c + r * 0.07, c + r * 0.07], (60, 66, 76, 255))
    d.arc([ (c - r * 0.92) * S, (c - r * 0.92) * S, (c + r * 0.92) * S, (c + r * 0.92) * S],
          200, 340, fill=(90, 96, 108, 255), width=max(3, int(r * 0.06 * S)))
    save(img, w, w, "car_wheel.png")


def car_palette(kind):
    if kind == "gull":
        return {
            "body": (214, 220, 226), "hi": (246, 248, 250), "mid": (168, 176, 186),
            "dark": (78, 86, 98), "glass": (18, 42, 62, 230), "led": (90, 230, 255),
            "tail": (255, 46, 52),
        }
    if kind == "aero":
        return {
            "body": (176, 22, 34), "hi": (232, 64, 72), "mid": (128, 14, 24),
            "dark": (62, 8, 14), "glass": (12, 20, 32, 235), "led": (255, 210, 210),
            "tail": (255, 40, 48),
        }
    return {
        "body": (176, 180, 184), "hi": (228, 232, 236), "mid": (132, 136, 142),
        "dark": (70, 74, 80), "glass": (16, 24, 32, 235), "led": (80, 220, 255),
        "tail": (255, 48, 52),
    }


def body_points(kind):
    if kind == "gull":
        return [
            (70, 430), (110, 360), (210, 318), (340, 292), (470, 214),
            (980, 206), (1180, 248), (1360, 318), (1490, 372), (1520, 430),
            (1520, 500), (70, 500),
        ]
    if kind == "aero":
        return [
            (50, 438), (90, 372), (230, 332), (400, 300), (560, 228),
            (900, 214), (1120, 268), (1360, 338), (1530, 392), (1550, 438),
            (1550, 500), (50, 500),
        ]
    return [
        (60, 428), (100, 348), (220, 300), (360, 268), (500, 188),
        (980, 184), (1120, 250), (1280, 292), (1540, 318), (1560, 428),
        (1560, 508), (60, 508),
    ]


def glass_points(kind):
    if kind == "gull":
        return [(500, 228), (960, 222), (1140, 292), (470, 300)]
    if kind == "aero":
        return [(580, 242), (900, 228), (1080, 292), (520, 308)]
    return [(530, 206), (960, 202), (1080, 278), (500, 286)]


def draw_car(kind):
    w, h = 1600, 800
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    pal = car_palette(kind)
    hull = body_points(kind)
    # shadow
    ellipse(d, [160, 620, 1460, 730], (6, 8, 12, 110))
    img = vshade(img, hull, pal["hi"] + (255,), pal["dark"] + (255,))
    d = ImageDraw.Draw(img)
    # lower cladding
    poly(d, [(80, 470), (1520, 470), (1520, 508), (80, 508)], pal["dark"] + (255,))
    # specular roof/hood band
    spec = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(spec)
    sd.polygon([(x * S, y * S) for x, y in hull], fill=pal["hi"] + (70,))
    spec = spec.filter(ImageFilter.GaussianBlur(22))
    img = Image.alpha_composite(img, spec)
    d = ImageDraw.Draw(img)
    # glass
    gp = glass_points(kind)
    poly(d, gp, pal["glass"])
    # glass reflection
    poly(d, [(gp[0][0] + 18, gp[0][1] + 10), (gp[0][0] + 160, gp[0][1] + 8),
             (gp[0][0] + 110, gp[3][1] - 12), (gp[0][0] + 8, gp[3][1] - 10)],
         (190, 220, 240, 55))
    # belt highlight
    d.line([(120 * S, 392 * S), (1480 * S, 392 * S)], fill=pal["hi"] + (160,), width=3 * S)
    # wheel arches (cut dark)
    for wx in (390, 1210):
        ellipse(d, [wx - 118, 430, wx + 118, 640], (10, 12, 16, 255))
        ellipse(d, [wx - 108, 442, wx + 108, 628], (18, 20, 26, 255))
    # LED strips
    rrect(d, [78, 400, 210, 438], 8, pal["led"] + (255,))
    rrect(d, [86, 408, 202, 430], 6, (230, 250, 255, 255))
    rrect(d, [1390, 400, 1518, 440], 8, (90, 10, 14, 255))
    rrect(d, [1398, 408, 1510, 432], 6, pal["tail"] + (255,))
    # charge port
    ellipse(d, [1328, 368, 1360, 400], (36, 40, 48, 255), outline=pal["led"] + (255,), width=2)
    # original geometric badge
    ellipse(d, [760, 400, 804, 444], pal["led"] + (255,))
    ellipse(d, [772, 412, 792, 432], (255, 255, 255, 230))
    img = glow(img, pal["led"], radius=10, alpha=36)
    save(img, w, h, f"car_{kind}_body.png")


def draw_door(kind):
    w, h = 720, 360
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    pal = car_palette(kind)
    panel = [(24, 48), (690, 28), (704, 300), (36, 328)]
    img = vshade(img, panel, pal["hi"] + (255,), pal["mid"] + (255,))
    d = ImageDraw.Draw(img)
    poly(d, [(90, 70), (640, 56), (648, 168), (98, 184)], pal["glass"])
    poly(d, [(110, 78), (250, 72), (210, 168), (104, 174)], (200, 226, 240, 50))
    d.line([(40 * S, 318 * S), (700 * S, 292 * S)], fill=pal["dark"] + (255,), width=5 * S)
    for hx in (110, 350, 590):
        rrect(d, [hx - 20, 10, hx + 20, 52], 10, (58, 62, 70, 255))
        ellipse(d, [hx - 9, 20, hx + 9, 38], (196, 202, 210, 255))
    save(img, w, h, f"car_{kind}_door.png")


def draw_hypercharger():
    w, h = 900, 1280
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    # plaza pad
    rrect(d, [70, 1120, 830, 1240], 22, (28, 32, 40, 255))
    rrect(d, [110, 1090, 790, 1140], 12, (52, 58, 70, 255))
    # architectural arch
    rrect(d, [150, 70, 750, 1120], 48, (244, 246, 248, 255))
    rrect(d, [150, 70, 750, 280], 48, (227, 25, 55, 255))
    d.rectangle([150 * S, 220 * S, 750 * S, 280 * S], fill=(227, 25, 55, 255))
    d.rectangle([150 * S, 280 * S, 198 * S, 1120 * S], fill=(227, 25, 55, 255))
    d.rectangle([702 * S, 280 * S, 750 * S, 1120 * S], fill=(227, 25, 55, 255))
    # LED status strip
    rrect(d, [220, 300, 680, 332], 10, (0, 212, 255, 255))
    rrect(d, [240, 308, 660, 324], 6, (180, 245, 255, 255))
    # screen
    rrect(d, [250, 370, 650, 680], 22, (11, 14, 20, 255))
    rrect(d, [270, 390, 630, 660], 16, (8, 18, 28, 255))
    bolt = [(470, 420), (390, 530), (448, 530), (418, 640), (530, 500), (468, 500)]
    poly(d, bolt, (0, 212, 255, 255))
    for i, col in enumerate([(0, 212, 255), (248, 250, 252), (227, 25, 55)]):
        ellipse(d, [300 + i * 90, 720, 348 + i * 90, 768], col + (255,))
    # dock
    rrect(d, [280, 820, 620, 1040], 18, (27, 34, 48, 255))
    rrect(d, [340, 870, 560, 990], 14, (11, 14, 20, 255))
    d.arc([520 * S, 900 * S, 860 * S, 1220 * S], 200, 20, fill=(22, 26, 32, 255), width=22 * S)
    rrect(d, [760, 1040, 870, 1140], 12, (18, 22, 28, 255))
    d.text((230 * S, 118 * S), "HYPERCHARGER", font=font(52 * S), fill=(248, 250, 252, 255))
    d.text((292 * S, 188 * S), "FAST CHARGE", font=font(36 * S), fill=(255, 220, 224, 255))
    img = glow(img, (0, 212, 255), radius=16, alpha=55)
    save(img, w, h, "hypercharger.png")


def draw_platform():
    w, h = 1400, 200
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    rrect(d, [8, 36, w - 8, h - 10], 16, (27, 34, 48, 255))
    rrect(d, [8, 18, w - 8, 78], 14, (45, 55, 72, 255))
    d.rectangle([24 * S, 30 * S, (w - 24) * S, 48 * S], fill=(0, 212, 255, 180))
    for x in range(70, w - 40, 100):
        ellipse(d, [x, 118, x + 16, 134], (148, 163, 184, 255))
    save(img, w, h, "platform.png")


def draw_backdrop(name):
    w, h = 1920, 1080
    img = Image.new("RGB", (w, h), (11, 14, 20))
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / (h - 1)
        if t < 0.55:
            c = lerp((18, 16, 28), (42, 28, 36), t / 0.55)
        else:
            c = lerp((42, 28, 36), (11, 14, 20), (t - 0.55) / 0.45)
        d.line([(0, y), (w, y)], fill=c)
    # dusk glow
    glow_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow_layer)
    gd.ellipse([1180, 80, 1680, 420], fill=(227, 25, 55, 40))
    gd.ellipse([200, 140, 620, 420], fill=(0, 212, 255, 28))
    img = Image.alpha_composite(img.convert("RGBA"), glow_layer).convert("RGB")
    d = ImageDraw.Draw(img)
    # skyline
    rng = 19
    x = 0
    while x < w:
        bw = 64 + (rng * 17) % 96
        bh = 160 + (rng * 31) % 260
        d.rectangle([x, 640 - bh, x + bw, 700], fill=(16, 20, 30))
        for wy in range(660 - bh, 680, 26):
            for wx in range(x + 10, x + bw - 10, 20):
                if (wx + wy + rng) % 3:
                    d.rectangle([wx, wy, wx + 9, wy + 12], fill=(0, 180, 210) if rng % 2 else (227, 80, 90))
        x += bw + 10
        rng = (rng * 41 + 13) % 997
    # charging canopy silhouettes
    for cx in (280, 760, 1280, 1680):
        d.rectangle([cx, 560, cx + 18, 700], fill=(22, 26, 34))
        d.polygon([(cx - 70, 560), (cx + 90, 560), (cx + 70, 530), (cx - 50, 530)], fill=(32, 38, 50))
        d.rectangle([cx - 40, 548, cx + 60, 556], fill=(0, 212, 255))
    # parking deck
    d.rectangle([0, 700, w, h], fill=(18, 22, 30))
    for i in range(16):
        y = 720 + i * 22
        d.line([(0, y), (w, y)], fill=(27, 34, 48))
    for i in range(20):
        x = i * 96
        d.line([(x, 700), (960 + (x - 960) * 1.55, h)], fill=(24, 30, 42))
    # stall lights
    for x in range(80, w, 220):
        d.ellipse([x, 688, x + 18, 706], fill=(0, 212, 255))
    img.save(os.path.join(ROOT, name), "PNG")
    print("wrote", name, img.size)


def aliases():
    mapping = {
        "wingo_car.png": "car_gull_body.png",
        "wing_panel.png": "car_gull_door.png",
        "charger.png": "hypercharger.png",
        "garage_backdrop.png": "backdrop_plaza.png",
        "backdrop_city.png": "backdrop_plaza.png",
        "backdrop_parking.png": "backdrop_plaza.png",
        "backdrop_tunnel.png": "backdrop_plaza.png",
        "backdrop_night.png": "backdrop_plaza.png",
    }
    for dest, src in mapping.items():
        Image.open(os.path.join(ROOT, src)).save(os.path.join(ROOT, dest), "PNG")
        print("alias", dest)


def main():
    os.makedirs(ROOT, exist_ok=True)
    draw_wheel()
    for kind in ("gull", "aero", "apex"):
        draw_car(kind)
        draw_door(kind)
    draw_hypercharger()
    draw_platform()
    draw_backdrop("backdrop_plaza.png")
    aliases()


if __name__ == "__main__":
    main()
