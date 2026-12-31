#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""原版压板融进新地面:石头换成门/地面的配色,压低一截,底座下半由同一块地面的顶面盖住。出预览。"""
import os, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g = it.c, it.g
LUT = c.door_stone_lut()
PLATES = {True: ('prince-plate', (303, 273, 1869, 580)), False: ('fox-plate', (292, 336, 1881, 582))}

def recolour(a, lift=18):
    """石头按亮度换成门的石色(整体提亮一点,接近地表顶面);绿叶、红花、灯不动。"""
    o = a.copy(); rgb = o[..., :3].astype(int); m = o[..., 3] > 0
    keep = (rgb[..., 1] > rgb[..., 0] + 10) | ((rgb[..., 0] > rgb[..., 2] + 45) & (rgb[..., 0] > 110)) | (rgb[..., 2] > rgb[..., 0] + 40)
    st = m & ~keep; L = np.clip(c.lum(o) + lift, 0, 255).astype(int); o[st, :3] = np.clip(LUT[L[st]], 0, 255); return o

def plate_layers(prince, vscale):
    key, b = PLATES[prince]; a = recolour(c.harden(np.array(Image.open(os.path.join(it.c.ART, '..', 'ArtV3', key + '.png')).convert('RGBA'))))
    ppu = (b[2] - b[0]) / 2.2; origin = ((b[0] + b[2]) / 2, b[3]); return a, ppu, origin

def draw(w, ox, prince, sink, vscale, skirt):
    a, ppu, o = plate_layers(prince, vscale)
    sh = c.contact_shadow(a, ppu, o); w.sc.sprite(sh, ppu, (ox, -sink), o, blend=True, vscale=vscale)
    w.sc.sprite(a, ppu, (ox, -sink), o, vscale=vscale)
    hw = 1.1                                                           # 两端各一个小土包压住底座的两角
    w.lip(ox - hw - .3, ox - hw + .28, .09, 11 + prince); w.lip(ox + hw - .28, ox + hw + .3, .09, 21 + prince)

def main():
    kit = it.Kit(); font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    P, PP, PV = kit.P
    rows = []
    for lab, sink, vs, skirt, new in (('现在', 0, 1.5, 0, False), ('改后', .06, 1.15, 0, True)):
        w = it.World(kit, 230, -2.0, 6.0, -.9, 1.9, -8, 20, True)
        for ox, prince in ((0.6, True), (3.9, False)):
            if new: draw(w, ox, prince, sink, vs, skirt)
            else:
                key, b = PLATES[prince]; a = c.harden(np.array(Image.open(os.path.join(it.c.ART, '..', 'ArtV3', key + '.png')).convert('RGBA')))
                w.sc.sprite(a, (b[2] - b[0]) / 2.2, (ox, 0), ((b[0] + b[2]) / 2, b[3]), vscale=1.5); w.lip(ox - 1.45, ox - .78, .10, 11); w.lip(ox + .78, ox + 1.45, .10, 21)
        w.sc.sprite(P, PP, (5.5, 0), PV)
        rows.append((lab, w.sc.image()))
    W = rows[0][1].width + 48; H = sum(r.height + 40 for _, r in rows) + 60
    sheet = Image.new('RGB', (W, H), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '压板(原画)融进地面:换成地面石色、压低,底座下半由地表盖住', font=font, fill=(255, 255, 255)); y = 60
    for lab, im in rows:
        d.text((24, y), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24, y + 28)); y += im.height + 40
    sheet.save(os.path.join(HERE, 'v5', 'plate_ground_preview.png')); print(sheet.size)

if __name__ == '__main__': main()
