# BLADEMASTER 졸업작품 전시용 키아트 합성 스크립트
# 사용: python docs/keyart/build_keyart.py  (프로젝트 루트에서)
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance, ImageChops, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
A = os.path.join(ROOT, "Assets")
OUT = os.path.dirname(os.path.abspath(__file__))
DF = os.path.join(A, "Dark Forest", "Area1 Assets")


def load(*p):
    return Image.open(os.path.join(*p)).convert("RGBA")


def tint(im, rgb, amount):
    """알파 유지한 채 색을 rgb 쪽으로 섞는다."""
    solid = Image.new("RGBA", im.size, rgb + (255,))
    mixed = Image.blend(im, solid, amount)
    mixed.putalpha(im.getchannel("A"))
    return mixed


def glow(layer, radius, strength=1.0):
    g = layer.filter(ImageFilter.GaussianBlur(radius))
    if strength != 1.0:
        a = g.getchannel("A").point(lambda v: min(255, int(v * strength)))
        g.putalpha(a)
    return g


def background(W, H):
    # 뒤에서 앞으로, 원경일수록 더 어둡고 보랏빛으로
    far = ["Background/Sky", "Background/Tree 7", "Background/Tree 6", "Background/Tree 5",
           "Background/Tree 4", "Background/Tree 3", "Background/Giant Plants", "Background/Mist"]
    mid = ["MidGround/Tree 2", "MidGround/Tree 1", "MidGround/Ground 3", "MidGround/Ground 2",
           "MidGround/Ground 1", "MidGround/MainGround"]
    base = Image.new("RGBA", (3860, 2160), (4, 6, 14, 255))
    for i, n in enumerate(far):
        base.alpha_composite(tint(load(DF, n + ".png"), (22, 14, 48), 0.55 - i * 0.03))
    for n in mid:
        base.alpha_composite(tint(load(DF, n + ".png"), (10, 18, 34), 0.35))
    # 원본의 대각 광선은 빼고 은은한 역광만 새로 넣는다
    base = cover(base, W, H)
    base = ImageEnhance.Brightness(base).enhance(0.62)
    return base


def cover(im, W, H):
    """비율 유지하며 W x H 를 꽉 채우도록 확대 후 가운데 잘라냄."""
    k = max(W / im.width, H / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x, y = (im.width - W) // 2, (im.height - H) // 2
    return im.crop((x, y, x + W, y + H))


def radial(W, H, cx, cy, r, rgb, alpha):
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=alpha)
    m = m.filter(ImageFilter.GaussianBlur(r * 0.45))
    layer = Image.new("RGBA", (W, H), rgb + (0,))
    layer.putalpha(m)
    return layer


def vignette(W, H, strength=210):
    m = Image.new("L", (W, H), strength)
    d = ImageDraw.Draw(m)
    d.ellipse((-W * 0.05, -H * 0.15, W * 1.05, H * 1.15), fill=0)
    m = m.filter(ImageFilter.GaussianBlur(220))
    v = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    v.putalpha(m)
    return v


def sprite(path, box, scale, flip=False):
    s = load(path).crop(box)
    s = s.crop(s.getbbox())
    s = s.resize((s.width * scale, s.height * scale), Image.NEAREST)
    return s.transpose(Image.FLIP_LEFT_RIGHT) if flip else s


def rim(spr, rgb, px):
    """스프라이트 외곽에 색 테두리 (실루엣 가독성)."""
    a = spr.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    big = a.filter(ImageFilter.MaxFilter(px * 2 + 1))
    edge = ImageChops.subtract(big, a)
    out = Image.new("RGBA", spr.size, rgb + (0,))
    out.putalpha(edge)
    return out


def pad(im, p):
    o = Image.new("RGBA", (im.width + p * 2, im.height + p * 2), (0, 0, 0, 0))
    o.alpha_composite(im, (p, p))
    return o


def logo_mask():
    """타이틀 이미지의 픽셀 로고 'BLADEMASTER'를 마스크로 추출."""
    t = Image.open(os.path.join(A, "Art", "BladeMaster Title.png")).convert("L")
    top = t.crop((0, 0, t.width, 400)).point(lambda v: 255 if v > 170 else 0)
    return top.crop(top.getbbox())


def slash_arc(W, H, cx, cy, rx, ry, a0, a1, width, rgb, rot=0):
    """초승달 모양 참격 궤적."""
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    steps = 60
    for i in range(steps):
        t = i / steps
        w = max(1, int(width * (1 - abs(t - 0.55) * 1.7)))
        a = a0 + (a1 - a0) * t
        d.arc((cx - rx, cy - ry, cx + rx, cy + ry), a, a + (a1 - a0) / steps + 0.6,
              fill=int(255 * (0.35 + 0.65 * t)), width=w)
    if rot:
        m = m.rotate(rot, center=(cx, cy), resample=Image.BICUBIC)
    core = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    core.putalpha(m)
    col = Image.new("RGBA", (W, H), rgb + (0,))
    col.putalpha(m.filter(ImageFilter.GaussianBlur(18)))
    wide = Image.new("RGBA", (W, H), rgb + (0,))
    wide.putalpha(m.filter(ImageFilter.GaussianBlur(60)))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for l in (wide, col, col, core):
        out.alpha_composite(l)
    return out


def embers(W, H, n, seed, rgb, area, k=1.0):
    import random
    rnd = random.Random(seed)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = area
    for _ in range(n):
        x, y = rnd.uniform(x0, x1), rnd.uniform(y0, y1)
        s = rnd.choice([3, 3, 4, 6, 6, 9]) * k
        d.rectangle((x, y, x + s, y + s), fill=rgb + (rnd.randint(90, 230),))
    return Image.alpha_composite(glow(layer, 6 * k, 2.0), layer)


# 레이아웃 값은 전부 화면 W/H 대비 비율
LANDSCAPE = dict(
    size=(1920, 1080), name="BLADEMASTER_keyart_1920x1080",
    glow_boss=(0.72, 0.40, 0.55), glow_player=(0.30, 0.55, 0.45),
    sprite_scale=1 / 110,  # H 대비
    boss=(0.80, 0.86), player=(0.30, 0.86),  # (중심 x, 발 y)
    arc=(0.58, 0.80, 0.29, 0.29, 222, 318, 30),  # cx, cy, rx(W), ry(H), 시작각, 끝각, 굵기
    hit_r=0.09, embers_boss=(0.55, 0.25, 0.98, 0.85), embers_player=(0.05, 0.35, 0.5, 0.85),
    fg_y=0.06, logo=(0.62, 0.09), sub_size=0.034,
)
PORTRAIT = dict(  # A판 비율 (A2 150dpi)
    size=(2480, 3508), name="BLADEMASTER_poster_2480x3508",
    glow_boss=(0.68, 0.52, 0.30), glow_player=(0.30, 0.76, 0.26),
    sprite_scale=1 / 135,
    boss=(0.62, 0.80), player=(0.32, 0.93),
    arc=(0.75, 0.85, 0.36, 0.30, 205, 250, 60),
    hit_r=0.05, embers_boss=(0.40, 0.35, 0.98, 0.80), embers_player=(0.03, 0.62, 0.55, 0.92),
    fg_y=0.10, logo=(0.84, 0.08), sub_size=0.022,
)


def build(L):
    W, H = L["size"]
    PURPLE, CYAN = (150, 70, 255), (90, 220, 255)
    img = background(W, H)
    gx, gy, gr = L["glow_boss"]
    img.alpha_composite(radial(W, H, int(W * gx), int(H * gy), int(H * gr), (110, 40, 200), 150))
    gx, gy, gr = L["glow_player"]
    img.alpha_composite(radial(W, H, int(W * gx), int(H * gy), int(H * gr), (30, 120, 170), 110))
    scale = max(1, round(H * L["sprite_scale"]))
    k = scale / 10  # 가로판(스케일 10) 기준 테두리·빛 크기 배율

    # 보스 (Bringer of Death, 낫을 치켜든 프레임) — 화면 오른쪽, 플레이어를 향하도록 반전
    fw, fh = 140, 93
    boss = sprite(os.path.join(A, "Bringer Of Death", "Sprite Sheet", "Bringer-of-Death-SpritSheet.png"),
                  (2 * fw, 2 * fh, 3 * fw, 3 * fh), scale=scale, flip=True)
    boss = pad(boss, int(40 * k))
    bx = int(W * L["boss"][0]) - boss.width // 2
    by = int(H * L["boss"][1]) - boss.height + int(40 * k)
    img.alpha_composite(glow(rim(boss, PURPLE, round(4 * k)), 26 * k, 2.2), (bx, by))
    img.alpha_composite(rim(boss, (190, 130, 255), round(3 * k)), (bx, by))
    img.alpha_composite(boss, (bx, by))

    # 플레이어 (ATTACK 1 의 베기 프레임) — 화면 왼쪽
    player = sprite(os.path.join(A, "Art", "Player", "ATTACK 1.png"), (4 * 96, 0, 5 * 96, 96), scale=scale)
    player = pad(player, int(40 * k))
    px = int(W * L["player"][0]) - player.width // 2
    py = int(H * L["player"][1]) - player.height + int(40 * k)
    img.alpha_composite(glow(rim(player, CYAN, round(4 * k)), 24 * k, 2.0), (px, py))
    img.alpha_composite(rim(player, (170, 240, 255), round(3 * k)), (px, py))
    img.alpha_composite(player, (px, py))

    # 플레이어 칼끝에서 시작해 보스 몸통에 꽂히는 검기 + 불씨
    cx, cy, rx, ry, a0, a1, aw = L["arc"]
    cx, cy, rx, ry = W * cx, H * cy, W * rx, H * ry
    img.alpha_composite(slash_arc(W, H, int(cx), int(cy), int(rx), int(ry), a0, a1, aw, CYAN))
    hx, hy = int(cx + rx * math.cos(math.radians(a1))), int(cy + ry * math.sin(math.radians(a1)))
    img.alpha_composite(radial(W, H, hx, hy, int(H * L["hit_r"]), (200, 245, 255), 230))
    img.alpha_composite(radial(W, H, hx, hy, int(H * L["hit_r"] / 3), (255, 255, 255), 255))
    for area, seed, n, rgb in ((L["embers_boss"], 7, 55, (200, 150, 255)),
                               (L["embers_player"], 3, 40, (150, 235, 255))):
        x0, y0, x1, y1 = area
        img.alpha_composite(embers(W, H, int(n * (W * H) / (1920 * 1080) / k), seed, rgb,
                                   (W * x0, H * y0, W * x1, H * y1), k))

    # 전경 수풀 실루엣
    fg = tint(cover(load(DF, "ForGround", "BlackBushes.png"), W, H), (2, 3, 8), 0.7)
    img.alpha_composite(fg, (0, int(H * L["fg_y"])))
    img.alpha_composite(vignette(W, H))

    # 로고
    m = logo_mask()
    lw, ly = L["logo"]
    k = (W * lw) / m.width
    m = m.resize((int(m.width * k), int(m.height * k)), Image.NEAREST)
    lx, ly = (W - m.width) // 2, int(H * ly)
    logo_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    shadow = Image.new("RGBA", m.size, (40, 10, 90, 255))
    shadow.putalpha(m)
    logo_layer.alpha_composite(glow(pad(shadow, 80), 30, 3.0), (lx - 80, ly - 80 + 10))
    off = max(4, int(k * 2))
    dark = Image.new("RGBA", m.size, (20, 8, 45, 255)); dark.putalpha(m)
    logo_layer.alpha_composite(dark, (lx + off, ly + off))
    # 위는 흰색, 아래로 갈수록 연보라
    grad = Image.new("RGBA", m.size)
    gd = ImageDraw.Draw(grad)
    for y in range(m.height):
        t = y / max(1, m.height - 1)
        c = tuple(int(a + (b - a) * t) for a, b in zip((255, 255, 255), (200, 170, 255)))
        gd.line((0, y, m.width, y), fill=c + (255,))
    grad.putalpha(m)
    logo_layer.alpha_composite(grad, (lx, ly))
    img.alpha_composite(logo_layer)

    # 부제
    font = ImageFont.truetype(os.path.join(A, "TextMesh Pro", "Examples & Extras", "Fonts", "Oswald-Bold.ttf"),
                              int(H * L["sub_size"]))
    sub = "2D  ACTION  ROGUELITE"
    d = ImageDraw.Draw(img)
    tw = d.textlength(sub, font=font)
    sy = ly + m.height + int(font.size * 1.0)
    d.text(((W - tw) / 2, sy), sub, font=font, fill=(200, 225, 255, 235))
    lw = int(W * 0.08)
    for s in (-1, 1):
        x = W / 2 + s * (tw / 2 + 30)
        d.line((x, sy + font.size * 0.62, x + s * lw, sy + font.size * 0.62), fill=(150, 110, 255, 200),
               width=max(3, H // 360))

    out = os.path.join(OUT, L["name"] + ".png")
    img.convert("RGB").save(out, dpi=(150, 150))
    print(out)


if __name__ == "__main__":
    for layout in (LANDSCAPE, PORTRAIT):
        build(layout)
