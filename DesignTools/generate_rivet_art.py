#!/usr/bin/env python3
"""Generate original high-resolution Flap N Charge sprites. No trademarks."""
from __future__ import annotations

import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Rivet", "Resources", "RivetArt")
FONT_BOLD = "/usr/share/fonts/truetype/macos/Inter-Bold.ttf"
FONT_REG = "/usr/share/fonts/truetype/macos/Inter-Regular.ttf"
SCALE = 4


def font(size, bold=True):
    path = FONT_BOLD if bold else FONT_REG
    return ImageFont.truetype(path, size)


def new_canvas(w, h):
    return Image.new("RGBA", (w * SCALE, h * SCALE), (0, 0, 0, 0))


def finish(img, w, h, name):
    out = img.resize((w, h), Image.Resampling.LANCZOS)
    path = os.path.join(ROOT, name)
    out.save(path, "PNG")
    print("wrote", name, out.size)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def vgrad(draw, box, c0, c1, steps=48):
    x0, y0, x1, y1 = box
    h = max(1, y1 - y0)
    for i in range(steps):
        t = i / max(1, steps - 1)
        y_a = y0 + int(h * i / steps)
        y_b = y0 + int(h * (i + 1) / steps) + 1
        draw.rectangle([x0, y_a, x1, y_b], fill=lerp(c0, c1, t))


def ellipse(draw, box, fill, outline=None, width=1):
    draw.ellipse(box, fill=fill, outline=outline, width=width)


def rounded(draw, box, r, fill, outline=None, width=1):
    draw.rounded_rectangle(box, radius=r, fill=fill, outline=outline, width=width)


def glow(base, color, radius=18, alpha=140):
    overlay = Image.new("RGBA", base.size, (0, 0, 0, 0))
    mask = base.split()[-1]
    tint = Image.new("RGBA", base.size, color + (alpha,))
    overlay.paste(tint, mask=mask)
    overlay = overlay.filter(ImageFilter.GaussianBlur(radius))
    return Image.alpha_composite(overlay, base)


def draw_wheel(img, cx, cy, r):
    d = ImageDraw.Draw(img)
    s = SCALE
    cx, cy, r = cx * s, cy * s, r * s
    ellipse(d, [cx - r, cy - r, cx + r, cy + r], (18, 20, 24, 255))
    ellipse(d, [cx - r * 0.78, cy - r * 0.78, cx + r * 0.78, cy + r * 0.78], (42, 46, 54, 255))
    ellipse(d, [cx - r * 0.62, cy - r * 0.62, cx + r * 0.62, cy + r * 0.62], (168, 176, 188, 255))
    ellipse(d, [cx - r * 0.50, cy - r * 0.50, cx + r * 0.50, cy + r * 0.50], (92, 98, 110, 255))
    for i in range(5):
        a = i * math.tau / 5 - math.pi / 2
        x = cx + math.cos(a) * r * 0.34
        y = cy + math.sin(a) * r * 0.34
        ellipse(d, [x - r * 0.10, y - r * 0.10, x + r * 0.10, y + r * 0.10], (210, 216, 224, 255))
        d.line([(cx, cy), (x, y)], fill=(200, 206, 214, 255), width=max(2, int(r * 0.08)))
    ellipse(d, [cx - r * 0.16, cy - r * 0.16, cx + r * 0.16, cy + r * 0.16], (230, 234, 240, 255))
    ellipse(d, [cx - r * 0.07, cy - r * 0.07, cx + r * 0.07, cy + r * 0.07], (70, 76, 86, 255))
    # tire highlight
    d.arc([cx - r * 0.92, cy - r * 0.92, cx + r * 0.92, cy + r * 0.92], 200, 340, fill=(70, 74, 82, 255), width=max(2, int(r * 0.08)))


def draw_car_body(kind):
    """Side-view original EV. kind: gull | aero | apex"""
    w, h = 1400, 620
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE

    if kind == "gull":
        body = (198, 206, 214)
        body_dark = (92, 102, 114)
        body_hi = (236, 240, 244)
        glass = (28, 58, 82, 210)
        accent = (40, 190, 210)
        roof_y = 168
        belt = 292
        nose = 90
        tail = 1280
        hood = 250
    elif kind == "aero":
        body = (168, 28, 36)
        body_dark = (78, 10, 16)
        body_hi = (232, 72, 78)
        glass = (18, 28, 42, 220)
        accent = (255, 80, 70)
        roof_y = 188
        belt = 300
        nose = 70
        tail = 1300
        hood = 280
    else:
        body = (168, 172, 176)
        body_dark = (78, 82, 88)
        body_hi = (220, 224, 228)
        glass = (22, 32, 40, 220)
        accent = (90, 210, 255)
        roof_y = 150
        belt = 286
        nose = 80
        tail = 1310
        hood = 240

    # shadow
    ellipse(d, [140 * s, 500 * s, 1260 * s, 575 * s], (8, 10, 16, 90))

    # lower rocker
    rocker = [
        (nose * s, 390 * s),
        (tail * s, 390 * s),
        ((tail - 30) * s, 455 * s),
        ((nose + 40) * s, 455 * s),
    ]
    d.polygon(rocker, fill=body_dark + (255,))

    # main body silhouette
    if kind == "apex":
        hull = [
            (nose * s, 340 * s),
            ((nose + 80) * s, 250 * s),
            (hood * s, 210 * s),
            (430 * s, roof_y * s),
            (980 * s, roof_y * s),
            (1180 * s, 210 * s),
            (tail * s, 280 * s),
            (tail * s, 400 * s),
            (nose * s, 400 * s),
        ]
    elif kind == "aero":
        hull = [
            (nose * s, 350 * s),
            ((nose + 70) * s, 300 * s),
            (hood * s, 268 * s),
            (520 * s, roof_y * s),
            (860 * s, (roof_y + 8) * s),
            (1120 * s, 250 * s),
            (tail * s, 310 * s),
            ((tail - 10) * s, 400 * s),
            (nose * s, 400 * s),
        ]
    else:
        hull = [
            (nose * s, 345 * s),
            ((nose + 60) * s, 292 * s),
            (hood * s, 255 * s),
            (470 * s, roof_y * s),
            (980 * s, roof_y * s),
            (1160 * s, 230 * s),
            (tail * s, 300 * s),
            (tail * s, 400 * s),
            (nose * s, 400 * s),
        ]
    d.polygon(hull, fill=body + (255,))

    # metallic sheen band
    sheen = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheen)
    sd.polygon(hull, fill=body_hi + (70,))
    sheen = sheen.filter(ImageFilter.GaussianBlur(18))
    img = Image.alpha_composite(img, sheen)
    d = ImageDraw.Draw(img)

    # beltline highlight
    d.line([(nose + 20) * s, belt * s, (tail - 20) * s, belt * s], fill=body_hi + (180,), width=3 * s)

    # greenhouse glass
    if kind == "apex":
        glass_poly = [
            (470 * s, (roof_y + 18) * s),
            (960 * s, (roof_y + 18) * s),
            (1080 * s, 250 * s),
            (430 * s, 250 * s),
        ]
    elif kind == "aero":
        glass_poly = [
            (500 * s, (roof_y + 16) * s),
            (860 * s, (roof_y + 20) * s),
            (1040 * s, 268 * s),
            (430 * s, 268 * s),
        ]
    else:
        glass_poly = [
            (490 * s, (roof_y + 16) * s),
            (970 * s, (roof_y + 16) * s),
            (1080 * s, 248 * s),
            (430 * s, 248 * s),
        ]
    d.polygon(glass_poly, fill=glass)
    # glass reflection
    d.polygon(
        [
            (glass_poly[0][0] + 20 * s, glass_poly[0][1] + 8 * s),
            (glass_poly[0][0] + 180 * s, glass_poly[0][1] + 8 * s),
            (glass_poly[0][0] + 120 * s, glass_poly[3][1] - 10 * s),
            (glass_poly[0][0] + 10 * s, glass_poly[3][1] - 10 * s),
        ],
        fill=(180, 220, 240, 50),
    )

    # door shut lines (doors themselves are separate sprites)
    d.line([(560 * s, (roof_y + 20) * s), (560 * s, 392 * s)], fill=body_dark + (200,), width=2 * s)
    d.line([(860 * s, (roof_y + 20) * s), (860 * s, 392 * s)], fill=body_dark + (200,), width=2 * s)
    d.arc([548 * s, 330 * s, 572 * s, 354 * s], 200, 340, fill=(30, 32, 36, 255), width=2 * s)

    # headlights / DRL
    rounded(d, [(nose + 8) * s, 318 * s, (nose + 92) * s, 352 * s], 8 * s, (230, 245, 255, 255))
    rounded(d, [(nose + 16) * s, 324 * s, (nose + 84) * s, 346 * s], 6 * s, (120, 220, 255, 255))
    # tail lights
    rounded(d, [(tail - 96) * s, 318 * s, (tail - 12) * s, 354 * s], 8 * s, (90, 8, 12, 255))
    rounded(d, [(tail - 88) * s, 324 * s, (tail - 20) * s, 348 * s], 6 * s, (255, 48, 48, 255))

    # charge port
    ellipse(d, [(tail - 150) * s, 300 * s, (tail - 122) * s, 328 * s], (40, 44, 50, 255), outline=accent + (255,), width=2 * s)

    # wheel arches
    for wx in (340, 1040):
        ellipse(d, [(wx - 92) * s, 330 * s, (wx + 92) * s, 500 * s], (12, 14, 18, 255))

    draw_wheel(img, 340, 430, 78)
    draw_wheel(img, 1040, 430, 78)
    d = ImageDraw.Draw(img)

    # lower intake
    rounded(d, [(nose + 110) * s, 368 * s, (nose + 250) * s, 392 * s], 6 * s, (20, 22, 26, 255))

    # subtle original badge — geometric rivet, not a trademark
    ellipse(d, [680 * s, 318 * s, 716 * s, 354 * s], accent + (255,))
    ellipse(d, [690 * s, 328 * s, 706 * s, 344 * s], (255, 255, 255, 220))

    img = glow(img, accent, radius=10, alpha=40)
    finish(img, w, h, f"car_{kind}_body.png")


def draw_door(kind):
    w, h = 520, 280
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    if kind == "gull":
        fill = (198, 206, 214, 255)
        dark = (92, 102, 114, 255)
        glass = (28, 58, 82, 220)
        hi = (236, 240, 244, 255)
    elif kind == "aero":
        fill = (168, 28, 36, 255)
        dark = (78, 10, 16, 255)
        glass = (18, 28, 42, 230)
        hi = (232, 72, 78, 255)
    else:
        fill = (168, 172, 176, 255)
        dark = (78, 82, 88, 255)
        glass = (22, 32, 40, 230)
        hi = (220, 224, 228, 255)

    panel = [(20 * s, 40 * s), (490 * s, 28 * s), (500 * s, 230 * s), (30 * s, 248 * s)]
    d.polygon(panel, fill=fill)
    d.line([(40 * s, 70 * s), (470 * s, 58 * s)], fill=hi, width=3 * s)
    d.polygon([(70 * s, 58 * s), (450 * s, 50 * s), (455 * s, 130 * s), (78 * s, 140 * s)], fill=glass)
    d.polygon([(90 * s, 64 * s), (200 * s, 60 * s), (170 * s, 128 * s), (86 * s, 132 * s)], fill=(190, 220, 240, 45))
    d.line([(30 * s, 248 * s), (500 * s, 230 * s)], fill=dark, width=4 * s)
    # hinge barrels at top (falcon / gullwing)
    for hx in (80, 250, 420):
        rounded(d, [(hx - 16) * s, 8 * s, (hx + 16) * s, 42 * s], 8 * s, (60, 64, 72, 255))
        ellipse(d, [(hx - 8) * s, 16 * s, (hx + 8) * s, 32 * s], (180, 186, 194, 255))
    finish(img, w, h, f"car_{kind}_door.png")


def draw_wheel_sprite():
    w = h = 256
    img = new_canvas(w, h)
    draw_wheel(img, 128, 128, 110)
    finish(img, w, h, "car_wheel.png")


def draw_hypercharger():
    w, h = 720, 1100
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    # pedestal
    rounded(d, [80 * s, 980 * s, 640 * s, 1070 * s], 18 * s, (40, 42, 48, 255))
    rounded(d, [110 * s, 960 * s, 610 * s, 1000 * s], 10 * s, (70, 74, 82, 255))
    # cabinet
    rounded(d, [150 * s, 80 * s, 570 * s, 980 * s], 36 * s, (236, 236, 238, 255))
    rounded(d, [150 * s, 80 * s, 570 * s, 250 * s], 36 * s, (196, 28, 36, 255))
    d.rectangle([150 * s, 200 * s, 570 * s, 250 * s], fill=(196, 28, 36, 255))
    # red side stripe
    d.rectangle([150 * s, 250 * s, 188 * s, 980 * s], fill=(196, 28, 36, 255))
    d.rectangle([532 * s, 250 * s, 570 * s, 980 * s], fill=(196, 28, 36, 255))
    # screen
    rounded(d, [220 * s, 300 * s, 500 * s, 560 * s], 18 * s, (16, 20, 28, 255))
    rounded(d, [236 * s, 316 * s, 484 * s, 544 * s], 12 * s, (10, 28, 36, 255))
    # lightning bolt original
    bolt = [
        (370 * s, 340 * s),
        (310 * s, 430 * s),
        (352 * s, 430 * s),
        (330 * s, 520 * s),
        (410 * s, 410 * s),
        (366 * s, 410 * s),
    ]
    d.polygon(bolt, fill=(80, 255, 190, 255))
    # LEDs
    for i, col in enumerate([(40, 220, 90), (255, 196, 40), (255, 64, 64)]):
        ellipse(d, [(250 + i * 70) * s, 590 * s, (286 + i * 70) * s, 626 * s], col + (255,))
    # cable dock
    rounded(d, [250 * s, 680 * s, 470 * s, 860 * s], 16 * s, (48, 52, 60, 255))
    rounded(d, [300 * s, 720 * s, 420 * s, 820 * s], 12 * s, (24, 26, 30, 255))
    # cable
    d.arc([430 * s, 760 * s, 680 * s, 1040 * s], 200, 20, fill=(28, 30, 34, 255), width=18 * s)
    rounded(d, [600 * s, 900 * s, 690 * s, 980 * s], 10 * s, (30, 32, 36, 255))
    # labels — original names only
    d.text((210 * s, 118 * s), "HYPERCHARGER", font=font(42 * s), fill=(255, 255, 255, 255))
    d.text((248 * s, 175 * s), "FAST CHARGE", font=font(32 * s), fill=(255, 220, 220, 255))
    d.text((268 * s, 880 * s), "DOCK", font=font(28 * s), fill=(200, 206, 214, 255))
    img = glow(img, (80, 255, 190), radius=14, alpha=50)
    finish(img, w, h, "hypercharger.png")


def draw_platform():
    w, h = 1200, 180
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [8 * s, 28 * s, (w - 8) * s, (h - 12) * s], 16 * s, (46, 54, 68, 255))
    rounded(d, [8 * s, 18 * s, (w - 8) * s, 70 * s], 14 * s, (92, 108, 128, 255))
    d.rectangle([20 * s, 28 * s, (w - 20) * s, 48 * s], fill=(160, 210, 230, 255))
    for x in range(60, w - 40, 90):
        ellipse(d, [x * s, 100 * s, (x + 16) * s, 116 * s], (180, 190, 204, 255))
    finish(img, w, h, "platform.png")


def draw_conveyor():
    w, h = 1200, 180
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [8 * s, 28 * s, (w - 8) * s, (h - 12) * s], 16 * s, (36, 40, 48, 255))
    rounded(d, [8 * s, 18 * s, (w - 8) * s, 78 * s], 12 * s, (28, 30, 34, 255))
    for x in range(24, w - 20, 48):
        d.polygon(
            [(x * s, 48 * s), ((x + 22) * s, 28 * s), ((x + 34) * s, 28 * s), ((x + 12) * s, 48 * s),
             ((x + 34) * s, 68 * s), ((x + 22) * s, 68 * s)],
            fill=(255, 176, 48, 255),
        )
    finish(img, w, h, "conveyor.png")


def draw_spring():
    w, h = 420, 280
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [30 * s, 220 * s, 390 * s, 262 * s], 10 * s, (40, 44, 52, 255))
    pts = []
    for i in range(9):
        y = 210 - i * 16
        x = 90 if i % 2 == 0 else 330
        pts.append((x * s, y * s))
    d.line(pts, fill=(210, 216, 224, 255), width=10 * s)
    rounded(d, [40 * s, 28 * s, 380 * s, 78 * s], 14 * s, (255, 168, 48, 255))
    rounded(d, [56 * s, 38 * s, 364 * s, 58 * s], 8 * s, (255, 214, 120, 255))
    finish(img, w, h, "spring.png")


def draw_bumper():
    w = h = 420
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    ellipse(d, [30 * s, 30 * s, 390 * s, 390 * s], (180, 24, 36, 255))
    ellipse(d, [70 * s, 70 * s, 350 * s, 350 * s], (230, 48, 58, 255))
    ellipse(d, [120 * s, 110 * s, 250 * s, 230 * s], (255, 160, 160, 90))
    ellipse(d, [150 * s, 150 * s, 270 * s, 270 * s], (255, 220, 80, 255))
    img = glow(img, (255, 80, 80), radius=12, alpha=70)
    finish(img, w, h, "bumper.png")


def draw_fan():
    w = h = 520
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [40 * s, 40 * s, 480 * s, 480 * s], 40 * s, (48, 56, 70, 255))
    ellipse(d, [70 * s, 70 * s, 450 * s, 450 * s], (24, 30, 40, 255))
    cx = cy = 260 * s
    for i in range(4):
        a = i * math.pi / 2
        blade = []
        for t in range(12):
            ang = a + t * 0.08
            r = 40 * s + t * 12 * s
            blade.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r * 0.55))
        for t in range(11, -1, -1):
            ang = a + 0.7 + t * 0.08
            r = 40 * s + t * 12 * s
            blade.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r * 0.55))
        d.polygon(blade, fill=(90, 200, 230, 230))
    ellipse(d, [220 * s, 220 * s, 300 * s, 300 * s], (200, 210, 220, 255))
    finish(img, w, h, "fan.png")


def draw_seesaw():
    w, h = 900, 160
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [10 * s, 40 * s, 890 * s, 110 * s], 16 * s, (120, 86, 48, 255))
    rounded(d, [10 * s, 28 * s, 890 * s, 70 * s], 12 * s, (176, 128, 72, 255))
    d.polygon([(450 * s, 110 * s), (410 * s, 150 * s), (490 * s, 150 * s)], fill=(70, 74, 82, 255))
    finish(img, w, h, "seesaw.png")


def draw_elevator():
    w, h = 700, 160
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [8 * s, 30 * s, 692 * s, 140 * s], 12 * s, (56, 64, 80, 255))
    rounded(d, [8 * s, 18 * s, 692 * s, 64 * s], 10 * s, (80, 200, 170, 255))
    for x in (40, 330, 620):
        d.rectangle([x * s, 70 * s, (x + 18) * s, 130 * s], fill=(200, 210, 220, 255))
    finish(img, w, h, "elevator.png")


def draw_crate():
    w = h = 360
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [30 * s, 30 * s, 330 * s, 330 * s], 12 * s, (150, 104, 58, 255))
    d.rectangle([30 * s, 160 * s, 330 * s, 190 * s], fill=(110, 74, 40, 255))
    d.rectangle([160 * s, 30 * s, 190 * s, 330 * s], fill=(110, 74, 40, 255))
    d.line([(40 * s, 40 * s), (320 * s, 320 * s)], fill=(90, 60, 32, 255), width=8 * s)
    finish(img, w, h, "crate.png")


def draw_cone():
    w, h = 240, 320
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    d.polygon([(120 * s, 20 * s), (200 * s, 250 * s), (40 * s, 250 * s)], fill=(255, 122, 32, 255))
    d.polygon([(78 * s, 120 * s), (162 * s, 120 * s), (174 * s, 160 * s), (66 * s, 160 * s)], fill=(245, 245, 245, 255))
    rounded(d, [24 * s, 248 * s, 216 * s, 292 * s], 8 * s, (40, 42, 48, 255))
    finish(img, w, h, "cone.png")


def draw_coin():
    w = h = 280
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    ellipse(d, [20 * s, 20 * s, 260 * s, 260 * s], (214, 164, 32, 255))
    ellipse(d, [42 * s, 42 * s, 238 * s, 238 * s], (255, 214, 74, 255))
    ellipse(d, [70 * s, 70 * s, 210 * s, 210 * s], (255, 236, 140, 255))
    bolt = [(150 * s, 78 * s), (108 * s, 142 * s), (138 * s, 142 * s), (122 * s, 204 * s), (176 * s, 128 * s), (146 * s, 128 * s)]
    d.polygon(bolt, fill=(40, 90, 70, 255))
    img = glow(img, (255, 220, 80), radius=10, alpha=80)
    finish(img, w, h, "energy_coin.png")


def draw_switch():
    w, h = 360, 220
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [30 * s, 90 * s, 330 * s, 190 * s], 16 * s, (48, 54, 66, 255))
    rounded(d, [70 * s, 40 * s, 290 * s, 120 * s], 20 * s, (40, 200, 140, 255))
    ellipse(d, [150 * s, 58 * s, 210 * s, 108 * s], (220, 255, 240, 255))
    finish(img, w, h, "relay_switch.png")


def draw_plate():
    w, h = 420, 120
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [10 * s, 30 * s, 410 * s, 100 * s], 12 * s, (70, 78, 92, 255))
    rounded(d, [30 * s, 18 * s, 390 * s, 70 * s], 10 * s, (90, 210, 255, 255))
    finish(img, w, h, "pressure_plate.png")


def draw_gate():
    w, h = 180, 780
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [40 * s, 10 * s, 140 * s, 770 * s], 20 * s, (40, 220, 200, 180))
    for y in range(40, 740, 50):
        d.rectangle([50 * s, y * s, 130 * s, (y + 18) * s], fill=(180, 255, 240, 200))
    img = glow(img, (40, 255, 220), radius=12, alpha=90)
    finish(img, w, h, "energy_gate.png")


def draw_charge_pad():
    w, h = 520, 140
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [10 * s, 30 * s, 510 * s, 120 * s], 16 * s, (24, 40, 48, 255))
    rounded(d, [20 * s, 18 * s, 500 * s, 78 * s], 12 * s, (40, 230, 170, 255))
    d.text((150 * s, 28 * s), "CHARGE", font=font(28 * s), fill=(8, 40, 32, 255))
    img = glow(img, (40, 255, 180), radius=10, alpha=70)
    finish(img, w, h, "charge_pad.png")


def draw_bridge():
    w, h = 900, 120
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)
    s = SCALE
    rounded(d, [8 * s, 28 * s, 892 * s, 100 * s], 10 * s, (90, 96, 110, 255))
    rounded(d, [8 * s, 18 * s, 892 * s, 52 * s], 8 * s, (180, 190, 80, 255))
    finish(img, w, h, "bridge.png")


def draw_backdrop(name, sky_top, sky_bot, building, accent):
    w, h = 1920, 1080
    img = Image.new("RGB", (w, h), sky_bot)
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / (h - 1)
        d.line([(0, y), (w, y)], fill=lerp(sky_top, sky_bot, t))
    # distant skyline
    rng = 17
    x = 0
    while x < w:
        bw = 70 + (rng * 13) % 90
        bh = 180 + (rng * 29) % 280
        d.rectangle([x, 620 - bh, x + bw, 720], fill=building)
        for wy in range(640 - bh, 700, 28):
            for wx in range(x + 10, x + bw - 12, 22):
                if (wx + wy + rng) % 3:
                    d.rectangle([wx, wy, wx + 10, wy + 14], fill=accent)
        x += bw + 8
        rng = (rng * 37 + 11) % 997
    # deck
    d.rectangle([0, 720, w, h], fill=(18, 24, 36))
    for i in range(18):
        y = 740 + i * 20
        d.line([(0, y), (w, y)], fill=(28, 40, 58))
    for i in range(24):
        x = i * 80
        d.line([(x, 720), (960 + (x - 960) * 1.6, h)], fill=(26, 38, 54))
    img.save(os.path.join(ROOT, name), "PNG")
    print("wrote", name, img.size)


def draw_legacy_aliases():
    """Keep old resource names so any leftover loads still succeed."""
    mapping = {
        "wingo_car.png": "car_gull_body.png",
        "wing_panel.png": "car_gull_door.png",
        "charger.png": "hypercharger.png",
        "garage_backdrop.png": "backdrop_city.png",
    }
    for dest, src in mapping.items():
        Image.open(os.path.join(ROOT, src)).save(os.path.join(ROOT, dest), "PNG")
        print("alias", dest, "<-", src)


def main():
    os.makedirs(ROOT, exist_ok=True)
    draw_car_body("gull")
    draw_car_body("aero")
    draw_car_body("apex")
    draw_door("gull")
    draw_door("aero")
    draw_door("apex")
    draw_wheel_sprite()
    draw_hypercharger()
    draw_platform()
    draw_conveyor()
    draw_spring()
    draw_bumper()
    draw_fan()
    draw_seesaw()
    draw_elevator()
    draw_crate()
    draw_cone()
    draw_coin()
    draw_switch()
    draw_plate()
    draw_gate()
    draw_charge_pad()
    draw_bridge()
    draw_backdrop("backdrop_parking.png", (92, 132, 176), (28, 40, 62), (36, 48, 70), (255, 210, 120))
    draw_backdrop("backdrop_city.png", (48, 78, 128), (16, 24, 42), (24, 34, 54), (120, 210, 255))
    draw_backdrop("backdrop_tunnel.png", (22, 28, 40), (10, 12, 18), (18, 22, 30), (80, 255, 200))
    draw_backdrop("backdrop_night.png", (18, 16, 42), (8, 8, 18), (20, 18, 36), (255, 90, 120))
    draw_legacy_aliases()


if __name__ == "__main__":
    main()
