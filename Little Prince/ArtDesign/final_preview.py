#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""终点一段的预览:像素化拉杆(画在地面后面)、新星球 + 原来的玻璃罩玫瑰、缺口里的浮石台阶。"""
import os, json, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g = it.c, it.g
spec = importlib.util.spec_from_file_location('p2', os.path.join(HERE, 'planet_lever2.py')); p2 = importlib.util.module_from_spec(spec); spec.loader.exec_module(p2)
CENTRE, PPU_P = (623, 705), 42
STONES = [(0.55, 2.05, .35), (2.55, 3.95, .75)]          # 相对终点平台尽头:(左, 右, 顶面高度)
FL = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'ArtV3', 'floating.png')))

def planet_with_original_rose():
    """新星球(无钟罩)+ 原画的玻璃罩玫瑰:罩子扣在星球顶正中,星球表面就是罩子的地面。"""
    new = np.array(Image.open(os.path.join(V5, 'planet_ai.png'))); old = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    H, W = new.shape[:2]; Y, X = np.mgrid[0:H, 0:W]; r = np.hypot(X - CENTRE[0], Y - CENTRE[1]); out = new.copy()
    plant = lambda a: g.plant_mask(a[..., :3].astype(int)) | ((a[..., 0].astype(int) > a[..., 1].astype(int) + 50) & (a[..., 0] > 120))
    # 1) 星球顶上靠近正中的红玫瑰藤去掉(和罩子里的玫瑰挤在一起)
    pm = plant(out) & (out[..., 3] > 0) & (r > 395)
    lab5, n5 = nd.label(nd.binary_dilation(pm, iterations=5))
    for i in range(1, n5 + 1):
        part = lab5 == i; red = (part & (out[..., 0].astype(int) > out[..., 1].astype(int) + 60)).sum()
        if red > 6 and abs(np.nonzero(part)[1].mean() - CENTRE[0]) < 200: out[part & (r > 402)] = 0
    grass = (out[..., 1].astype(int) > out[..., 0].astype(int) + 10)
    out[(r > 404) & (np.abs(X - CENTRE[0]) < 260) & (Y < CENTRE[1]) & ~grass] = 0          # 藤蔓去掉后留下的描边碎线
    # 2) 原画里的玻璃罩:玻璃(偏蓝)、玫瑰(红绿);罩里的淡紫色土不要
    box = (Y >= 135) & (Y < 312) & (X >= 448) & (X < 612) & (old[..., 3] > 0) & (r > 395)
    Ro, Go, Bo = [old[..., k].astype(int) for k in range(3)]
    glass = box & (((Bo > Ro + 20) & (Go > Ro + 12)) | ((Ro + Go + Bo > 660) & (Bo >= Ro))) & ~plant(old); rose = box & plant(old)   # 玻璃偏蓝绿,加上白色高光;罩里的土是淡紫,不算   # 玻璃偏蓝绿;罩里的土是淡紫(G≈R),不算玻璃
    gy, gx = np.nonzero(glass); xl, xr, gbot = gx.min(), gx.max(), gy.max()
    ring = glass & (Y > gbot - 16) & (X > xl + 3) & (X < xr - 3)                # 玻璃底圈(会被星球挡住,不要)
    keep = (glass & ~ring) | rose
    # 3) 位置:罩子水平居中在星球顶;玫瑰茎底压进表面 3 像素
    solid = (out[..., 3] > 0) & ~plant(out)
    surf = lambda x: np.flatnonzero(solid[:, x])[0]
    move = CENTRE[0] - (xl + xr) // 2
    ry, rx = np.nonzero(rose); stem_bot = ry.max(); stem_x = int(np.median(rx[ry > stem_bot - 6]))
    shift = surf(stem_x + move) + 3 - stem_bot
    ky, kx = np.nonzero(keep)
    for y, x in zip(ky, kx):
        y2, x2 = y + shift, x + move
        if y2 < surf(x2): out[y2, x2] = old[y, x]                            # 表面以下的部分被星球挡住
    # 4) 两侧玻璃壁往下接到弧面
    for x in list(range(xl, xl + 4)) + list(range(xr - 3, xr + 1)):
        col = np.flatnonzero(glass[:, x] & ~ring[:, x])
        if not len(col): continue
        y_low = col.max(); c_ = old[y_low, x]
        for y2 in range(y_low + shift + 1, surf(x + move)): out[y2, x + move] = c_
    return out

def ground_end(sc, x1):
    g.fill_below(sc, it.FI, -40, x1 - .35, -.9)
    g.span(sc, it.GT, it.WALK, -40, x1, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])

def stones(sc, ox):
    m = it.M['floating']
    for a, b, top in STONES: g.span(sc, FL, m['walk_row'], ox + a, ox + b, top, m['cap_px'], m['seam_px'], m['tile_px'])

def lever(sc, ox, angle):
    meta = json.load(open(os.path.join(V5, 'lever_px', 'lever.json'))); base = np.array(Image.open(os.path.join(V5, 'lever_px', 'base.png'))); hd = np.array(Image.open(os.path.join(V5, 'lever_px', 'handle.png')))
    o, hub = meta['origin'], meta['hub']; pos = (ox + (hub[0] - o[0]) / 38, (o[1] - hub[1]) / 38)
    sc.sprite(hd, 38, pos, meta['pivot'], angle=angle); sc.sprite(base, 38, (ox, 0), o)

def main():
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/STHeiti Light.ttc', '/System/Library/Fonts/Hiragino Sans GB.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    kit = it.Kit(); P, PP, PV = kit.P
    pl = planet_with_original_rose(); Image.fromarray(pl).save(os.path.join(V5, 'planet_final.png'))
    shots = []
    for lab, ang in (('拉杆 · 静止', 0), ('拉杆 · 拉下 45°', -45)):
        sc = c.Scene(300, -1.6, 2.6, -.8, 1.7); g.fill_below(sc, it.FI, -8, 20, -.9); lever(sc, .3, ang)
        g.span(sc, it.GT, it.WALK, -8, 20, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px']); shots.append((lab, sc.image()))
    sc = c.Scene(48, -8, 21, -7, 5.0)
    sc.sprite(pl, PPU_P, (9, -9), CENTRE); ground_end(sc, 0); stones(sc, 0)
    sc.sprite(P, PP, (2.6 + .6, .75), PV)
    lv = c.Scene(1, 0, 1, 0, 1)
    big = sc.image()
    W = shots[0][1].width; sheet = Image.new('RGB', (max(W * 2 + 72, big.width + 48), shots[0][1].height + big.height + 170), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '拉杆按地面的像素大小重做;终点:浮石台阶 + 新星球 + 原来的玻璃罩玫瑰', font=font, fill=(255, 255, 255))
    for k, (lab, im) in enumerate(shots): d.text((24 + k * (W + 24), 60), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k * (W + 24), 88))
    y = 88 + shots[0][1].height + 30; d.text((24, y), '终点:平台尽头 → 两块浮石 → 星球(星球落下后浮石从下面升起来)', font=small, fill=(255, 230, 150)); sheet.paste(big, (24, y + 28))
    sheet.save(os.path.join(V5, 'final_preview.png')); print(sheet.size)

if __name__ == '__main__': main()
