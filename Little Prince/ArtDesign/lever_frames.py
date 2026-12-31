#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""拉杆接进游戏用:底座去掉石轮上面残留的那条杆边;手柄按石轮圆心预先转好几帧(像素对齐,不在游戏里实时旋转,免得锯齿和碎点)。
读 v5/lever_ai/base.png、handle.png,写到 Assets/Levels/Level01/ArtV3/lever_base.png 和 lever_handle_00..04.png,外加 lever_frames.json。"""
import os, json
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(HERE, 'v5', 'lever_ai')
DST = os.path.join(HERE, '..', 'Assets', 'Levels', 'Level01', 'ArtV3')
HUB = (19.0, 27.0)                      # 石轮中心孔的中心(纹素边坐标,左上为原点)
WHEEL_TOP = 21                          # 石轮最上面一行;再往上底座里不该有东西
ANGLES = [0, -9, -18, -27, -35]         # 和 Unity 一样:负数 = 顺时针(往右拉下)
UP = 8                                  # 先放大 8 倍再转,再按格取最多的颜色缩回来(RotSprite 的简化做法)

def rotate(img, deg, hub):
    h, w = img.shape[:2]; big = img.repeat(UP, 0).repeat(UP, 1)
    S = 64; out = np.zeros((S, S, 4), np.uint8); oc = (S / 2, S / 2)       # 输出画布:中心孔放在正中
    t = np.radians(-deg)                                                     # 图像坐标 y 向下,顺时针在图上是正角
    Yb, Xb = np.mgrid[0:S * UP, 0:S * UP]; x = (Xb + .5) / UP - oc[0]; y = (Yb + .5) / UP - oc[1]
    sx = x * np.cos(t) + y * np.sin(t) + hub[0]; sy = -x * np.sin(t) + y * np.cos(t) + hub[1]
    ix, iy = np.floor(sx * UP).astype(int), np.floor(sy * UP).astype(int)
    ok = (ix >= 0) & (ix < w * UP) & (iy >= 0) & (iy < h * UP)
    rb = np.zeros((S * UP, S * UP, 4), np.uint8); rb[ok] = big[iy[ok], ix[ok]]
    blocks = rb.reshape(S, UP, S, UP, 4).transpose(0, 2, 1, 3, 4).reshape(S, S, UP * UP, 4)
    for yy in range(S):
        for xx in range(S):
            px = blocks[yy, xx]; opaque = px[px[:, 3] > 0]
            if len(opaque) * 2 < UP * UP: continue                          # 一半以上是空的就算空
            cols, n = np.unique(opaque, axis=0, return_counts=True); out[yy, xx] = cols[np.argmax(n)]
    return out, oc

def main():
    base = np.array(Image.open(os.path.join(SRC, 'base.png'))); hd = np.array(Image.open(os.path.join(SRC, 'handle.png')))
    base[:WHEEL_TOP] = 0
    Image.fromarray(base).save(os.path.join(DST, 'lever_base.png'))
    frames = [rotate(hd, a, HUB) for a in ANGLES]
    ys, xs = np.nonzero(np.any(np.stack([f[..., 3] for f, _ in frames]), 0))      # 所有帧共用一个裁剪框,中心孔位置不变
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    for k, (f, oc) in enumerate(frames): Image.fromarray(f[y0:y1, x0:x1]).save(os.path.join(DST, 'lever_handle_%02d.png' % k))
    pivot = [frames[0][1][0] - x0, frames[0][1][1] - y0]
    json.dump(dict(hub=HUB, angles=ANGLES, size=[int(x1 - x0), int(y1 - y0)], pivot=pivot), open(os.path.join(HERE, 'v5', 'lever_ai', 'lever_frames.json'), 'w'))
    print('frames', ANGLES, 'size', x1 - x0, y1 - y0, 'pivot', pivot)

if __name__ == '__main__': main()
