#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""planet_gen_02(光滑月面 + 陨石坑 + 深色描边)直接用:圆拟合后放到原星球贴图的位置(1254x1254、42 像素/单位、圆心 (623,705)、半径 420)。"""
import os, json, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g = it.c, it.g
spec = importlib.util.spec_from_file_location('p2', os.path.join(HERE, 'planet_lever2.py')); p2 = importlib.util.module_from_spec(spec); spec.loader.exec_module(p2)
CANVAS, CENTRE, RADIUS = 1254, (623, 705), 420

def planet():
    rgb = g.load('planet_gen_04.png'); mask = g.cutout(rgb)
    edge = mask & ~nd.binary_erosion(mask); py, px = np.nonzero(edge); keep = np.ones(len(px), bool)
    for _ in range(8):
        A = np.c_[2 * px[keep], 2 * py[keep], np.ones(keep.sum())]; b = px[keep] ** 2 + py[keep] ** 2
        cx, cy, k0 = np.linalg.lstsq(A, b, rcond=None)[0]; rad = np.sqrt(k0 + cx ** 2 + cy ** 2)
        keep = np.abs(np.hypot(px - cx, py - cy) - rad) < 6
    REMOVE_JAR = False                                                    # planet_gen_04:钟罩是和星球一起画的,保留
    # 去掉原图里的钟罩:用同一颗星球上旋转若干度之后的一段干净弧面补上(圆的,所以轮廓和描边能接上)
    r_, b_ = rgb[..., 0], rgb[..., 2]; glass = mask & (b_ > r_ + 22) & (b_ > 110)
    lab, n = nd.label(nd.binary_dilation(glass, iterations=6)); jar = lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1
    ys, xs = np.nonzero(jar) if REMOVE_JAR else (np.array([0, 1]), np.array([0, 1])); jar_box = np.zeros_like(mask); jar_box[ys.min() - 4:ys.max() + 6, xs.min() - 6:xs.max() + 7] = True
    plants = g.plant_mask(rgb) | glass
    Yy, Xx = np.nonzero(jar_box)
    for deg in (-22, 22, -30, 30, -16, 16, -38, 38, -46, 46, -54, 54, 62, -62, 70, -70):
        t = np.radians(deg); sx = cx + (Xx - cx) * np.cos(t) - (Yy - cy) * np.sin(t); sy = cy + (Xx - cx) * np.sin(t) + (Yy - cy) * np.cos(t)
        sx, sy = np.clip(np.round(sx).astype(int), 0, rgb.shape[1] - 1), np.clip(np.round(sy).astype(int), 0, rgb.shape[0] - 1)
        bumps = mask[sy, sx] & (np.hypot(Xx - cx, Yy - cy) > rad + 2)          # 补上来的那段弧面外面不能有凸起的小石头
        if not (plants[sy, sx] | jar[sy, sx]).any() and bumps.sum() < 4: break
    if REMOVE_JAR: rgb = rgb.copy(); mask = mask.copy(); rgb[Yy, Xx] = rgb[sy, sx]; mask[Yy, Xx] = mask[sy, sx]
    s = RADIUS / rad; size = (int(round(rgb.shape[1] * s)), int(round(rgb.shape[0] * s)))
    rgba = np.zeros(rgb.shape[:2] + (4,), np.uint8); rgba[..., :3] = rgb; rgba[..., 3] = np.where(mask, 255, 0)
    big = np.array(Image.fromarray(rgba).resize(size, Image.NEAREST))
    r, b2 = big[..., 0].astype(int), big[..., 2].astype(int)
    glass = (big[..., 3] > 0) & (b2 > r + 22) & (big[..., 2] > 120); big[glass & nd.binary_erosion(glass, iterations=3), 3] = 160
    # 月面换成地面顶面的灰紫色(按亮度对应);玫瑰、叶子、草、玻璃不动
    lut = p2.surface_lut(); m = big[..., 3] > 0
    Yb, Xb = np.mgrid[0:big.shape[0], 0:big.shape[1]]; above = np.hypot(Xb - cx * s, Yb - cy * s) > RADIUS + 2   # 星球表面以外(玻璃罩、高光、玫瑰)不换色
    keep = g.plant_mask(big[..., :3].astype(int)) | glass | above
    dark = c.lum(big) < 55                                                # 深色描边保持原样
    st = m & ~keep & ~dark; L = np.clip(c.lum(big) * 1.04, 0, 255).astype(int); big[st, :3] = np.clip(lut[L[st]], 0, 255)
    big[m & dark & ~keep, :3] = (44, 23, 51)
    out = np.zeros((CANVAS, CANVAS, 4), np.uint8); ox, oy = int(round(CENTRE[0] - cx * s)), int(round(CENTRE[1] - cy * s))
    y0, x0 = max(0, oy), max(0, ox); y1, x1 = min(CANVAS, oy + size[1]), min(CANVAS, ox + size[0])
    out[y0:y1, x0:x1] = big[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    gy, gx = np.nonzero(glass); rose = float(gx.mean() * 1 + ox - CENTRE[0]) if len(gx) else -93.0
    return round_top(strip_outline(seat_dome(out))), rose

FIT = {}

def round_top(out):
    """罩子底下的土原来比圆高出一截(鼓包)。按真实轮廓重新拟合圆,罩子那几列高出 TOP 的土削掉,整个罩子(玻璃 + 玫瑰 + 底座)往下挪到圆上。
    拟合出的圆心/半径(半径按两边地表实际的高度算)写进 FIT,给 Unity 用。"""
    H, W = out.shape[:2]; o = out.astype(int); A = o[..., 3]
    glass = (A > 0) & ((o[..., 2] > o[..., 0] + 18) | (A < 255)); green = (o[..., 1] > o[..., 0] + 15) & (A > 0)
    red = (o[..., 0] > o[..., 1] + 50) & (o[..., 0] > 120); white = o[..., :3].sum(-1) > 600
    soil = (A == 255) & ~glass & ~green & ~red & ~white
    body = nd.binary_opening(soil, iterations=2); lab, n = nd.label(body); body = lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1
    e = body & ~nd.binary_erosion(body); py, px = np.nonzero(e); keep = np.ones(len(px), bool)
    for _ in range(8):
        M = np.c_[2 * px[keep], 2 * py[keep], np.ones(keep.sum())]; b = px[keep] ** 2 + py[keep] ** 2
        cx, cy, k = np.linalg.lstsq(M, b, rcond=None)[0]; r = np.sqrt(k + cx * cx + cy * cy); keep = np.abs(np.hypot(px - cx, py - cy) - r) < 6
    ct = lambda x: cy - np.sqrt(max(r * r - (x - cx) ** 2, 0))
    top = lambda x: int(np.flatnonzero(soil[:, x])[0])
    dome_cols = np.flatnonzero((glass[:int(cy - r)]).sum(0) > 20); x0, x1 = dome_cols.min(), dome_cols.max()
    side = [x for x in range(int(cx) - 260, int(cx) + 261, 2) if not (x0 - 30 <= x <= x1 + 30)]
    level = float(np.median([top(x) - ct(x) for x in side]))               # 两边地表比拟合圆低多少(像素)
    target = lambda x: int(round(ct(x) + level))
    jar = (glass | red | white | (green & (np.arange(W)[None, :] >= x0) & (np.arange(W)[None, :] <= x1))) & (np.arange(H)[:, None] < top(int(cx)) + 2)
    jar &= (np.arange(W)[None, :] >= x0 - 8) & (np.arange(W)[None, :] <= x1 + 8)
    mid = (x0 + x1) // 2; d = target(mid) - top(mid)                        # 罩子整体往下挪 d 行
    layer = np.zeros_like(out); layer[jar] = out[jar]; out[jar] = 0
    for x in range(x0 - 14, x1 + 15):                                       # 鼓包:目标地表以上的土削掉;往下挪留下的空当用下面的土补
        t = target(x)
        out[:t, x][soil[:t, x]] = 0
        if not soil[t, x]:
            src = np.flatnonzero(soil[t:, x])
            if len(src): out[t:t + src[0], x] = out[t + src[0], x]
    ys, xs = np.nonzero(layer[..., 3]); dst = out[ys + d, xs]
    over = layer[ys, xs, 3] == 255; dst[over] = layer[ys, xs][over]
    soft = ~over & (dst[:, 3] == 0); dst[soft] = layer[ys, xs][soft]
    out[ys + d, xs] = dst
    # 底座是平的,星球是弯的:两头会和地面之间留缝。每列把底座最下面 6 行往下挪到贴住地面,空出来的几行用上面的玻璃接上
    moved = np.zeros_like(jar); moved[ys + d, xs] = True
    for x in range(x0 - 8, x1 + 9):
        rows = np.flatnonzero(moved[:, x])
        if not len(rows): continue
        yb = rows.max(); gap = target(x) - 1 - yb
        if gap <= 0: continue
        foot = out[yb - 5:yb + 1, x].copy(); out[yb - 5 + gap:yb + 1 + gap, x] = foot
        out[yb - 5:yb - 5 + gap, x] = out[yb - 6, x]
    FIT.update(centre=[float(cx), float(cy)], radius=float(r - level), roseOffsetPixels=float(mid + .5 - cx), shifted=int(d))
    return out

def strip_outline(out):
    """不要深色轮廓线:星球外圈(和边上小石头)的深色描边去掉,星球边缘就是表面本身;罩子底下那条深色弧线换成下面的月壤颜色。"""
    a = out[..., 3]; plant = g.plant_mask(out[..., :3].astype(int)); dark = (c.lum(out) < 75) & (a == 255) & ~plant
    H, W = a.shape; Y, X = np.mgrid[0:H, 0:W]
    B_, R_ = out[..., 2].astype(int), out[..., 0].astype(int)
    gx = np.nonzero(((B_ > R_ + 18) & (a > 0) & (Y < CENTRE[1] - RADIUS + 10)).any(0))[0]
    jar = (X >= gx.min() - 6) & (X <= gx.max() + 6) & (Y < CENTRE[1] - RADIUS - 10)  # 玻璃罩整块不动,只剥星球的(底座那几行除外)
    dark &= ~jar
    near_sky = nd.distance_transform_edt(a > 0) <= 6                       # 离透明的夜空 6 像素以内
    rim = dark & near_sky
    for _ in range(3):                                                    # 描边有时一层套一层,往里再剥两次
        out[rim, 3] = 0; a = out[..., 3]; rim = dark & (a == 255) & (nd.distance_transform_edt(a > 0) <= 2)
    # 罩子里面(半透明玻璃)底下那条深色弧线:每列往下找第一个不暗的表面像素,用它的颜色填上
    glass_above = np.zeros_like(dark); glass_above[1:] = (out[:-1, :, 3] > 0) & (out[:-1, :, 3] < 255)
    base = (X >= gx.min() - 6) & (X <= gx.max() + 6) & (Y >= CENTRE[1] - RADIUS - 10)  # 底座下面那几行:茎底下的深色点也换掉
    seam = dark & (nd.binary_dilation(glass_above, np.ones((9, 1), bool), origin=(-4, 0)) | base) & (out[..., 3] == 255)
    for y, x in zip(*np.nonzero(seam)):
        below = np.flatnonzero(~dark[y:y + 12, x] & (out[y:y + 12, x, 3] == 255))
        if len(below): out[y, x, :3] = out[y + below[0], x, :3]
    return out

def seat_dome(out):
    """罩子底部重画:罩里的地面 = 星球自己的弧面(从旁边一段干净弧面转过来,描边连续);弧面以上是玻璃;玻璃壁和茎接到弧面。"""
    H, W = out.shape[:2]; Y, X = np.mgrid[0:H, 0:W]; r = np.hypot(X - CENTRE[0], Y - CENTRE[1])
    R_, G_, B_ = [out[..., k].astype(int) for k in range(3)]
    plant = g.plant_mask(out[..., :3].astype(int)) | ((R_ > G_ + 50) & (R_ > 120))
    glass = (out[..., 3] > 0) & (B_ > R_ + 18) & ~plant & (r > RADIUS - 30)
    lab, n = nd.label(nd.binary_dilation(glass, iterations=3)); dome = lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1
    ys, xs = np.nonzero(dome & glass); x0, x1 = xs.min(), xs.max()
    interior = glass & (out[..., 3] < 255); ic = np.median(out[interior][:, :3], 0).astype(np.uint8) if interior.any() else np.array([70, 90, 130], np.uint8)
    ia = int(np.median(out[interior][:, 3])) if interior.any() else 160
    # 罩子两边实际的星球表面(最上面一个星球像素):罩里的弧面按两边接起来,弯度和星球的圆一样
    solid = (out[..., 3] == 255) & ~plant & ~glass & ~dome
    top = lambda x: int(np.flatnonzero(solid[:, x])[0])
    circ = lambda x: CENTRE[1] - np.sqrt(max(RADIUS ** 2 - (x - CENTRE[0]) ** 2, 0))
    xl, xr = x0 - 6, x1 + 6; yl, yr = top(xl), top(xr)
    def arc(x):
        t = (x - xl) / (xr - xl); return yl + (yr - yl) * t + (circ(x) - (circ(xl) + (circ(xr) - circ(xl)) * t))
    # 罩里的每一列:从左边一段干净的表面(没有草)整列搬过来,从表面那一行(描边)往下 40 行
    clean = [x for x in range(x0 - 160, x0 - 10) if not (plant[:, x] & (Y[:, x] < top(x) + 12) & (Y[:, x] > top(x) - 40)).any()]
    src = out.copy()
    edge_px = [src[top(x), x] for x in clean]; OUT_C = np.median(np.array(edge_px), 0).astype(np.uint8); OUT_C[3] = 255
    for k, x in enumerate(range(x0 - 2, x1 + 3)):
        xs_ = clean[k % len(clean)]; a_ = int(round(arc(x))); b_ = top(xs_)
        for d in range(0, 3): out[a_ + d, x] = OUT_C                          # 罩里的弧面描边:统一 3 像素,和星球轮廓一样粗
        for d in range(0, 34): out[a_ + 3 + d, x] = src[a_ + 3 + d + 44, x]  # 下面的月壤:取同一列再往下的星球表面(原来罩子的土已经在上面)
        inner = x0 + 2 < x < x1 - 2
        for y in range(a_ - 60, a_ - 1):                                     # 弧面以上:罩里是玻璃(墙、玫瑰保持)
            if inner and src[y, x, 3] > 0 and not plant[y, x] and not glass[y, x]: out[y, x, :3] = ic; out[y, x, 3] = ia
            if inner and src[y, x, 3] == 255 and not plant[y, x] and glass[y, x] and y > a_ - 14: out[y, x, :3] = ic; out[y, x, 3] = ia   # 玻璃底圈不要
    # 玻璃壁接到弧面
    for x in list(range(x0, x0 + 3)) + list(range(x1 - 2, x1 + 1)):
        col = np.flatnonzero(glass[:, x] & (Y[:, x] < arc(x) - 14))
        if len(col):
            for y in range(col.max() + 1, int(round(arc(x)))): out[y, x] = src[col.max(), x]
    # 罩里的玻璃:更透、更浅(透过去看得到夜空),不是一整块暗色
    # 罩子轮廓(玻璃壁 + 顶)往里 3 像素以内保留;再往里除了玫瑰、叶子、白色高光,全部算透明玻璃(包括玫瑰周围烘进去的暗边)
    above_arc = (Y < np.array([[arc(x) for x in range(W)]]) - 4) & (X >= x0 - 4) & (X <= x1 + 4)
    dome_fill = nd.binary_fill_holes((src[..., 3] > 0) & above_arc) & above_arc
    shell = dome_fill & ~nd.binary_erosion(dome_fill, iterations=3)
    rose_now = g.plant_mask(out[..., :3].astype(int)) | ((out[..., 0].astype(int) > out[..., 1].astype(int) + 50) & (out[..., 0] > 140))
    rose_now = nd.binary_opening(rose_now, iterations=1) | (rose_now & (out[..., 1].astype(int) > out[..., 2].astype(int) + 20))
    white = (out[..., :3].astype(int).sum(-1) > 640)
    inside_glass = dome_fill & ~shell & ~rose_now & ~white
    out[inside_glass, :3] = np.array([150, 185, 220], np.uint8); out[inside_glass, 3] = 70
    # 玻璃底座:沿弧面一圈浅蓝玻璃(比壁宽 3 像素),最下一行是和星球一样的深色描边
    rim_hi, rim_mid, rim_lo = np.array([214, 236, 250, 255], np.uint8), np.array([168, 204, 236, 255], np.uint8), np.array([118, 150, 198, 255], np.uint8)
    for x in range(x0 - 3, x1 + 4):
        a_ = int(round(arc(x)))
        out[a_ - 4, x] = rim_hi; out[a_ - 3, x] = rim_mid; out[a_ - 2, x] = rim_mid; out[a_ - 1, x] = rim_lo; out[a_, x] = OUT_C
    for x in (x0 - 4, x1 + 4):                                               # 底座两头的描边
        a_ = int(round(arc(x)))
        for y in range(a_ - 4, a_ + 1): out[y, x] = OUT_C
    # 接触阴影:底座两侧各 10 像素的星球表面压暗一档
    for x in list(range(x0 - 14, x0 - 4)) + list(range(x1 + 5, x1 + 15)):
        a_ = top(x) if solid[:, x].any() else None
        if a_ is None: continue
        k = 1 - .18 * (1 - min(abs(x - x0), abs(x - x1)) / 15)
        for y in range(a_ + 2, a_ + 9):
            if out[y, x, 3] == 255: out[y, x, :3] = (out[y, x, :3] * k).astype(np.uint8)
    # 茎(罩子中线附近几列)接到弧面
    cx_ = (x0 + x1) // 2
    for x in range(cx_ - 4, cx_ + 5):
        col = np.flatnonzero(plant[:, x] & (Y[:, x] < arc(x) - 2))
        if len(col) and col.max() > arc(x) - 40:
            for y in range(col.max() + 1, int(round(arc(x))) + 1): out[y, x] = src[col.max(), x]
    return out

def main():
    tex, rose = planet(); Image.fromarray(tex).save(os.path.join(V5, 'planet_ai.png'))
    json.dump(FIT, open(os.path.join(V5, 'planet_ai.json'), 'w'))
    kit = it.Kit(); P, PP, PV = kit.P
    old = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/STHeiti Light.ttc', '/System/Library/Fonts/Hiragino Sans GB.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    shots = []
    for lab, t, rx in (('现在(原画)', old, -93 / 42), ('候选:新画的星球(月面 + 陨石坑 + 深色描边)', tex, rose / 42)):
        sc = c.Scene(40, -8, 18, -9.5, 4.2); sc.sprite(t, 42, (6, -9), CENTRE)
        g.fill_below(sc, it.FI, -8, -.8, -.9); g.span(sc, it.GT, it.WALK, -9, -.45, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
        x = 6 + rx + 1.6; sc.sprite(P, PP, (x, np.sqrt(100 - (x - 6) ** 2) - 9), PV); shots.append((lab, sc.image()))
    W = shots[0][1].width; sheet = Image.new('RGB', (W * 2 + 72, shots[0][1].height + 100), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '终点星球', font=font, fill=(255, 255, 255))
    for k, (lab, im) in enumerate(shots): d.text((24 + k * (W + 24), 60), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k * (W + 24), 88))
    sheet.save(os.path.join(V5, 'planet_ai_preview.png')); print('rose', rose)

if __name__ == '__main__': main()
