#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
让门、拉杆、压板、旗和新地面(v5)看起来是一体的。三步:
  1. 埋土:组件脚前用"同一位置"的新地面顶面再画一层,上沿是带描边的缓坡土包
  2. 贴地压暗:组件离地最近的一截按美术像素分三档压暗 + 贴轮廓的接触阴影
  3. 脚边石子:从新地面顶面抠出的小石子,撒在脚边
输出 v5/together.png(改前 / 改后)和 v5/together_zoom.png。
"""
import importlib.util, json, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('g', os.path.join(HERE, 'ground_v2.py')); g = importlib.util.module_from_spec(spec); spec.loader.exec_module(g)
c = g.c; PPU = g.PPU; Q = g.Q
M = json.load(open(os.path.join(V5, 'manifest.json'), encoding='utf-8'))
GT = np.array(Image.open(os.path.join(V5, 'ground_v2.png'))); FI = np.array(Image.open(os.path.join(V5, 'fill_v2.png')))
GM = M['ground']; WALK = GM['walk_row']
ART = Q / PPU                                   # 一个美术像素的世界尺寸(门和地面相同)
FAR, LIP = 22, 102                              # 新地面顶面带:远边下方第一条干净的行、前沿高光行

# ---------------------------------------------------------------- 地面取样(与 ground_v2.span 一致)
def ground_px(wx, wy, x0, x1, y):
    cap, seam, tile = GM['cap_px'], GM['seam_px'], GM['tile_px']; W = GT.shape[1]
    sx = (wx - x0) * PPU; width = (x1 - x0) * PPU
    src_x = np.where(sx < cap + seam * (sx < cap + seam), sx, cap + seam + ((sx - cap) % tile))
    src_x = np.where(sx >= width - cap - seam, W - (width - sx), src_x)
    src_y = WALK - (wy - y) * PPU
    ok = (sx >= 0) & (sx < width) & (src_y >= 0) & (src_y < GT.shape[0])
    p = GT[np.clip(src_y.astype(int), 0, GT.shape[0] - 1), np.clip(src_x.astype(int), 0, W - 1)]
    return p, ok & (p[..., 3] > 0), src_y

def edge_colors():
    A = GT[..., 3] > 0; L = c.lum(GT); out, hi = [], []
    for x in range(300, 1300, 3):
        ys = np.flatnonzero(A[:, x])
        if len(ys) == 0: continue
        t = ys[0]
        if L[t, x] < 95: out.append(GT[t, x, :3])
        hi.append(GT[t + Q, x, :3])
    return np.median(out, 0), np.percentile(np.array(hi), 85, axis=0)
EDGE_DARK, EDGE_LIGHT = edge_colors()

def profile(wx, x0, x1, height, seed):
    """土包上沿高度:两端缓坡、中间两处拱起,按美术像素阶梯化。"""
    rng = np.random.default_rng(seed); xq = (np.floor(wx / ART) + .5) * ART; t = np.clip((xq - x0) / (x1 - x0), 0, 1)
    ramp = np.clip(np.minimum(t, 1 - t) / .3, 0, 1); ramp = ramp * ramp * (3 - 2 * ramp); ph = rng.uniform(0, 6.3, 2)
    h = height * ramp * (.85 + .09 * np.sin(t * 11 + ph[0]) + .06 * np.sin(t * 27 + ph[1]))
    for _ in range(2):
        cc = rng.uniform(.3, .7); r = rng.uniform(.08, .13)
        h = np.maximum(h, height * ramp * (.8 + .3 * np.sqrt(np.clip(1 - ((t - cc) / r) ** 2, 0, 1))))
    return np.floor(h / ART) * ART

# ---------------------------------------------------------------- 贴地压暗
AO = ((.10, .70), (.22, .82), (.36, .92))     # (离地高度上限, 亮度系数)

def ao(rgba, ppu, origin_y):
    """离地越近越暗,三档;档的边界按这张图自己的美术像素对齐。"""
    o = rgba.copy(); H = o.shape[0]; step = max(1, round(ppu * ART))
    y = (origin_y - (np.arange(H) + .5)) / ppu
    yq = (np.floor((origin_y - np.arange(H)) / step) * step) / ppu
    k = np.ones(H)
    for top, f in reversed(AO): k[yq < top] = f
    k[y < -.2] = AO[0][1]
    o[..., :3] = np.clip(o[..., :3] * k[:, None, None], 0, 255).astype(np.uint8); return o

# ---------------------------------------------------------------- 脚边石子
def surface_pebbles():
    """新地面顶面上原有的小圆石:比顶面暗、带描边的小块。"""
    band = GT[14:94]; A = band[..., 3] > 0; L = c.lum(band)
    rgb = band[..., :3].astype(float); sat = (rgb.max(2) - rgb.min(2)) / np.maximum(rgb.max(2), 1)
    m = A & (L < 140) & (sat < .3); lab, n = nd.label(m); out = []
    for i, sl in enumerate(nd.find_objects(lab)):
        k = lab[sl] == i + 1; h, w = k.shape
        if not (3 * Q <= w <= 9 * Q and 2 * Q <= h <= 6 * Q and k.sum() > 6 * Q * Q): continue
        if sl[0].start < 2: continue
        k = nd.binary_fill_holes(nd.binary_dilation(k, iterations=Q // 2)) & A[sl]
        im = np.zeros((h, w, 4), np.uint8); im[k] = band[sl][k]; out.append(im)
    out.sort(key=lambda a: -a.shape[1]); return out
PEBBLES = surface_pebbles()

# ---------------------------------------------------------------- 组件
class Kit:
    def __init__(self):
        self.door = c.door_parts(); self.leaf = c.leaves(self.door, 0); self.leaf80 = c.leaves(self.door, 80)
        self.lev = c.lever_parts(); self.flag = c.flag_parts(c.door_stone_lut())
        self.plates = [(c.harden(c.raw(k)), (b[2] - b[0]) / 2.2, ((b[0] + b[2]) / 2, b[3])) for k, b in (('prince-plate', (303, 273, 1869, 580)), ('fox-plate', (292, 336, 1881, 582)))]
        self.P = c.player_sprite()
        oy = c.DOOR_ORIGIN[1]
        self.ao = dict(front=ao(self.door['front'], 190, oy), back=ao(self.door['back'], 190, oy), leaf=ao(self.leaf, 190, oy), leaf80=ao(self.leaf80, 190, oy),
                       lever=ao(self.lev['base'], c.LEVER_PPU, c.LEVER_ORIGIN[1]), flag=ao(self.flag['whole'], c.FLAG_PPU, c.FLAG_ORIGIN[1]),
                       plates=[ao(a, ppu, o[1]) for a, ppu, o in self.plates])
        door_all = self.door['front'].copy(); m = self.door['back'][..., 3] > 0; door_all[m] = self.door['back'][m]
        self.sh = dict(door=c.contact_shadow(door_all, 190, c.DOOR_ORIGIN, reach=.2), lever=c.contact_shadow(self.lev['base'], c.LEVER_PPU, c.LEVER_ORIGIN),
                       flag=c.contact_shadow(self.flag['whole'], c.FLAG_PPU, c.FLAG_ORIGIN), plates=[c.contact_shadow(a, ppu, o) for a, ppu, o in self.plates])

class World:
    """一段地面 + 上面的组件,按游戏的绘制顺序合成。"""
    def __init__(self, kit, ppu, x0, x1, y0, y1, gx0, gx1, new=True):
        self.k, self.new = kit, new; self.sc = c.Scene(ppu, x0, x1, y0, y1); self.gx = (gx0, gx1)
        g.fill_below(self.sc, FI, gx0 + .35, gx1 - .35, -.9)
        g.span(self.sc, GT, WALK, gx0, gx1, 0, GM['cap_px'], GM['seam_px'], GM['tile_px'])
    def lip(self, x0, x1, height, seed):
        if not self.new: return
        sc = self.sc; wx, wy = sc.wx, sc.wy
        h = profile(wx, x0, x1, height, seed)
        # 顶面带(远边第 FAR 行到前沿第 LIP 行)按土包高度整行拉伸:土包顶 = 远边,原地面前沿 = 前沿
        front = (LIP - WALK) / PPU                                  # 顶面前沿在行走线下方多远
        d = np.clip((h - wy) / np.maximum(h + front, 1e-6), 0, .999)
        rows = (LIP - FAR) // Q; src = FAR + (np.floor(d * rows) + .5) * Q
        p, ok, sy = ground_px(wx, (WALK - src) / PPU, *self.gx, 0)
        m = ok & (wx >= x0) & (wx < x1) & (wy < h) & (h >= ART) & (wy > -front)
        rgb = p[..., :3].astype(float) / 255
        t = max(1, int(round(ART * sc.ppu)))                       # 一个美术像素在这张图里多少屏幕像素
        inner = nd.binary_erosion(m, structure=np.ones((3, 3)), iterations=t, border_value=1)
        below = np.zeros_like(m); below[:-t] = m[t:]               # 下面还是土包的才算"上/侧边"
        edge = m & ~inner & (wy > ART * .5)
        inner2 = nd.binary_erosion(m, structure=np.ones((3, 3)), iterations=2 * t, border_value=1)
        hi = m & inner & ~inner2 & (wy > ART * 1.5)
        rgb[hi] = rgb[hi] * .45 + EDGE_LIGHT / 255 * .55; rgb[edge] = EDGE_DARK / 255
        sc.img[m] = rgb[m]
    def pebbles(self, spots):
        if not self.new: return
        for idx, wx, wy in spots:
            im = PEBBLES[idx % len(PEBBLES)]; h, w = im.shape[:2]
            self.sc.sprite(im, PPU, (wx, wy), (w / 2, h - Q))
    def door(self, ox, theta=0, player=None):
        k, sc, new = self.k, self.sc, self.new
        if new: sc.sprite(k.sh['door'], 190, (ox, 0), c.DOOR_ORIGIN, blend=True)
        leaf = (k.ao['leaf'] if theta == 0 else k.ao['leaf80']) if new else (k.leaf if theta == 0 else k.leaf80)
        sc.sprite(leaf, 190, (ox, 0), c.DOOR_ORIGIN)
        sc.sprite(k.ao['back'] if new else k.door['back'], 190, (ox, 0), c.DOOR_ORIGIN)
        self.lip(ox + 1.05, ox + 3.10, .26, 8); self.pebbles(((2, ox + 2.95, -.02), (5, ox + 1.22, -.05)))
        if player is not None: P, PP, PV = k.P; sc.sprite(P, PP, (ox + player, 0), PV)
        sc.sprite(k.ao['front'] if new else k.door['front'], 190, (ox, 0), c.DOOR_ORIGIN)
        self.lip(ox - 3.10, ox - 1.05, .26, 3); self.pebbles(((0, ox - 3.0, -.04), (3, ox - 1.25, -.06), (6, ox - 2.1, -.10)))
    def lever(self, ox, angle=0):
        k, sc, new = self.k, self.sc, self.new
        if new: sc.sprite(k.sh['lever'], c.LEVER_PPU, (ox, 0), c.LEVER_ORIGIN, blend=True)
        pw = ((c.LEVER_PIVOT[0] - c.LEVER_ORIGIN[0]) / c.LEVER_PPU, (c.LEVER_ORIGIN[1] - c.LEVER_PIVOT[1]) / c.LEVER_PPU)
        sc.sprite(k.lev['handle'], c.LEVER_PPU, (ox + pw[0], pw[1]), c.LEVER_PIVOT, angle=angle)
        sc.sprite(k.ao['lever'] if new else k.lev['base'], c.LEVER_PPU, (ox, 0), c.LEVER_ORIGIN)
        self.lip(ox - .70, ox + .56, .14, 5); self.pebbles(((4, ox + .55, -.04), (1, ox - .62, -.06)))
    def plate(self, ox, i):
        k, sc, new = self.k, self.sc, self.new; a, ppu, o = k.plates[i]
        if new: sc.sprite(k.sh['plates'][i], ppu, (ox, 0), o, blend=True, vscale=1.5)
        sc.sprite(k.ao['plates'][i] if new else a, ppu, (ox, 0), o, vscale=1.5)
        self.lip(ox - 1.45, ox - .78, .10, 11 + i); self.lip(ox + .78, ox + 1.45, .10, 21 + i)
        self.pebbles(((5, ox + 1.30, -.06),))
    def flag(self, ox):
        k, sc, new = self.k, self.sc, self.new
        if new: sc.sprite(k.sh['flag'], c.FLAG_PPU, (ox, 0), c.FLAG_ORIGIN, blend=True)
        sc.sprite(k.ao['flag'] if new else k.flag['whole'], c.FLAG_PPU, (ox, 0), c.FLAG_ORIGIN)
        self.lip(ox - .38, ox + .48, .10, 31); self.pebbles(((3, ox + .45, -.05),))

def level(kit, new, ppu=64):
    w = World(kit, ppu, -4.5, 20.5, -2.6, 6.8, -4.5, 20.5, new)
    w.door(0, player=4.0); w.lever(5.6); w.plate(9.6, 0); w.plate(14.0, 1); w.flag(18.4)
    return w.sc.image()

def main():
    kit = Kit()
    font = ImageFont.load_default(); small = font
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    a, b = level(kit, False), level(kit, True)
    sheet = Image.new('RGB', (a.width + 48, a.height * 2 + 150), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '门、拉杆、压板、旗和新地面:上 = 直接放上去   下 = 埋土 + 贴地压暗 + 接触阴影 + 脚边石子', font=font, fill=(255, 255, 255))
    sheet.paste(a, (24, 60)); d.text((30, 64), '改前', font=small, fill=(255, 230, 150))
    sheet.paste(b, (24, a.height + 100)); d.text((30, a.height + 104), '改后', font=small, fill=(255, 230, 150))
    sheet.save(os.path.join(V5, 'together.png'))
    # 放大看门脚
    zs = []
    for new in (False, True):
        w = World(kit, 220, -3.7, .2, -1.0, 1.6, -6, 6, new); w.door(0); zs.append(w.sc.image())
    z = Image.new('RGB', (zs[0].width * 2 + 72, zs[0].height + 70), (12, 15, 34)); d = ImageDraw.Draw(z)
    for i, im in enumerate(zs):
        z.paste(im, (24 + i * (im.width + 24), 50)); d.text((24 + i * (im.width + 24), 14), ('改前' if i == 0 else '改后') + ' · 门的前柱脚(放大)', font=small, fill=(255, 230, 150))
    z.save(os.path.join(V5, 'together_zoom.png')); print('ok', sheet.size, z.size, '石子', len(PEBBLES))

if __name__ == '__main__': main()
