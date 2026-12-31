#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
拉杆:原画(去裂缝、换地面石色)画在地面后面,底部被地面顶面挡住,像从地里伸出来,不加土包。
星球:planet_gen_02(光滑月面 + 陨石坑 + 描边)按地面的像素大小重新细化:先还原到它自己的像素格,再平滑放大到 38 像素/单位,压色板,补 1 像素描边。
"""
import os, json, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
spec = importlib.util.spec_from_file_location('pg', os.path.join(HERE, 'plate_ground.py')); pg = importlib.util.module_from_spec(spec); spec.loader.exec_module(pg)
spec = importlib.util.spec_from_file_location('pl', os.path.join(HERE, 'planet_lever.py')); pl = importlib.util.module_from_spec(spec); spec.loader.exec_module(pl)
c, g = it.c, it.g
ART, OUTLINE = 38, np.array([44, 23, 51])
NW, NH, NC, R = 860, 980, (430, 540), 380          # 新星球贴图:38 像素/单位,半径 10 单位
ROSE_UNITS = -93 / 42

def surface_lut():
    """亮度 → 地面顶面(浅紫月壤)的颜色:星球表面用和地面走的那一层一样的颜色。"""
    a = it.GT[20:100]; m = a[..., 3] > 0; L = c.lum(a)[m]; cols = a[m][:, :3].astype(float); lut = np.zeros((256, 3))
    for i in range(256):
        sel = np.abs(L - i) < 8; lut[i] = np.median(cols[sel], 0) if sel.sum() > 30 else np.nan
    for k in range(3):
        v = lut[:, k]; ok = ~np.isnan(v); lut[:, k] = np.interp(np.arange(256), np.flatnonzero(ok), v[ok])
    return lut

def planet():
    rgb = g.load('planet_gen_02.png'); mask = g.cutout(rgb); Qg = 5.5
    h, w = rgb.shape[:2]; sw, sh = int(round(w / Qg)), int(round(h / Qg))
    rgba = np.zeros((h, w, 4), np.uint8); rgba[..., :3] = rgb; rgba[..., 3] = np.where(mask, 255, 0)
    small = np.array(Image.fromarray(rgba).resize((sw, sh), Image.BOX)); sa = small[..., 3] >= 128
    # 圆心和半径:按角度分 72 份,每份取最远的边界,再取中位数(凸起的小石头、钟罩不影响)
    srgb = small[..., :3].astype(int)
    # 圆:边界点做最小二乘拟合,反复剔除离群点(顶上的钟罩、草、凸起的小石头)
    edge0 = sa & ~nd.binary_erosion(sa); py, px = np.nonzero(edge0); keep = np.ones(len(px), bool)
    for _ in range(6):
        A = np.c_[2 * px[keep], 2 * py[keep], np.ones(keep.sum())]; b = px[keep] ** 2 + py[keep] ** 2
        cx, cy, k0 = np.linalg.lstsq(A, b, rcond=None)[0]; rad = np.sqrt(k0 + cx ** 2 + cy ** 2)
        keep = np.abs(np.hypot(px - cx, py - cy) - rad) < 2.5
    plantS = g.plant_mask(srgb) & sa; glassS = sa & (srgb[..., 2] > srgb[..., 0] + 22) & (srgb[..., 2] > 120)
    special = plantS | glassS
    s = R / rad; W2, H2 = int(round(sw * s)), int(round(sh * s))
    up = lambda arr, f=Image.BICUBIC: np.array(Image.fromarray(arr).resize((W2, H2), f))
    big = up(small); a = up((sa * 255).astype(np.uint8)) >= 128
    # 原图里的钟罩、草、玫瑰像素太粗:圆外的去掉,圆内的当月壤;钟罩换成单独画的细像素版本
    Yb, Xb = np.mgrid[0:H2, 0:W2]; inside = np.hypot(Xb - cx * s, Yb - cy * s) <= R + 1
    a &= inside; gl = np.zeros_like(a)
    # 圆内原来钟罩、草所在的地方:用旁边的月壤补上(不留残影)
    ghost = up((nd.binary_dilation(special, iterations=2) * 255).astype(np.uint8), Image.NEAREST) > 127
    rr = np.hypot(Xb - cx * s, Yb - cy * s); donor = (rr <= R - 16) & ~ghost
    idx = nd.distance_transform_edt(~donor, return_distances=False, return_indices=True)
    big[ghost & inside] = big[idx[0][ghost & inside], idx[1][ghost & inside]]
    # 外圈 16 像素:原图自己的描边和凸起不要,沿半径方向从里面取色铺满(边缘干净,再统一描边)
    rim = inside & (rr > R - 16); k = (R - 18) / np.maximum(rr, 1e-6)
    sy = np.clip((cy * s + (Yb - cy * s) * k).astype(int), 0, H2 - 1); sx = np.clip((cx * s + (Xb - cx * s) * k).astype(int), 0, W2 - 1)
    big[rim] = big[sy[rim], sx[rim]]
    a = inside.copy(); sp = np.zeros_like(a)                              # 轮廓 = 正圆(加 2 像素描边)
    out_big = np.zeros((H2, W2, 4), np.uint8); out_big[..., 3] = np.where(a, 255, 0)
    lut = surface_lut(); L = c.lum(big).astype(int); st = a & ~sp
    stone = np.clip(lut[np.clip(L, 0, 255)], 0, 255).astype(np.uint8)
    q = Image.fromarray(stone).quantize(colors=14, method=Image.Quantize.MEDIANCUT).convert('RGB'); stone = np.array(q)
    out_big[st, :3] = stone[st]
    edge = a & ~nd.binary_erosion(a, iterations=2); out_big[edge, :3] = OUTLINE                   # 2 像素粗描边
    inner_glass = gl & ~edge & nd.binary_erosion(gl, iterations=2); out_big[inner_glass, 3] = 150
    ox, oy = int(round(NC[0] - cx * s)), int(round(NC[1] - cy * s))
    out = np.zeros((NH, NW, 4), np.uint8)
    y0, x0 = max(0, oy), max(0, ox); y1, x1 = min(NH, oy + H2), min(NW, ox + W2)
    out[y0:y1, x0:x1] = out_big[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    jar = pl.bell_jar(); jh, jw = jar.shape[:2]; rose_px = ROSE_UNITS * ART                     # 玫瑰位置和原关卡一致
    jx = NC[0] + rose_px; base = NC[1] - np.sqrt(R ** 2 - rose_px ** 2) + 4
    x0, y0 = int(round(jx - jw / 2)), int(round(base - jh)); reg = out[y0:y0 + jh, x0:x0 + jw]
    op = jar[..., 3] == 255; reg[op] = jar[op]
    glm = (jar[..., 3] > 0) & ~op; a2 = 140 / 255
    under = reg[..., :3].astype(float); under[reg[..., 3] == 0] = 0
    reg[glm, :3] = (jar[glm, :3] * a2 + under[glm] * (1 - a2)).astype(np.uint8); reg[glm, 3] = np.where(reg[glm, 3] > 0, 255, 140)
    return out, rose_px

def lever_behind(sc, ox, gx0, gx1, kit, settle=.14):
    base = pg.recolour(pl.lever_no_cracks(kit.lev['base'])); handle = pg.recolour(kit.lev['handle'])
    pw = ((c.LEVER_PIVOT[0] - c.LEVER_ORIGIN[0]) / c.LEVER_PPU, (c.LEVER_ORIGIN[1] - c.LEVER_PIVOT[1]) / c.LEVER_PPU)
    sc.sprite(handle, c.LEVER_PPU, (ox + pw[0], pw[1] - settle), c.LEVER_PIVOT)
    sc.sprite(base, c.LEVER_PPU, (ox, -settle), c.LEVER_ORIGIN)
    g.span(sc, it.GT, it.WALK, gx0, gx1, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])   # 地面画在拉杆前面

def main():
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    kit = it.Kit(); P, PP, PV = kit.P
    new, rose = planet(); Image.fromarray(new).save(os.path.join(V5, 'planet_v3.png'))
    json.dump(dict(pixels=ART, centre=NC, size=[NW, NH], roseOffsetPixels=float(rose)), open(os.path.join(V5, 'planet_v3.json'), 'w'))
    shots = []
    for lab, settle in (('拉杆 · 画在地面后面,往下沉 0.10', .10), ('拉杆 · 往下沉 0.18', .18)):
        sc = c.Scene(300, -1.6, 2.6, -.8, 1.5); g.fill_below(sc, it.FI, -8, 20, -.9); lever_behind(sc, 0, -8, 20, kit, settle); shots.append((lab, sc.image()))
    old = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    for lab, tex, ppu, cen, rx in (('星球 · 现在', old, 42, (623, 705), -93 / 42), ('星球 · 改后', new, ART, NC, rose / ART)):
        sc = c.Scene(40, -8, 16, -6.5, 4.2); sc.sprite(tex, ppu, (6, -9), cen)
        g.fill_below(sc, it.FI, -8, -.8, -.9); g.span(sc, it.GT, it.WALK, -9, -.45, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
        x = 6 + rx + 1.6; sc.sprite(P, PP, (x, np.sqrt(100 - (x - 6) ** 2) - 9), PV); shots.append((lab, sc.image()))
    W = max(s.width for _, s in shots); rows = [shots[:2], shots[2:]]
    H = sum(max(im.height for _, im in r) + 48 for r in rows) + 70
    sheet = Image.new('RGB', (W * 2 + 72, H), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '拉杆:不加土包,画在地面后面;星球:保留原来的造型,换成地面的配色、描边和像素大小', font=font, fill=(255, 255, 255)); y = 60
    for r in rows:
        for k2, (lab, im) in enumerate(r):
            d.text((24 + k2 * (W + 24), y), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k2 * (W + 24), y + 28))
        y += max(im.height for _, im in r) + 48
    sheet.save(os.path.join(V5, 'planet_lever2_preview.png')); print(sheet.size, rose)

if __name__ == '__main__': main()
