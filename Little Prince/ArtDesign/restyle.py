#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
把细画法的原画按地面的像素格重新像素化(1 个美术像素 = 1/38 单位),配色换成地面那一套,外圈补 1 像素深色描边。
用于拉杆和终点星球。出预览 v5/restyle_preview.png。
"""
import os, json, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
spec = importlib.util.spec_from_file_location('pg', os.path.join(HERE, 'plate_ground.py')); pg = importlib.util.module_from_spec(spec); spec.loader.exec_module(pg)
c, g = it.c, it.g
ART = 38                          # 美术像素/单位
OUTLINE = np.array([44, 23, 51])
GTOP = it.GT[20:100]              # 地面顶面带:星球表面的配色来源

def surface_lut():
    """亮度 → 地面顶面颜色(浅紫月壤)。"""
    a = GTOP; m = a[..., 3] > 0; L = c.lum(a)[m]; cols = a[m][:, :3].astype(float); lut = np.zeros((256, 3))
    for i in range(256):
        sel = np.abs(L - i) < 8; lut[i] = np.median(cols[sel], 0) if sel.sum() > 30 else np.nan
    for k in range(3):
        v = lut[:, k]; ok = ~np.isnan(v); lut[:, k] = np.interp(np.arange(256), np.flatnonzero(ok), v[ok])
    return lut
SLUT = surface_lut()

def pixelate(rgba, src_ppu, colors=24, outline=True, lut=None, keep_plants=True, soft_alpha=None):
    """缩到美术像素分辨率(每像素 1/38 单位),压色板,硬 alpha,换配色,补描边。"""
    h, w = rgba.shape[:2]; s = ART / src_ppu; size = (max(1, int(round(w * s))), max(1, int(round(h * s))))
    small = np.array(Image.fromarray(rgba).resize(size, Image.LANCZOS)); m = small[..., 3] >= 128
    if soft_alpha is not None: glass = soft_alpha(small) & (small[..., 3] > 40); m |= glass
    pal = Image.fromarray(small[..., :3]).quantize(colors=colors, method=Image.Quantize.MEDIANCUT).convert('RGB'); out = np.zeros_like(small)
    out[..., :3] = np.array(pal); out[..., 3] = np.where(m, 255, 0)
    if lut is not None:
        plants = g.plant_mask(out[..., :3].astype(int)) | (out[..., 2].astype(int) > out[..., 0].astype(int) + 30)
        st = m & ~(plants if keep_plants else False); L = c.lum(out).astype(int); out[st, :3] = np.clip(lut[np.clip(L[st], 0, 255)], 0, 255)
    if outline:
        edge = m & ~nd.binary_erosion(m); out[edge, :3] = OUTLINE
    if soft_alpha is not None: out[glass & ~edge if outline else glass, 3] = 150
    return out

# ---------------------------------------------------------------- 拉杆
def lever():
    k = it.Kit(); s = ART / c.LEVER_PPU
    spec2 = importlib.util.spec_from_file_location('pl', os.path.join(HERE, 'planet_lever.py')); pl = importlib.util.module_from_spec(spec2); spec2.loader.exec_module(pl)
    base = pixelate(pl.lever_no_cracks(k.lev['base']), c.LEVER_PPU, 20, lut=c.door_stone_lut())
    handle = pixelate(k.lev['handle'], c.LEVER_PPU, 20, lut=c.door_stone_lut())
    return base, handle, (c.LEVER_ORIGIN[0] * s, c.LEVER_ORIGIN[1] * s), (c.LEVER_PIVOT[0] * s, c.LEVER_PIVOT[1] * s)

# ---------------------------------------------------------------- 星球
def planet():
    src = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    blue = lambda a: (a[..., 2].astype(int) > a[..., 0].astype(int) + 20) & (a[..., 2] > 120)
    out = pixelate(src, 42, 28, lut=SLUT, soft_alpha=blue)
    # 球面明暗:右下背光分三档(和关卡里光从左上来一致)
    h, w = out.shape[:2]; cx, cy, r = 623 * ART / 42, 705 * ART / 42, 420 * ART / 42
    Y, X = np.mgrid[0:h, 0:w]; nx, ny = (X - cx) / r, (Y - cy) / r
    band = np.floor(np.clip(.6 * nx + .8 * ny, 0, 1) * 3) / 3; m = (out[..., 3] > 0) & (np.hypot(nx, ny) < 1.02)
    out[m, :3] = np.clip(out[m, :3] * (1 - .16 * band[m])[:, None], 0, 255).astype(np.uint8)
    return out, (cx, cy)

def main():
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    kit = it.Kit(); P, PP, PV = kit.P
    base, handle, origin, pivot = lever(); pl, pc = planet()
    Image.fromarray(base).save(os.path.join(V5, 'lever_base_px.png')); Image.fromarray(handle).save(os.path.join(V5, 'lever_handle_px.png')); Image.fromarray(pl).save(os.path.join(V5, 'planet_px.png'))
    json.dump(dict(ppu=ART, lever_origin=origin, lever_pivot=pivot, planet_centre=pc, planet_size=list(pl.shape[1::-1])), open(os.path.join(V5, 'restyle.json'), 'w'))
    shots = []
    # 拉杆:现在 / 改后(按地面像素格)
    for lab, newl in (('拉杆 · 现在', False), ('拉杆 · 改后', True)):
        w = it.World(kit, 300, -1.6, 2.6, -.8, 1.5, -8, 20, True); sc = w.sc
        if newl:
            pw = ((pivot[0] - origin[0]) / ART, (origin[1] - pivot[1]) / ART)
            sh = c.contact_shadow(np.kron(base, np.ones((6, 6, 1), np.uint8)), ART * 6, (origin[0] * 6, origin[1] * 6))
            sc.sprite(sh, ART * 6, (0, -.03), (origin[0] * 6, origin[1] * 6), blend=True)
            sc.sprite(handle, ART, (pw[0], pw[1] - .03), pivot); sc.sprite(base, ART, (0, -.03), origin)
        else:
            pw = ((c.LEVER_PIVOT[0] - c.LEVER_ORIGIN[0]) / c.LEVER_PPU, (c.LEVER_ORIGIN[1] - c.LEVER_PIVOT[1]) / c.LEVER_PPU)
            sc.sprite(kit.lev['handle'], c.LEVER_PPU, pw, c.LEVER_PIVOT); sc.sprite(kit.lev['base'], c.LEVER_PPU, (0, 0), c.LEVER_ORIGIN); w.lip(-.70, .56, .14, 5)
        shots.append((lab, sc.image()))
    old = np.array(Image.open(os.path.join(c.ASSETS, 'Levels', 'Level01', 'Background', 'CompletePlanet.png')).convert('RGBA'))
    for lab, tex, ppu, cen in (('星球 · 现在', old, 42, (623, 705)), ('星球 · 改后', pl, ART, pc)):
        sc = c.Scene(40, -8, 16, -6.5, 4.2); sc.sprite(tex, ppu, (6, -9), cen)
        g.fill_below(sc, it.FI, -8, -.8, -.9); g.span(sc, it.GT, it.WALK, -9, -.45, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
        x = 6 - 93 / 42 + 1.6; sc.sprite(P, PP, (x, np.sqrt(100 - (x - 6) ** 2) - 9), PV); shots.append((lab, sc.image()))
    W = max(s.width for _, s in shots); rows = [shots[:2], shots[2:]]
    H = sum(max(im.height for _, im in r) + 48 for r in rows) + 70
    sheet = Image.new('RGB', (W * 2 + 72, H), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '按地面的像素大小和配色重新像素化:拉杆不加土包;星球保留原来的造型', font=font, fill=(255, 255, 255)); y = 60
    for r in rows:
        for k2, (lab, im) in enumerate(r):
            d.text((24 + k2 * (W + 24), y), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k2 * (W + 24), y + 28))
        y += max(im.height for _, im in r) + 48
    sheet.save(os.path.join(V5, 'restyle_preview.png')); print(sheet.size)

if __name__ == '__main__': main()
