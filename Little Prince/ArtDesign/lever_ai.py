#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""lever_gen_03:按它自己的像素格还原(1 像素 = 1 美术像素 = 1/38 单位),切成底座(两块岩石 + 石轮)和手柄(石杆 + 圆头 + 藤蔓玫瑰)。"""
import os, json, importlib.util
import numpy as np
from PIL import Image
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'v5', 'lever_ai'); os.makedirs(OUT, exist_ok=True)
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g = it.c, it.g

def main():
    rgb = g.load('lever_gen_03.png'); mask = g.cutout(rgb)
    best = None
    for q in (6, 7, 8, 9):                                                # 找原图的像素格大小
        g.Q = q; py, px = g.best_phase(rgb); sub = rgb[py:, px:]; h, w = sub.shape[0] // q, sub.shape[1] // q
        v = sub[:h * q, :w * q].reshape(h, q, w, q, 3).astype(float).var(axis=(1, 3)).mean()
        if best is None or v < best[0]: best = (v, q)
    g.Q = best[1]; a = g.door_colors(g.quantize(rgb, mask, 28)); g.Q = 6           # 石头换成门/地面的石色
    ys, xs = np.nonzero(a[..., 3]); a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    # 石轮:中心的深色孔 → 圆心;半径取到它外圈描边
    L = c.lum(a); H, W = L.shape; hole = (L < 60) & (a[..., 3] > 0); hole[:H // 3] = False; hole[int(H * .8):] = False
    hole[:, :W // 4] = False; hole[:, int(W * .7):] = False
    lab, n = nd.label(hole); k = max(range(1, n + 1), key=lambda i: (lab == i).sum()); hy, hx = nd.center_of_mass(lab == k)
    Y, X = np.mgrid[0:H, 0:W]; m = a[..., 3] > 0
    # 手柄沿"石轮中心 → 圆头中心"这条轴:轴两侧 3 像素以内是石杆,圆头附近一圈是圆头,轴附近的藤蔓玫瑰也算手柄
    dist = np.hypot(X - hx, Y - hy); far = m & (dist > .8 * dist[m].max()); ky, kx = nd.center_of_mass(far)
    d = np.array([kx - hx, ky - hy]); length = np.linalg.norm(d); d /= length
    t = (X - hx) * d[0] + (Y - hy) * d[1]; e = np.abs(-(X - hx) * d[1] + (Y - hy) * d[0])
    plants = g.plant_mask(a[..., :3].astype(int)) & m
    keep = m & (t > 2) & (dist > 6) & ((e <= 3.2) | (np.hypot(X - kx, Y - ky) <= 7) | (plants & (e <= 9)))
    lab4, n4 = nd.label(keep, structure=np.ones((3, 3))); sizes = np.bincount(lab4.ravel()); keep &= sizes[lab4] >= 6   # 去掉碎像素
    handle = np.zeros_like(a); handle[keep] = a[keep]; base = a.copy(); base[keep & (t > 6.5)] = 0   # 石轮那一截留在底座上,盖住杆根
    bm = base[..., 3] > 0                                                   # 底座上残留的石杆碎边:去掉细线和孤立点
    thin = bm & (nd.convolve(bm.astype(int), np.ones((3, 3)), mode='constant') < 4); bm &= ~thin
    lab3, n3 = nd.label(bm, structure=np.ones((3, 3))); bm = lab3 == np.argmax(np.bincount(lab3.ravel())[1:]) + 1
    base[~bm] = 0
    ground = H + 3                                                          # 地面顶面带会挡住底座最下面一截
    Image.fromarray(base).save(os.path.join(OUT, 'base.png')); Image.fromarray(handle).save(os.path.join(OUT, 'handle.png'))
    json.dump(dict(ppu=38, grid=best[1], origin=[W / 2, ground], pivot=[float(hx), float(hy)], size=[W, H]), open(os.path.join(OUT, 'lever.json'), 'w'))
    print('grid', best[1], 'size', W, H, 'pivot', round(hx, 1), round(hy, 1))

if __name__ == '__main__': main()
