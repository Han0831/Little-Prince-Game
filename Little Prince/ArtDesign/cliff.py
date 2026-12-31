#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
悬崖侧壁:地面裸露在外的竖直侧面用棱角岩块(cliff_gen_01.png),不再是一颗颗圆石。
  · 侧壁贴图:量化到门的像素格、换成门的石头颜色、上下无缝;靠里的边沿岩缝切开,和正面圆石岩壁咬合。
    贴图朝左(用于地面左端);右端镜像后再暗一档(背光面)。
  · 颜色统一:岩壁、深层岩体、侧壁同一套颜色,往下统一按深度乘 depth_shade(d)。
  · 只贴裸露的部分:旁边紧挨着另一段地面时,侧壁只贴到那段地面的高度。
输出 v5/cliff_v2.png、v5/cliff.json、v5/cliff_preview.png。
"""
import json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
import importlib.util

HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('g', os.path.join(HERE, 'ground_v2.py')); g = importlib.util.module_from_spec(spec); spec.loader.exec_module(g)
c, PPU, Q = g.c, g.PPU, g.Q
ART = Q / PPU
RIGHT_SHADE = .82          # 右端断面背光
DEPTH = (.8, 8.0, .70)     # 行走线以下 0.8 单位开始变暗,到 8 单位处为 0.70,再往下不变

def depth_shade(d):
    a, b, lo = DEPTH; return np.where(d <= a, 1.0, np.where(d >= b, lo, 1 - (1 - lo) * (d - a) / (b - a)))

def build_cliff(overlap=24):
    rgb = g.load('cliff_gen_01.png'); a = g.door_colors(g.quantize(rgb, g.cutout(rgb)))
    xs = np.flatnonzero((a[..., 3] > 0).any(0)); a = a[:, xs.min():xs.max() + 1]
    # 竖向无缝:转置后按横向做
    T = np.ascontiguousarray(a.transpose(1, 0, 2)); L = T.shape[1] - overlap - 4
    T = g.wrap_x(T, 2, L, overlap); a = np.ascontiguousarray(T.transpose(1, 0, 2))
    # 靠里的边(右边)沿最暗的竖向路径(岩缝)切开
    band = 12; W = a.shape[1]; strip = a[:, W - band:]
    cut = g.seam_cols(c.lum(strip) ** 1.5)
    for r, k in enumerate(cut): a[r, W - band + k + 1:] = 0
    return a

def main():
    cl = build_cliff(); Image.fromarray(g.up(cl)).save(os.path.join(V5, 'cliff_v2.png'))
    meta = dict(size=[cl.shape[1] * Q, cl.shape[0] * Q], ppu=PPU, rightShade=RIGHT_SHADE, depth=DEPTH,
                note='朝左;外沿为参差岩石轮廓,右沿已沿岩缝切开;上下无缝。顶端从地面顶面前沿下方开始(LIP+6 行)')
    json.dump(meta, open(os.path.join(V5, 'cliff.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    preview(); print(meta)

# ---------------------------------------------------------------- 预览
M = json.load(open(os.path.join(V5, 'manifest.json'), encoding='utf-8'))
LIP = 102

def platforms_scene(sc, G, Fi, CL, plats, new=True):
    """plats: [(x0, x1, top)]。先画所有深层岩体,再画地面条带,最后画侧壁。"""
    gm = M['ground']; walk = gm['walk_row']; wx, wy = sc.wx, sc.wy
    for x0, x1, y in plats:
        if new:   # 不缩边,侧壁会盖住裸露的部分;相邻两段的深层岩体按世界坐标对齐,直接连在一起
            m = (wx >= x0) & (wx < x1) & (wy < y - .9)
            u = ((wx * PPU) % Fi.shape[1]).astype(int); v = ((-wy * PPU) % Fi.shape[0]).astype(int)
            sc.img[m] = (Fi[v, u, :3] / 255 * depth_shade(y - wy)[..., None])[m]
        else: g.fill_below(sc, Fi, x0 + .35, x1 - .35, y - .9)
    for x0, x1, y in plats:
        before = sc.img.copy(); g.span(sc, G, walk, x0, x1, y, gm['cap_px'], gm['seam_px'], gm['tile_px'])
        if new:
            ch = sc.img != before; k = ch.any(-1)
            sc.img[k] = sc.img[k] * depth_shade(y - wy)[k][:, None]
    if not new: return
    H, W = CL.shape[:2]; top_off = (LIP + 6 - walk) / PPU
    for i, (x0, x1, y) in enumerate(plats):
        for side in (0, 1):
            ex = x0 if side == 0 else x1
            nb = [p for j, p in enumerate(plats) if j != i and (abs(p[1] - ex) < .05 if side == 0 else abs(p[0] - ex) < .05)]
            bottom = (max(p[2] for p in nb) if nb else -1e9)
            if bottom >= y: continue                                   # 旁边更高:这一面被挡住
            top = y - top_off
            lx = (wx - ex) * PPU if side == 0 else (ex - wx) * PPU     # 从断面向里量的像素
            m = (lx >= -3 * Q) & (lx < W - 3 * Q) & (wy < top) & (wy > bottom - .35)
            u = np.clip((lx + 3 * Q).astype(int), 0, W - 1); v = (((top - wy) * PPU) % H).astype(int)
            p = CL[v, u]; k = m & (p[..., 3] > 0)
            shade = depth_shade(y - wy) * (1 if side == 0 else RIGHT_SHADE)
            sc.img[k] = (p[..., :3] / 255 * shade[..., None])[k]

def preview():
    G = np.array(Image.open(os.path.join(V5, 'ground_v2.png'))); Fi = np.array(Image.open(os.path.join(V5, 'fill_v2.png')))
    CL = np.array(Image.open(os.path.join(V5, 'cliff_v2.png')))
    plats = [(-6, 4, 0), (7, 10, 0.75), (10, 13, 1.5), (13, 16, 2.25), (16, 26, 3.0)]
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    shots = []
    for new in (False, True):
        sc = c.Scene(56, -6.5, 26.5, -7, 5.5); platforms_scene(sc, G, Fi, CL, plats, new); shots.append(sc.image())
    zoom = []
    for new in (False, True):
        sc = c.Scene(150, 1.2, 8.2, -4.2, 2.2); platforms_scene(sc, G, Fi, CL, plats, new); zoom.append(sc.image())
    Wd = shots[0].width + 48; sheet = Image.new('RGB', (Wd, shots[0].height * 2 + zoom[0].height + 230), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '裸露竖面改成悬崖岩壁 + 岩壁/深层岩体颜色统一:上 = 现在   中 = 改后   下 = 改后放大(左端头、断崖、台阶侧面)', font=font, fill=(255, 255, 255))
    y = 60
    for im, lab in ((shots[0], '现在'), (shots[1], '改后')):
        sheet.paste(im, (24, y)); d.text((30, y + 4), lab, font=small, fill=(255, 230, 150)); y += im.height + 20
    sheet.paste(zoom[1], (24, y)); d.text((30, y + 4), '改后 · 放大', font=small, fill=(255, 230, 150))
    sheet.save(os.path.join(V5, 'cliff_preview.png'))

if __name__ == '__main__': main()
