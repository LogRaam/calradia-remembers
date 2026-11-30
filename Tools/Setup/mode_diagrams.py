"""Draws the three Chat setup mode diagrams (Standard, Enhanced, Dramaturge) for the wide guide window.
Transparent background, cream and gold on the game's dark popup canvas. Words kept few (images are not translated)."""
from PIL import Image, ImageDraw, ImageFont

import os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "CalradiaRemembers", "GUI", "Images") + os.sep
W, H = 1640, 600            # drawn at 2x, saved at 820 x 300
CREAM = (236, 222, 190, 255)
GOLD = (214, 172, 84, 255)
DIM = (236, 222, 190, 150)
FILL = (40, 28, 20, 150)
SERIF = "C:/Windows/Fonts/georgia.ttf"
SERIF_B = "C:/Windows/Fonts/georgiab.ttf"
f_title = ImageFont.truetype(SERIF_B, 40)
f_box = ImageFont.truetype(SERIF_B, 32)
f_small = ImageFont.truetype(SERIF, 26)


def canvas():
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def box(d, x, y, w, h, title, sub=None, gold=False):
    color = GOLD if gold else CREAM
    d.rounded_rectangle([x, y, x + w, y + h], radius=22, fill=FILL, outline=color, width=5)
    lines = [(title, f_box, color)] + ([(s, f_small, CREAM) for s in sub] if sub else [])
    total = sum(d.textbbox((0, 0), t, font=f)[3] + 8 for t, f, _ in lines)
    cy = y + (h - total) / 2
    for t, f, c in lines:
        bb = d.textbbox((0, 0), t, font=f)
        d.text((x + (w - (bb[2] - bb[0])) / 2, cy), t, font=f, fill=c)
        cy += bb[3] + 8
    return (x, y, w, h)


def arrow(d, x1, y1, x2, y2, color=CREAM, width=6):
    d.line([x1, y1, x2, y2], fill=color, width=width)
    import math
    a = math.atan2(y2 - y1, x2 - x1)
    s = 22
    p1 = (x2 - s * math.cos(a - 0.45), y2 - s * math.sin(a - 0.45))
    p2 = (x2 - s * math.cos(a + 0.45), y2 - s * math.sin(a + 0.45))
    d.polygon([(x2, y2), p1, p2], fill=color)


def caption(d, text, y=H - 60):
    bb = d.textbbox((0, 0), text, font=f_title)
    d.text(((W - (bb[2] - bb[0])) / 2, y), text, font=f_title, fill=GOLD)


def save(im, name):
    im.resize((W // 2, H // 2), Image.LANCZOS).save(OUT + name)
    print("wrote", OUT + name)


# Standard: one call
im, d = canvas()
y, h = 170, 200
box(d, 60, y, 330, h, "Your words")
box(d, 560, y - 30, 520, h + 60, "PROSE model", ["writes the reply", "and marks the deeds"], gold=True)
box(d, 1250, y, 330, h, "The game", ["acts on the marks"])
arrow(d, 390, y + h / 2, 555, y + h / 2)
arrow(d, 1080, y + h / 2, 1245, y + h / 2)
caption(d, "One call per reply")
save(im, "cr_wizard_mode_standard.png")

# Enhanced: two calls
im, d = canvas()
y, h = 150, 200
box(d, 30, y, 290, h, "Your words")
box(d, 420, y, 380, h, "PROSE model", ["writes freely"], gold=True)
box(d, 900, y, 380, h, "Interpret model", ["reads what", "was really done"], gold=True)
box(d, 1380, y, 230, h, "The game", ["acts on it"])
arrow(d, 320, y + h / 2, 415, y + h / 2)
arrow(d, 800, y + h / 2, 895, y + h / 2)
arrow(d, 1280, y + h / 2, 1375, y + h / 2)
d.text((470, y + h + 30), "you read the reply", font=f_small, fill=DIM)
arrow(d, 610, y + h + 5, 610, y + h + 28, color=DIM, width=4)
caption(d, "Two calls per reply: the second is small")
save(im, "cr_wizard_mode_enhanced.png")

# Dramaturge: Enhanced, with an inner life, a keeper and a director around the prose
im, d = canvas()
y, h = 230, 170
box(d, 20, y, 230, h, "Your words")
box(d, 330, y, 300, h, "PROSE model", ["writes"], gold=True)
box(d, 710, y, 280, h, "Keeper", ["checks, rewrites", "once if needed"])
box(d, 1070, y, 300, h, "Interpret", ["reads the deeds"], gold=True)
box(d, 1440, y, 180, h, "Game")
arrow(d, 250, y + h / 2, 325, y + h / 2)
arrow(d, 630, y + h / 2, 705, y + h / 2)
arrow(d, 990, y + h / 2, 1065, y + h / 2)
arrow(d, 1370, y + h / 2, 1435, y + h / 2)
box(d, 150, 25, 420, 140, "Inner life", ["what they feel and hide"])
box(d, 650, 25, 520, 140, "Dramaturge", ["true events, the scene's end"])
arrow(d, 400, 165, 450, y - 5, color=GOLD)
arrow(d, 760, 165, 560, y - 5, color=GOLD)
caption(d, "Enhanced, with two or three cheap calls more", y=H - 75)
save(im, "cr_wizard_mode_dramaturge.png")
