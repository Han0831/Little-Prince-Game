#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""桥板两个方向对比:A = 浮石台材质;B = 一整条连续月岩石梁(beam_gen_01.png)。石轮都嵌在断崖边角、画在地面后面。"""
import json, os, importlib.util
import numpy as np
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g, PPU, Q = it.c, it.g, it.PPU, it.Q

def compose(tex, cap, seam, tile, length):
    """[左端头 | 中段重复 | 右端头],与 Level01Artwork.Terrain 相同的拼法。"""
    W = tex.shape[1]; L = int(length * PPU); out = np.zeros((tex.shape[0], L, 4), np.uint8); x, ph = cap, 0
    while x < L - cap:
        n = min(tile - ph, L - cap - x); out[:, x:x + n] = tex[:, cap + seam + ph:cap + seam + ph + n]; x += n; ph = (ph + n) % tile
    for src, dst in ((tex[:, :cap + seam], slice(0, cap + seam)), (tex[:, W - cap - seam:], slice(L - cap - seam, L))):
        m = src[..., 3] > 0; out[:, dst][m] = src[m]
    return out

def scene(strip, walk, angle, ppu=110, x0=-2.0, x1=14.5, y0=-3.2, y1=4.5, ox=6.5, wheel=None):
    sc = c.Scene(ppu, x0, x1, y0, y1); py = -.315
    g.fill_below(sc, it.FI, -7.65, ox - .35, -.9)
    t = np.radians(angle); top = (ox - .315 * np.sin(t), py + .315 * np.cos(t))
    sc.sprite(strip, PPU, top, (0, walk), angle=angle)
    sc.sprite(wheel[0], PPU, (ox, py), wheel[1])
    g.span(sc, it.GT, it.WALK, -8, ox, 0, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
    return sc.image()

def main():
    props = json.load(open(os.path.join(V5, 'props', 'props.json')))
    wheel = (np.array(Image.open(os.path.join(V5, 'props', 'bridge_hinge.png'))), props['bridge']['hinge']['axle'])
    # A:浮石台
    fl = np.array(Image.open(os.path.join(HERE, '..', 'Assets', 'Levels', 'Level01', 'ArtV3', 'floating.png'))); fm = it.M['floating']
    A = compose(fl, fm['cap_px'], fm['seam_px'], fm['tile_px'], 7.5); aw = fm['walk_row']
    # B:连续石梁
    beam, (top, lip) = g.build_strip('beam_gen_01.png', cap=34, mid_len=120)
    Bt = g.up(beam); bw = (top + lip) // 2 * Q
    Image.fromarray(Bt).save(os.path.join(V5, 'props', 'bridge_beam.png'))
    json.dump(dict(walk=bw, cap=34 * Q, seam=g.SEAM * Q, tile=120 * Q, size=[Bt.shape[1], Bt.shape[0]], thickness=(Bt.shape[0] - bw) / PPU),
              open(os.path.join(V5, 'props', 'bridge_beam.json'), 'w'), indent=1)
    B = compose(Bt, 34 * Q, g.SEAM * Q, 120 * Q, 7.5)
    font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    shots = [('A · 浮石台材质 · 放平', scene(A, aw, 0, wheel=wheel)), ('B · 连续月岩石梁 · 放平', scene(B, bw, 0, wheel=wheel)),
             ('A · 放大', scene(A, aw, 0, 230, 3.6, 10.6, -2.0, 1.4, wheel=wheel)), ('B · 放大', scene(B, bw, 0, 230, 3.6, 10.6, -2.0, 1.4, wheel=wheel)),
             ('A · 抬起 50°', scene(A, aw, 50, wheel=wheel)), ('B · 抬起 50°', scene(B, bw, 50, wheel=wheel))]
    W = shots[0][1].width; H = sum(max(a[1].height, b[1].height) + 40 for a, b in zip(shots[::2], shots[1::2]))
    sheet = Image.new('RGB', (W * 2 + 72, H + 60), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '旋转桥桥板:A 浮石台材质  /  B 连续月岩石梁', font=font, fill=(255, 255, 255)); y = 60
    for a, b in zip(shots[::2], shots[1::2]):
        for k, (lab, im) in enumerate((a, b)):
            d.text((24 + k * (W + 24), y), lab, font=small, fill=(255, 230, 150)); sheet.paste(im, (24 + k * (W + 24), y + 28))
        y += max(a[1].height, b[1].height) + 40
    sheet.save(os.path.join(V5, 'bridge_compare.png')); print(sheet.size, 'B thickness', (Bt.shape[0] - bw) / PPU)

if __name__ == '__main__': main()
