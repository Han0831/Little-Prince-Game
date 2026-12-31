#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
终点星球 v5:按地面的像素格(1 像素 = 1 美术像素 = 1/38 单位)搭出来,和地面同一套像素大小和配色。
  表面 = 照地面顶面画平涂底色和稀疏的坑;按光从左上分档打暗;不描边。
  玻璃罩玫瑰 = jar_gen_02 还原到它的像素格(不缩放),罩里透明,放在顶上正中,底座压在表面上。
输出 v5/planet_v5.png + planet_v5.json(38 像素/单位、圆心、半径、玫瑰位置)。
"""
import os, json, importlib.util
import numpy as np
from PIL import Image
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('p2', os.path.join(HERE, 'planet_lever2.py')); p2 = importlib.util.module_from_spec(spec); spec.loader.exec_module(p2)
it, c, g = p2.it, p2.c, p2.g
ART, R = 38, 380
W, H = 2 * R + 60, 2 * R + 150; CX, CY = W // 2, H - R - 30

def grid_restore(name, mask=None, colors=24):
    """找原图的像素格(5~9 px),按格取色还原成 1 像素 = 1 美术像素。"""
    rgb = g.load(name); best = None
    for q in (5, 6, 7, 8, 9):
        g.Q = q; py, px = g.best_phase(rgb); sub = rgb[py:, px:]; h, w = sub.shape[0] // q, sub.shape[1] // q
        v = sub[:h * q, :w * q].reshape(h, q, w, q, 3).astype(float).var(axis=(1, 3)).mean()
        if best is None or v < best[0]: best = (v, q)
    g.Q = best[1]; a = g.quantize(rgb, mask if mask is not None else np.ones(rgb.shape[:2], bool), colors); g.Q = 6
    a[..., 3] = np.where(a[..., 3] > 0, 255, 0); return a, best[1]

# 地面顶面那套颜色(从 ground.png 按 6 像素一格取出来的):亮 → 暗
TONES = np.array([(198, 166, 175), (178, 148, 165), (167, 139, 159), (146, 120, 144), (124, 98, 126), (102, 77, 106), (82, 61, 88)], np.uint8)

def planet():
    """表面照地面顶面画:大片平涂底色 + 稀疏的坑(坑里暗一档、左上内沿再暗、右下外沿亮一档),按左上光分档变暗,没有描边。"""
    Y, X = np.mgrid[0:H, 0:W]; dx, dy = X + .5 - CX, Y + .5 - CY; r = np.hypot(dx, dy)
    rng = np.random.default_rng(7)
    sil = r <= R
    for ang in rng.uniform(25, 335, 14):                                      # 顶上正中放玻璃罩,不起伏                                      # 边上几处小起伏,和地面边缘一样不是完美圆
        a = np.radians(ang); br = rng.integers(4, 9); bx, by = CX + (R - 2) * np.sin(a), CY - (R - 2) * np.cos(a)
        sil |= np.hypot(X + .5 - bx, Y + .5 - by) <= br
    nz = np.sqrt(np.clip(1 - (np.minimum(r, R) / R) ** 2, 0, 1)); Lv = np.array([-.45, -.6, .66]); Lv /= np.linalg.norm(Lv)
    lit = np.minimum(dx, R) / R * Lv[0] + np.minimum(dy, R) / R * Lv[1] + nz * Lv[2]
    lit = lit + nd.gaussian_filter(rng.standard_normal((H, W)), 9) * 1.6           # 分档的边弯弯曲曲,像地面石头上的斑驳
    lvl = 5 - np.digitize(lit, [.15, .42, .7, .95])                          # 1 … 5;0 只留给迎光的坑沿和杂点
    # 底色上撒一些一两个像素的杂点(地面顶面也有),只在同一档里上下差一级
    speck = nd.binary_dilation(rng.random((H, W)) < .012, np.ones((1, 2), bool))
    lvl = lvl + speck * rng.choice([-1, 1], (H, W))
    # 坑:圆心在面上随机,越靠边越扁(球面透视)
    for _ in range(320):
        while True:
            px, py = rng.uniform(CX - R, CX + R), rng.uniform(CY - R, CY + R)
            if np.hypot(px - CX, py - CY) < R - 30: break
        cr = rng.choice([3, 4, 5, 6, 8, 11, 15], p=[.26, .24, .18, .13, .1, .06, .03])
        ux, uy = (px - CX), (py - CY); d = np.hypot(ux, uy) + 1e-6; ux, uy = ux / d, uy / d
        squash = max(.35, np.sqrt(1 - (d / R) ** 2))
        x0, x1, y0, y1 = int(px - cr - 3), int(px + cr + 4), int(py - cr - 3), int(py + cr + 4)
        sy, sx = slice(y0, y1), slice(x0, x1); qx, qy = X[sy, sx] + .5 - px, Y[sy, sx] + .5 - py
        rad, tan = qx * ux + qy * uy, -qx * uy + qy * ux
        e = np.hypot(rad / squash, tan) / cr                                 # 1 = 坑边
        inside, lip = e <= 1, (e > 1) & (e <= 1 + 1.6 / cr)
        side = (qx * .6 + qy * .8) / cr                                      # 负 = 左上
        L = lvl[sy, sx]
        L[inside] += 1                                                       # 坑底暗一档
        L[inside & (e > .55) & (side < -.15)] += 1                            # 左上内壁背光,再暗一档
        L[lip & (side > .1)] -= 1                                             # 右下外沿迎光,亮一档
        if cr >= 8: L[inside & (e > .7) & (side > .35)] -= 1                  # 大坑右下内壁有一条亮边
    lvl = np.clip(lvl, 0, len(TONES) - 1)
    out = np.zeros((H, W, 4), np.uint8); out[sil, :3] = TONES[lvl[sil]]; out[sil, 3] = 255
    return out, sil

def jar():
    rgb = g.load('jar_gen_02.png'); mask = g.cutout(rgb)
    a, q = grid_restore('jar_gen_02.png', mask, 28)
    ys, xs = np.nonzero(a[..., 3]); a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    bg = np.array([20, 26, 58]); near_bg = np.abs(a[..., :3].astype(int) - bg).sum(-1) < 45
    interior = near_bg & (a[..., 3] > 0); a[interior, :3] = (150, 185, 220); a[interior, 3] = 60     # 罩里:很淡的玻璃
    return a, q

def main():
    out, sil = planet()
    j, q = jar(); jh, jw = j.shape[:2]
    top = np.flatnonzero(sil[:, CX])[0]                                     # 星球顶(描边那一行)
    x0, y0 = CX - jw // 2, top + 1 - jh                                     # 罩底压进表面 1 像素
    reg = out[y0:y0 + jh, x0:x0 + jw]; op = j[..., 3] == 255; reg[op] = j[op]
    soft = (j[..., 3] > 0) & ~op; reg[soft & (reg[..., 3] == 0)] = j[soft & (reg[..., 3] == 0)]
    # 底座:沿表面一圈浅蓝玻璃,两头深色描边
    for x in range(x0 - 2, x0 + jw + 2):
        t_ = np.flatnonzero(sil[:, x])[0]
        out[t_ - 2, x] = (196, 226, 246, 255); out[t_ - 1, x] = (140, 178, 220, 255)
    Image.fromarray(out).save(os.path.join(V5, 'planet_v5.png'))
    json.dump(dict(pixels=ART, centre=[CX, CY], radius=R, size=[W, H], roseOffsetPixels=0.0, jarGrid=q), open(os.path.join(V5, 'planet_v5.json'), 'w'))
    print('planet', W, H, 'jar', jw, jh, 'grid', q)

if __name__ == '__main__': main()
