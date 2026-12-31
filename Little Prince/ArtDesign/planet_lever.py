#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
终点星球按地面/门的风格重做(planet_gen_01.png),拉杆融进地面。出预览 v5/planet_lever_preview.png。
星球贴图保持原来的布局:1254x1254、42 像素/单位、圆心 (623,705)、半径 420,碰撞和登陆动画不用改。
"""
import os, json, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
spec = importlib.util.spec_from_file_location('pg', os.path.join(HERE, 'plate_ground.py')); pg = importlib.util.module_from_spec(spec); spec.loader.exec_module(pg)
c, g = it.c, it.g
CANVAS, CENTRE, RADIUS, PLANET_PPU = 1254, (623, 705), 420, 42       # 旧星球贴图的布局(对比用)
ART_PPU = 38                                                            # 新星球:1 个像素 = 门/地面的 1 个美术像素
NW, NH, NC = 860, 980, (430, 540)                                       # 新贴图尺寸、圆心
R_UNITS, ROSE_UNITS, JAR_UNITS = 10.0, -93 / 42, 3.2                    # 半径、玫瑰相对圆心的横向位置(与原关卡一致)、钟罩高度

def planet_from_ground():
    """星球 = 地面贴图沿圆弧弯成一圈(顶面 + 岩壁),里面用深层岩体填满;全部按美术像素采样,所以石头和像素大小与地面一致。"""
    GT, FI, gm = it.GT, it.FI, it.GM; P = g.PPU; Ht, Wt = GT.shape[:2]
    Y, X = np.mgrid[0:NH, 0:NW]; dx = (X + .5 - NC[0]) / ART_PPU; dy = (NC[1] - (Y + .5)) / ART_PPU
    r = np.hypot(dx, dy); th = np.arctan2(dx, dy); d = R_UNITS - r
    tiles = 16; arc = (th + np.pi) / (2 * np.pi) * tiles * gm['tile_px']             # 圆周正好 16 个中段,首尾相接
    tx = (gm['cap_px'] + gm['seam_px'] + (arc % gm['tile_px'])).astype(int); ty = (gm['walk_row'] + d * P).astype(int)
    out = np.zeros((NH, NW, 4), np.uint8)
    inside = d > .3
    fu = ((dx * P) % FI.shape[1]).astype(int); fv = ((-dy * P) % FI.shape[0]).astype(int)
    out[inside, :3] = FI[fv, fu, :3][inside]; out[inside, 3] = 255
    ok = (ty >= 0) & (ty < Ht); px = GT[np.clip(ty, 0, Ht - 1), np.clip(tx, 0, Wt - 1)]
    k = ok & (px[..., 3] > 0); out[k, :3] = px[k, :3]; out[k, 3] = 255
    shade = np.where(d <= .8, 1.0, np.where(d >= 8, .7, 1 - .3 * (d - .8) / 7.2))     # 与关卡里同样按深度变暗
    nx, ny = dx / np.maximum(r, 1e-6), dy / np.maximum(r, 1e-6)
    side = np.floor(np.clip(.6 * nx - .8 * ny, 0, 1) * 3) / 3                           # 背光的右下方分三档再暗一点
    shade = shade * (1 - .12 * side)
    m = out[..., 3] > 0; out[m, :3] = np.clip(out[m, :3] * shade[m][:, None], 0, 255).astype(np.uint8)
    return out

def bell_jar():
    rgb = g.load('belljar_gen_01.png'); mask = g.cutout(rgb); ys, xs = np.nonzero(mask)
    rgb, mask = rgb[ys.min():ys.max() + 1, xs.min():xs.max() + 1], mask[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    h = int(round(JAR_UNITS * ART_PPU)); w = int(round(rgb.shape[1] * h / rgb.shape[0]))
    a = np.zeros(rgb.shape[:2] + (4,), np.uint8); a[..., :3] = rgb; a[..., 3] = np.where(mask, 255, 0)
    a = np.array(Image.fromarray(a).resize((w, h), Image.LANCZOS)); m = a[..., 3] >= 128
    pal = Image.fromarray(a[..., :3]).quantize(colors=28, method=Image.Quantize.MEDIANCUT).convert('RGB'); a[..., :3] = np.array(pal)
    rr, gg, bb = [a[..., i].astype(int) for i in range(3)]; L = c.lum(a)
    glass = m & (bb > rr + 18) & (bb > 120) & (L < 215)
    a[..., 3] = np.where(m, np.where(glass, 140, 255), 0); return a

def planet():
    out = planet_from_ground(); jar = bell_jar(); jh, jw = jar.shape[:2]
    jx = NC[0] + ROSE_UNITS * ART_PPU; base = NC[1] - np.sqrt(R_UNITS ** 2 - ROSE_UNITS ** 2) * ART_PPU + 4
    x0, y0 = int(round(jx - jw / 2)), int(round(base - jh)); reg = out[y0:y0 + jh, x0:x0 + jw]
    op = jar[..., 3] == 255; reg[op] = jar[op]
    gl = (jar[..., 3] > 0) & ~op; a = gl.astype(float)[..., None] * 140 / 255
    under = reg[..., :3].astype(float); under[reg[..., 3] == 0] = 0
    blended = (jar[..., :3] * a + under * (1 - a)).astype(np.uint8)
    keep_alpha = np.where(reg[..., 3] > 0, 255, 140); reg[gl, :3] = blended[gl]; reg[gl, 3] = keep_alpha[gl]
    return out, ROSE_UNITS * ART_PPU

def planet_old():
    rgb = g.load('planet_gen_01.png'); mask = g.cutout(rgb)
    r, gg, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    glass = mask & (b > r + 25) & (b > 110)                              # 钟罩的玻璃
    glass = nd.binary_closing(glass, iterations=2) & mask
    # 圆:用每个方向上最远的岩石边界拟合(去掉钟罩、草和藤蔓伸出去的部分)
    body = mask & ~nd.binary_dilation(glass, iterations=8)
    body = nd.binary_opening(body, iterations=6); lab, n = nd.label(body); body = lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1
    ys, xs = np.nonzero(body); cy, cx = ys.mean(), xs.mean()
    ang = np.arctan2(ys - cy, xs - cx); dist = np.hypot(ys - cy, xs - cx)
    bins = np.digitize(ang, np.linspace(-np.pi, np.pi, 73)); radius = np.median([dist[bins == k].max() for k in range(1, 73) if (bins == k).any()])
    # 缩放到半径 420、放到原来的圆心
    s = RADIUS / radius; size = (int(round(rgb.shape[1] * s)), int(round(rgb.shape[0] * s)))
    rgba = np.zeros(rgb.shape[:2] + (4,), np.uint8); rgba[..., :3] = rgb; rgba[..., 3] = np.where(mask, 255, 0)
    big = np.array(Image.fromarray(rgba).resize(size, Image.LANCZOS)); gm = np.array(Image.fromarray((glass * 255).astype(np.uint8)).resize(size, Image.NEAREST)) > 127
    out = np.zeros((CANVAS, CANVAS, 4), np.uint8); ox, oy = int(round(CENTRE[0] - cx * s)), int(round(CENTRE[1] - cy * s))
    y0, x0 = max(0, oy), max(0, ox); y1, x1 = min(CANVAS, oy + size[1]), min(CANVAS, ox + size[0])
    out[y0:y1, x0:x1] = big[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    G = np.zeros((CANVAS, CANVAS), bool); G[y0:y1, x0:x1] = gm[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    a = out[..., 3] >= 128; out[..., 3] = np.where(a, 255, 0); out[~a, :3] = 0
    # 石头换成门的石色(和地面同一套);藤蔓、玫瑰、玻璃不动;压色板让边缘干净
    stone = np.zeros_like(out); stone[a] = out[a]
    col = g.door_colors(np.concatenate([stone[..., :3], np.where(a & ~G, 255, np.where(a, 254, 0))[..., None]], -1).astype(np.uint8))
    plants = g.plant_mask(out[..., :3].astype(int)) & a; col[plants, :3] = out[plants, :3]
    pal = Image.fromarray(col[..., :3]).quantize(colors=40, method=Image.Quantize.MEDIANCUT).convert('RGB'); col[..., :3] = np.where(a[..., None], np.array(pal), 0)
    col[G & a, 3] = 150                                                  # 玻璃半透明,能看到里面的玫瑰
    rose = a & G & (out[..., 0] > out[..., 2] + 40); col[rose, 3] = 255
    gy, gx = np.nonzero(G); rose_offset = float(gx.mean() - CENTRE[0]) if len(gx) else -93
    return col, rose_offset

def lever_no_cracks(base):
    """去掉拉杆底座两侧画在地上的细裂缝:只保留底座主体(细线开运算后就断开了)。"""
    a = base.copy(); m = a[..., 3] > 0; H = m.shape[0]
    body = nd.binary_opening(m, iterations=9); lab, n = nd.label(body); body = lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1
    body = nd.binary_dilation(body, iterations=9) & m
    low = np.zeros_like(m); low[int(c.LEVER_ORIGIN[1] - 160):] = True
    drop = m & low & ~body; a[drop] = 0; return a

def lever_scene(w, ox, new):
    k = w.k; sc = w.sc; settle = .05 if new else 0
    base, handle = k.lev['base'], k.lev['handle']
    if new: base, handle = pg.recolour(lever_no_cracks(base)), pg.recolour(handle)
    pw = ((c.LEVER_PIVOT[0] - c.LEVER_ORIGIN[0]) / c.LEVER_PPU, (c.LEVER_ORIGIN[1] - c.LEVER_PIVOT[1]) / c.LEVER_PPU)
    if new: sc.sprite(c.contact_shadow(base, c.LEVER_PPU, c.LEVER_ORIGIN), c.LEVER_PPU, (ox, -settle), c.LEVER_ORIGIN, blend=True)
    sc.sprite(handle, c.LEVER_PPU, (ox + pw[0], pw[1] - settle), c.LEVER_PIVOT)
    sc.sprite(it.ao(base, c.LEVER_PPU, c.LEVER_ORIGIN[1]) if new else base, c.LEVER_PPU, (ox, -settle), c.LEVER_ORIGIN)
    if new: w.lip(ox - .72, ox + .7, .2, 5)                            # 一整个低土包压住底座的底边和两侧的裂缝
    else: w.lip(ox - .70, ox + .56, .14, 5)

def main():
    kit = it.Kit(); P, PP, PV = kit.P; fox = np.array(Image.open(os.path.join(it.c.ASSETS, 'Art', 'Characters', 'Pixel Fox Running Animation.png')).convert('RGBA'))
    old = np.array(Image.open(os.path.join(it.c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    new, rose = planet(); Image.fromarray(new).save(os.path.join(V5, 'planet_v2.png'))
    json.dump(dict(pixels=ART_PPU, centre=NC, size=[NW, NH], roseOffsetPixels=rose), open(os.path.join(V5, 'planet_v2.json'), 'w'))
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    shots = []
    for lab, tex, ppu, cen in (('星球 · 现在', old, PLANET_PPU, CENTRE), ('星球 · 改后', new, ART_PPU, NC)):
        sc = c.Scene(48, -8, 14, -4.5, 3.6)
        sc.sprite(tex, ppu, (6, -9), cen)                                    # 和关卡里一样:登陆后的星球顶部比终点平台高一点
        g.fill_below(sc, it.FI, -8, -.8, -.9); g.span(sc, it.GT, it.WALK, -9, -.45, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
        px_ = 6 + ROSE_UNITS + 1.6; sc.sprite(P, PP, (px_, np.sqrt(100 - (px_ - 6) ** 2) - 9), PV)
        shots.append((lab, sc.image()))
    full = c.Scene(30, -7, 19, -10.5, 4.2); full.sprite(new, ART_PPU, (6, -9), NC); g.fill_below(full, it.FI, -7, -.8, -.9)
    g.span(full, it.GT, it.WALK, -8, -.45, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px']); full.sprite(P, PP, (6 + ROSE_UNITS + 1.6, np.sqrt(100 - (ROSE_UNITS + 1.6) ** 2) - 9), PV)
    for lab, newl in (('拉杆 · 现在', False), ('拉杆 · 改后', True)):
        w = it.World(kit, 300, -1.6, 2.6, -.8, 1.5, -8, 20, True); lever_scene(w, 0, newl); shots.append((lab, w.sc.image()))
    W = max(s.width for _, s in shots); H = sum(s.height + 40 for _, s in shots) + 60
    sheet = Image.new('RGB', (W * 2 + 72, H // 2 + 120), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '终点星球按地面/门的风格重做;拉杆换成地面石色、压低、两侧土包', font=font, fill=(255, 255, 255)); y = 60
    for row in (shots[:2], shots[2:]):
        for k2, (lab, im) in enumerate(row):
            d.text((24 + k2 * (W + 24), y), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k2 * (W + 24), y + 28))
        y += max(im.height for _, im in row) + 48
    sheet.save(os.path.join(V5, 'planet_lever_preview.png')); full.image().save(os.path.join(V5, 'planet_full.png')); print(sheet.size, 'rose offset', rose)

if __name__ == '__main__': main()
