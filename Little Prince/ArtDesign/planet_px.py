#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""终点星球:按地面的像素格(38 像素/单位)和月壤配色,程序化画一颗光滑带陨石坑的月球,顶上放玻璃罩玫瑰。"""
import os, json, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('p2', os.path.join(HERE, 'planet_lever2.py')); p2 = importlib.util.module_from_spec(spec); spec.loader.exec_module(p2)
it, c, g, pl = p2.it, p2.c, p2.g, p2.pl
NW, NH, NC, R, ART = p2.NW, p2.NH, p2.NC, p2.R, p2.ART
OUT = np.array([44, 23, 51])

def palette():
    lut = p2.surface_lut()
    return [np.clip(lut[v], 0, 255).astype(np.uint8) for v in (96, 118, 140, 160, 178, 196)]    # 暗 → 亮 6 档

def draw(seed=7):
    rng = np.random.default_rng(seed); pal = palette()
    Y, X = np.mgrid[0:NH, 0:NW] + .5; dx, dy = (X - NC[0]) / R, (Y - NC[1]) / R; r = np.hypot(dx, dy)
    disc = r <= 1.0
    # 光从左上:法线 · 光线,分 5 档;再加一点 2x2 有序抖动让档与档之间过渡成像素点
    nz = np.sqrt(np.clip(1 - r ** 2, 0, 1)); L = np.array([-.55, -.6, .58]); L /= np.linalg.norm(L)
    lit = np.clip(dx * L[0] + dy * L[1] + nz * L[2], 0, 1) * .85 + .15
    bayer = np.array([[0, 2], [3, 1]]) / 4; dith = bayer[(Y.astype(int)) % 2, (X.astype(int)) % 2]
    level = np.clip((lit * 5 + (dith - .5) * .6).astype(int) + 0, 0, 5)
    img = np.zeros((NH, NW, 4), np.uint8); img[disc, :3] = np.array(pal)[level[disc]]; img[disc, 3] = 255
    # 陨石坑
    placed = []
    for _ in range(400):
        if len(placed) >= 34: break
        rad = rng.choice([5, 7, 9, 12, 16, 22, 30, 42], p=[.2, .2, .17, .14, .11, .08, .06, .04])
        ang = rng.uniform(0, 2 * np.pi); rr = np.sqrt(rng.uniform(0, 1)) * (R - rad - 8)
        cx, cy = NC[0] + rr * np.cos(ang), NC[1] + rr * np.sin(ang)
        if cy < NC[1] - R * .82 and abs(cx - (NC[0] + p2.ROSE_UNITS * ART)) < 70: continue               # 钟罩底下留空
        if any(np.hypot(cx - a, cy - b) < rad + q + 6 for a, b, q in placed): continue
        placed.append((cx, cy, rad))
    for cx, cy, rad in placed:
        ux, uy = (cx - NC[0]) / R, (cy - NC[1]) / R; d = np.hypot(ux, uy); squash = np.sqrt(max(.25, 1 - d ** 2))
        # 椭圆:沿半径方向压扁(越靠近边缘越扁)
        e = np.array([ux, uy]) / d if d > 1e-3 else np.array([1., 0.])
        px, py = X - cx, Y - cy; a1 = px * e[0] + py * e[1]; a2 = -px * e[1] + py * e[0]
        q = (a1 / (rad * squash)) ** 2 + (a2 / rad) ** 2
        inner = q <= 1; rim = (q <= 1.35) & ~inner
        # 坑里:左上半边暗(背光的坑壁)、右下半边亮一档;坑外沿:右下亮边
        side = (px * .7 + py * .7) / rad
        base = level.copy()
        lv = np.where(side < -.15, base - 2, np.where(side > .35, base - 1, base - 1))
        lv = np.clip(lv, 0, 5)
        m = inner & disc; img[m, :3] = np.array(pal)[lv[m]]
        m2 = rim & disc & (side > .1); img[m2, :3] = np.array(pal)[np.clip(base[m2] + 1, 0, 5)]
        m3 = inner & ~nd.binary_erosion(inner) & disc & (side < .2); img[m3, :3] = np.array(pal)[0]
    # 轮廓上的小石头
    sil = disc.copy()
    for ang in rng.uniform(0, 2 * np.pi, 9):
        if -np.pi * .75 < ang < -np.pi * .35: continue                                            # 顶上(钟罩和走路的地方)不放
        br = rng.integers(7, 13); bx, by = NC[0] + (R - 2) * np.cos(ang), NC[1] + (R - 2) * np.sin(ang)
        bump = np.hypot(X - bx, Y - by) <= br; new = bump & ~sil; sil |= bump
        img[new, :3] = np.array(pal)[np.clip(level[new], 1, 4)]; img[new, 3] = 255
    edge = sil & ~nd.binary_erosion(sil, iterations=2); img[edge, :3] = OUT; img[edge, 3] = 255
    return img

def main():
    img = draw()
    # 钟罩
    jar = pl.bell_jar(); jh, jw = jar.shape[:2]; rose_px = p2.ROSE_UNITS * ART
    jx = NC[0] + rose_px; base = NC[1] - np.sqrt(R ** 2 - rose_px ** 2) + 4
    x0, y0 = int(round(jx - jw / 2)), int(round(base - jh)); reg = img[y0:y0 + jh, x0:x0 + jw]
    op = jar[..., 3] == 255; reg[op] = jar[op]; glm = (jar[..., 3] > 0) & ~op
    under = reg[..., :3].astype(float); under[reg[..., 3] == 0] = 0; a2 = 140 / 255
    reg[glm, :3] = (jar[glm, :3] * a2 + under[glm] * (1 - a2)).astype(np.uint8); reg[glm, 3] = np.where(reg[glm, 3] > 0, 255, 140)
    Image.fromarray(img).save(os.path.join(V5, 'planet_v4.png'))
    json.dump(dict(pixels=ART, centre=NC, size=[NW, NH], roseOffsetPixels=rose_px), open(os.path.join(V5, 'planet_v4.json'), 'w'))
    kit = it.Kit(); P, PP, PV = kit.P
    old = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    shots = []
    for lab, tex, ppu, cen, rx in (('星球 · 现在', old, 42, (623, 705), -93 / 42), ('星球 · 改后', img, ART, NC, rose_px / ART)):
        sc = c.Scene(40, -8, 18, -9.5, 4.2); sc.sprite(tex, ppu, (6, -9), cen)
        g.fill_below(sc, it.FI, -8, -.8, -.9); g.span(sc, it.GT, it.WALK, -9, -.45, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
        x = 6 + rx + 1.6; sc.sprite(P, PP, (x, np.sqrt(100 - (x - 6) ** 2) - 9), PV); shots.append((lab, sc.image()))
    W = shots[0][1].width; sheet = Image.new('RGB', (W * 2 + 72, shots[0][1].height + 100), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '终点星球:按地面的像素大小和月壤配色重画(保留原来的造型)', font=font, fill=(255, 255, 255))
    for k, (lab, im) in enumerate(shots):
        d.text((24 + k * (W + 24), 60), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k * (W + 24), 88))
    sheet.save(os.path.join(V5, 'planet_v4_preview.png')); print(sheet.size)

if __name__ == '__main__': main()
