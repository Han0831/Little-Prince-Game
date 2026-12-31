#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
拉杆按地面的像素格(1 像素 = 1/38 单位)重做:
  底座 = 直接从深层岩体贴图里取一块圆月岩(按美术像素采样,所以像素和地面完全一样),顶上一个石轮;
  手柄 = 按同一像素格画的石杆 + 圆头,缠一条藤蔓,顶上一朵地面里的小玫瑰。
输出 v5/lever_px/{base,handle}.png(38 像素/单位)和 lever.json(原点、转轴)。
"""
import os, json, importlib.util
import numpy as np
from PIL import Image
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'v5', 'lever_px'); os.makedirs(OUT, exist_ok=True)
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g = it.c, it.g
INK = np.array([44, 23, 51, 255], np.uint8)

def art(a): return a[3::6, 3::6].copy()                                 # 228 像素/单位 → 每个美术像素取中心

def rock():
    f = art(it.FI); L = c.lum(f); stone = L > 70
    lab, n = nd.label(nd.binary_erosion(stone)); best = None
    for i, sl in enumerate(nd.find_objects(lab)):
        k = lab[sl] == i + 1; h, w = k.shape; area = k.sum()
        if not (18 <= w <= 30 and 14 <= h <= 24 and area > .62 * h * w): continue
        if sl[0].start < 2 or sl[1].start < 2 or sl[0].stop > f.shape[0] - 2 or sl[1].stop > f.shape[1] - 2: continue
        score = abs(w - 25) + abs(h - 19)
        if best is None or score < best[0]: best = (score, sl, k)
    _, sl, k = best
    k = nd.binary_dilation(k, iterations=1); pad = (slice(sl[0].start - 1, sl[0].stop + 1), slice(sl[1].start - 1, sl[1].stop + 1))
    m = np.zeros((k.shape[0] + 2, k.shape[1] + 2), bool); m[1:-1, 1:-1] = k
    out = np.zeros(m.shape + (4,), np.uint8); out[m, :3] = f[pad][m, :3]; out[m, 3] = 255
    edge = m & ~nd.binary_erosion(m); out[edge] = INK; return out

def disc(img, cx, cy, r, stone, hole=0, crater=None):
    """像素圆:1 像素描边,左上亮、右下暗,可带中心孔或一个小坑。stone = [暗, 中, 亮, 高光]。"""
    H, W = img.shape[:2]; Y, X = np.mgrid[0:H, 0:W] + .5; dx, dy = X - cx, Y - cy; d = np.hypot(dx, dy)
    m = d <= r; edge = m & ~nd.binary_erosion(m)                          # 干净的像素圆:描边只取最外一圈
    inner = m & ~edge; img[inner] = stone[1]
    img[inner & (dx + dy < -r * .55)] = stone[2]; img[inner & (dx + dy < -r * .95) & ~nd.binary_erosion(m, iterations=2)] = stone[3]
    img[inner & (dx + dy > r * .7)] = stone[0]; img[edge] = INK
    if hole: img[d <= hole] = INK; img[(d > hole) & (d <= hole + 1) & (dx + dy > 0)] = stone[2]
    if crater is not None: img[np.hypot(X - crater[0], Y - crater[1]) <= 1] = stone[0]

def handle(stone):
    """竖直的石杆,底端是转轴。杆身 7 像素宽,顶上圆头,一条藤蔓贴着杆身绕上去。"""
    W, H = 17, 38; h = np.zeros((H, W, 4), np.uint8); cx = W // 2
    for y in range(9, H - 1):
        h[y, cx - 3] = INK; h[y, cx - 2] = stone[3]; h[y, cx - 1] = stone[2]; h[y, cx] = stone[1]; h[y, cx + 1] = stone[1]; h[y, cx + 2] = stone[0]; h[y, cx + 3] = INK
    for y, x in ((16, cx), (23, cx + 1), (30, cx)): h[y, x] = stone[0]; h[y, x - 1] = stone[0]; h[y + 1, x] = stone[2]
    disc(h, cx + .5, 6.5, 5.6, stone)                                     # 5.6:四个方向不长出单像素的尖
    dark, mid, light = (np.array(v + [255], np.uint8) for v in ([36, 76, 34], [79, 138, 53], [140, 198, 87]))
    pts = [(H - 3, cx - 2), (H - 6, cx), (H - 9, cx + 2), (H - 12, cx + 1), (H - 15, cx - 1), (H - 18, cx - 2), (H - 21, cx), (H - 24, cx + 2), (H - 27, cx + 1), (14, cx + 3)]
    for (y0, x0), (y1, x1) in zip(pts, pts[1:]):
        for t in np.linspace(0, 1, 6): h[int(round(y0 + (y1 - y0) * t)), int(round(x0 + (x1 - x0) * t))] = mid
    for y, x in ((H - 11, cx + 2), (H - 20, cx - 2), (H - 27, cx + 2)):    # 叶子贴在杆身上,不伸到外面
        h[y, x] = light; h[y - 1, x] = mid
    rose = np.array([[0, 1, 1, 1, 0], [1, 2, 3, 2, 1], [1, 3, 2, 2, 1], [1, 2, 2, 2, 1], [0, 1, 1, 1, 0]])
    cols = {1: np.array([122, 20, 48, 255], np.uint8), 2: np.array([196, 31, 57, 255], np.uint8), 3: np.array([250, 122, 114, 255], np.uint8)}
    for (yy, xx), v in np.ndenumerate(rose):
        if v: h[10 + yy, cx + 2 + xx] = cols[v]
    return h, (cx + .5, H - 1.5)

def main():
    base = rock(); bh, bw = base.shape[:2]
    lut = c.door_stone_lut(); stone = [np.r_[np.clip(lut[v], 0, 255).astype(np.uint8), 255] for v in (90, 120, 150, 185)]
    hub_x, hub_y = bw / 2, 6.5                                            # 石轮在岩石上沿
    big = np.zeros((bh + 4, bw, 4), np.uint8); big[4:] = base; base = big
    disc(base, hub_x, hub_y + 4, 5.5, stone, hole=1.5)
    hd, pivot = handle(stone)
    origin = (bw / 2, bh + 4 - 7)                                         # 拉杆原点(地面线):岩石下面 7 像素藏在地面后面
    Image.fromarray(base).save(os.path.join(OUT, 'base.png')); Image.fromarray(hd).save(os.path.join(OUT, 'handle.png'))
    json.dump(dict(ppu=38, origin=origin, pivot=pivot, hub=(hub_x, hub_y + 4)), open(os.path.join(OUT, 'lever.json'), 'w'))
    print(base.shape, hd.shape, origin, pivot)

if __name__ == '__main__': main()
