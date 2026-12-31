#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Little Prince · Level01 机关组件 v4 —— 沿用 ArtV2 原画,不重画
从 Assets/Levels/Level01/ArtV2 的原图里:切分门框前后两半和两扇门、做推开帧、
复制门柱脚的圆石压住底线、加贴边接触阴影、拆干净拉杆手柄、把旗座统一到门的配色。
输出的 PNG alpha 只有 0/255(阴影除外,阴影需要用带 alpha 混合的材质)。
用法: python3 artv2_components.py [输出目录]
"""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.normpath(os.path.join(HERE, '..', 'Assets'))
ART = os.path.join(ASSETS, 'Levels', 'Level01', 'ArtV2')
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'v4')
os.makedirs(OUT, exist_ok=True)
NAVY = np.array([20, 26, 58]) / 255
CREAM = np.array([1, .88, .64])

def raw(name): return np.array(Image.open(os.path.join(ART, name + '.png')).convert('RGBA'))

def harden(a):
    """和游戏着色器一样在 alpha=0.5 处裁切,只留 0/255。"""
    m = a[..., 3] >= 128; o = a.copy(); o[..., 3] = np.where(m, 255, 0); o[~m, :3] = 0; return o

def lum(a): return (a[..., :3].astype(float) * [.3, .59, .11]).sum(-1)

def pick(a, m): o = a.copy(); o[~m] = 0; return o

def save(a, name): Image.fromarray(a.astype(np.uint8)).save(os.path.join(OUT, name + '.png')); return name + '.png'

# ================================================================ 门(与 Level01Artwork.Door() 同一套坐标)
DOOR_PPU, DOOR_ORIGIN = 190, (570, 1271)
LEAF_C, LEAF_A, LEAF_YC, LEAF_B = 569, 223.5, 545.2, 213.2   # 门扇轮廓(实测):两侧直边 + 顶部椭圆拱,含门扇自身描边
LEAF_BOTTOM, SEAM = 1250, 572                               # 门扇下沿、中缝
EYE_Y = DOOR_ORIGIN[1] - 2 * DOOR_PPU                       # 视线高度离地 2 单位:推开时门扇远端朝它透视收缩
LEAF_ANGLES = (0, 16, 32, 48, 64, 80)

def door_parts():
    a = harden(raw('door')); H, W = a.shape[:2]; Y, X = np.mgrid[0:H, 0:W]
    u = np.clip((X - LEAF_C) / LEAF_A, -1, 1)
    leaf = (np.abs(X - LEAF_C) < LEAF_A) & (Y >= LEAF_YC - LEAF_B * np.sqrt(1 - u * u)) & (Y < LEAF_BOTTOM) & (a[..., 3] > 0)
    frame = (a[..., 3] > 0) & ~leaf
    return dict(front=pick(a, frame & (X < SEAM)), back=pick(a, frame & (X >= SEAM)),
                leaf_l=pick(a, leaf & (X < SEAM)), leaf_r=pick(a, leaf & (X >= SEAM)))

def door_boulders(a, outline=(48, 28, 52)):
    """从门左柱脚切出两块圆石(原画;椭圆遮罩按实测范围),沿切边补一圈门轮廓同色的 4px 描边。"""
    out = []; H, W = a.shape[:2]; Y, X = np.mgrid[0:H, 0:W]
    for cx, cy, rx, ry in ((180, 1244, 38, 24), (262, 1233, 41, 37)):
        m = (((X - cx) / rx) ** 2 + ((Y - cy) / ry) ** 2 < 1) & (Y < 1267) & (a[..., 3] > 0)
        ys, xs = np.nonzero(m); sl = (slice(ys.min(), ys.max() + 1), slice(xs.min(), xs.max() + 1))
        k = m[sl]; im = np.zeros(k.shape + (4,), np.uint8); im[k] = a[sl][k]
        ring = k & ~nd.binary_erosion(k, iterations=4); im[ring, :3] = outline
        out.append(im)
    return out

def door_rubble(shape, boulders, spots):
    """把圆石按 (第几块, 世界 x, 下沉量) 摆在门的坐标系里;输出与 door.png 同尺寸、同原点。"""
    canvas = np.zeros(shape, np.uint8)
    for idx, wx, sink in spots:
        im = boulders[idx]; h, w = im.shape[:2]; m = im[..., 3] > 0
        cx = int(DOOR_ORIGIN[0] + wx * DOOR_PPU); by = int(DOOR_ORIGIN[1] + sink * DOOR_PPU)
        canvas[by - h:by, cx - w // 2:cx - w // 2 + w][m] = im[m]
    return canvas

def swing(src, theta, left, k=0.10):
    """门扇绕外侧合页向里推开 theta 度:横向按 cos 收窄,远端按透视朝视线高度收缩,并逐渐转入阴影。"""
    if theta == 0: return src.copy()
    H, W = src.shape[:2]; out = np.zeros_like(src)
    th = math.radians(theta); c, s = math.cos(th), math.sin(th)
    hinge = LEAF_C - LEAF_A if left else LEAF_C + LEAF_A; width = abs(SEAM - hinge)
    Y, X = np.mgrid[0:H, 0:W].astype(float) + .5
    dp = (X - hinge) if left else (hinge - X)
    den = c - k * s * dp / width; ok = (dp >= 0) & (den > 1e-4)
    d = np.where(ok, dp / np.where(ok, den, 1), -1); ok &= d <= width + 1
    sy = EYE_Y + (Y - EYE_Y) * (1 + k * s * d / width)
    sx = hinge + d if left else hinge - d
    xi = np.clip(np.floor(sx).astype(int), 0, W - 1); yi = np.clip(np.floor(sy).astype(int), 0, H - 1)
    ok &= (sy >= 0) & (sy < H); p = src[yi, xi]; ok &= p[..., 3] > 0
    shade = 1 - (.32 if left else .14) * s - .10 * s * np.clip(d / width, 0, 1)   # 光从左上来:左扇转向右侧更暗
    out[ok, :3] = np.clip(p[..., :3] * shade[..., None], 0, 255)[ok]; out[ok, 3] = 255
    return out

def leaves(parts, theta):
    l, r = swing(parts['leaf_l'], theta, True), swing(parts['leaf_r'], theta, False)
    m = r[..., 3] > 0; l[m] = r[m]; return l

# ================================================================ 落地件:覆土、接触阴影(地面的像素密度)
GROUND_PPU, GRID = 280, 5

def contact_shadow(rgba, ppu, origin, color=(30, 18, 36), alpha=(.50, .26), reach=.07):
    """贴着物体自己底边的接触阴影:每列在底边下压 2 格(深/浅),左右外延 2 格;格子大小 ≈ 原画的像素格。
    只取离地 reach 单位以内的底边(拉杆手柄这类悬空部分不投影)。输出与原图同一坐标系,锚点仍是 origin。"""
    g = max(2, int(round(ppu / 38))); H, W = rgba.shape[:2]; oy = origin[1]
    gh, gw = int(math.ceil((H + 3 * g) / g)), int(math.ceil(W / g))
    m = np.zeros((gh * g, gw * g), bool); m[:H, :W] = rgba[..., 3] > 0
    M = m.reshape(gh, g, gw, g).any(axis=(1, 3))
    A = np.zeros((gh, gw)); og = oy / g
    bottom = np.full(gw, -1)
    for c in range(gw):
        rows = np.flatnonzero(M[:, c])
        if len(rows) and og - rows[-1] - 1 <= reach * ppu / g: bottom[c] = rows[-1]
    for c in range(gw):
        if bottom[c] < 0:
            near = [bottom[cc] for cc in range(max(0, c - 2), min(gw, c + 3)) if bottom[cc] >= 0]
            if near and gh > max(near) + 1: A[max(near) + 1, c] = alpha[1]
            continue
        b = bottom[c]
        if b + 1 < gh: A[b + 1, c] = alpha[0]
        if b + 2 < gh: A[b + 2, c] = alpha[1]
    A[M] = 0
    A = np.kron(A, np.ones((g, g)))[:H + 3 * g, :W]
    out = np.zeros(A.shape + (4,), np.uint8); out[..., :3] = color; out[..., 3] = (A * 255).astype(np.uint8)
    return out

# ================================================================ 拉杆:手柄与底座拆干净
LEVER_PPU, LEVER_ORIGIN = 819, (730, 1094)
LEVER_CUT_Y = 702                                  # 杆子插进底座顶上三角石的位置
LEVER_PIVOT = (788, 712)                           # 建议的新转轴:杆子入石处(原来是转盘中心 730,880)

def lever_parts():
    a = harden(raw('lever')); H, W = a.shape[:2]; Y, X = np.mgrid[0:H, 0:W]
    p0, p1 = np.array([770., 730.]), np.array([1000., 175.]); d = (p1 - p0) / np.linalg.norm(p1 - p0); n = np.array([-d[1], d[0]])
    rel_x, rel_y = X - p0[0], Y - p0[1]
    along = rel_x * d[0] + rel_y * d[1]; across = rel_x * n[0] + rel_y * n[1]
    handle = (a[..., 3] > 0) & (Y < LEVER_CUT_Y) & (across > -115) & (across < 175) & (along > -60)
    return dict(base=pick(a, (a[..., 3] > 0) & ~handle), handle=pick(a, handle), whole=a)

# ================================================================ 旗:描边减重、旗座统一到门的配色
FLAG_PPU, FLAG_ORIGIN = 750, (420, 1403)

def door_stone_lut():
    """门上石头的"亮度 → 颜色"映射,用来给别的组件的石头换成门的色相。"""
    d = harden(raw('door')); m = d[..., 3] > 0
    rgb = d[..., :3].astype(float); mx, mn = rgb.max(-1), rgb.min(-1); sat = (mx - mn) / np.maximum(mx, 1)
    stone = m & (sat < .32) & ~((rgb[..., 1] > rgb[..., 0] + 8)) & ~((rgb[..., 0] > rgb[..., 2] + 45))
    L = lum(d)[stone]; cols = rgb[stone]; lut = np.zeros((256, 3))
    for i in range(256):
        sel = np.abs(L - i) < 6
        lut[i] = np.median(cols[sel], 0) if sel.sum() > 20 else np.nan
    for c in range(3):
        v = lut[:, c]; ok = ~np.isnan(v); lut[:, c] = np.interp(np.arange(256), np.flatnonzero(ok), v[ok])
    return lut

def flag_parts(lut):
    a = harden(raw('checkpoint')); m = a[..., 3] > 0; L = lum(a)
    # 1) 原图黑底发光留下的厚黑边:最外 4px 里接近纯黑的像素去掉
    near = m & ~nd.binary_erosion(m, iterations=4)
    m2 = m & ~(near & (L < 30)); m2 = nd.binary_opening(m2, iterations=1) | (m2 & ~near)
    o = pick(a, m2)
    # 2) 剩下的近黑描边换成门的深紫描边色
    dark = m2 & (lum(o) < 40); o[dark, :3] = np.clip(lut[np.clip(lum(o)[dark].astype(int) + 22, 0, 255)], 0, 255)
    # 3) 旗座石头(y>=1100 的灰石)按亮度映射到门的石头颜色;叶子不动
    Y = np.mgrid[0:a.shape[0], 0:a.shape[1]][0]; rgb = o[..., :3].astype(float)
    green = rgb[..., 1] > rgb[..., 0] + 10
    base = m2 & (Y >= 1100) & ~green & ~dark
    o[base, :3] = np.clip(lut[lum(o)[base].astype(int)], 0, 255)
    return dict(whole=o, before=a)

# ================================================================ 地表覆盖层(组件埋进地面)
EDGE_DARK, EDGE_LIGHT = np.array([61, 44, 71]), np.array([196, 162, 173])   # 取自 ground.png 远边的描边色/高光色

def cap_sample(ground, gx0, gx1, wx, wy, tp=280):
    """与 Level01Artwork.Span 相同的地表顶盖取样:左右端头各 cap 像素,中段重复;tp = 地面像素/单位。返回 (颜色, 有效, 源行)。"""
    Gr = ground.astype(float) / 255; width = gx1 - gx0; cap = min(250, width * tp * .4); sx = (wx - gx0) * tp
    src_x = np.where(sx < cap, 44 + sx, np.where(sx > width * tp - cap, 1825 - (width * tp - sx), 44 + cap + ((sx - cap) % (1781 - 2 * cap))))
    src_y = 190 - wy * tp; m = (sx >= 0) & (sx <= width * tp) & (src_y >= 101) & (src_y < 500)
    c = Gr[np.clip(src_y.astype(int), 0, Gr.shape[0] - 1), np.clip(src_x.astype(int), 0, Gr.shape[1] - 1)]
    return c[..., :3], m & (c[..., 3] >= .5), src_y

def lip_profile(wx, x0, x1, height, seed=0, tp=280):
    """土包上沿高度(世界单位,离地面线):两端缓坡到 0,中间带两三处拱起;按地表像素格阶梯化。"""
    rng = np.random.default_rng(seed); q = GRID / tp
    xq = (np.floor(wx / q) + .5) * q; t = np.clip((xq - x0) / (x1 - x0), 0, 1)
    ramp = np.clip(np.minimum(t, 1 - t) / .32, 0, 1); ramp = ramp * ramp * (3 - 2 * ramp)
    ph = rng.uniform(0, 6.3, 3)
    h = height * ramp * (.84 + .09 * np.sin(t * 11 + ph[0]) + .07 * np.sin(t * 27 + ph[1]))
    for _ in range(2):
        c = rng.uniform(.3, .7); r = rng.uniform(.08, .13)
        h = np.maximum(h, height * ramp * (.8 + .35 * np.sqrt(np.clip(1 - ((t - c) / r) ** 2, 0, 1))))
    return np.floor(h / q) * q

LIPS = dict(   # 每个组件脚下的覆盖层:(相对组件原点的 x0, x1, 最高高度, 随机种子)
    door_front=(-2.98, -1.16, .14, 3), door_back=(1.16, 2.98, .14, 8),
    lever=(-.64, .50, .09, 5), plate_left=(-1.40, -.78, .07, 11), plate_right=(.78, 1.40, .07, 12), flag=(-.33, .43, .07, 31))

# ================================================================ 场景合成(评审用,模拟游戏里的画面)
class Scene:
    def __init__(self, ppu, x0, x1, y0, y1):
        self.ppu = ppu; self.W, self.H = int(round((x1 - x0) * ppu)), int(round((y1 - y0) * ppu))
        self.img = np.ones((self.H, self.W, 3)) * NAVY
        X, Y = np.meshgrid(np.arange(self.W) + .5, np.arange(self.H) + .5); self.wx, self.wy = x0 + X / ppu, y1 - Y / ppu
    def sprite(self, rgba, ppu, pos=(0, 0), pivot=(0, 0), blend=False, glow=0., angle=0., vscale=1.):
        h, w = rgba.shape[:2]; lx, ly = self.wx - pos[0], self.wy - pos[1]
        if angle:
            t = math.radians(-angle); lx, ly = lx * math.cos(t) - ly * math.sin(t), lx * math.sin(t) + ly * math.cos(t)
        u = pivot[0] + lx * ppu; v = pivot[1] - ly * ppu / vscale
        inside = (u >= 0) & (u < w) & (v >= 0) & (v < h)
        ui, vi = np.clip(u.astype(int), 0, w - 1), np.clip(v.astype(int), 0, h - 1)
        c = rgba[vi, ui].astype(float) / 255; al = np.where(inside, c[..., 3], 0)
        if not blend: al = (al >= .5).astype(float)
        rgb = c[..., :3]
        if glow:   # ReferenceSprites.shader 的互动描边:离透明 2 个纹素以内的像素染米白
            A = rgba[..., 3].astype(float) / 255
            nb = np.minimum(np.minimum(A[vi, np.clip(ui + 2, 0, w - 1)], A[vi, np.clip(ui - 2, 0, w - 1)]),
                            np.minimum(A[np.clip(vi + 2, 0, h - 1), ui], A[np.clip(vi - 2, 0, h - 1), ui]))
            e = ((1 - nb) * glow * .45)[..., None]; rgb = rgb * (1 - e) + CREAM * e
        self.img = self.img * (1 - al[..., None]) + rgb * al[..., None]
    def ground(self, ground, fill, gx0, gx1, tp=280):
        """Level01Artwork.Platform:深层岩体 + 顶盖(tp 像素/单位,顶盖底部渐隐)。"""
        self.platform = (ground, gx0, gx1, tp)
        wx, wy = self.wx, self.wy; F = fill.astype(float) / 255
        m = (wy < -.6 * 280 / tp) & (wx >= gx0) & (wx <= gx1)
        u = (wx * tp) % 2508; u = np.where(u >= 1254, 2507 - u, u); v = (-wy * tp) % 2508; v = np.where(v >= 1254, 2507 - v, v)
        self.img[m] = F[v.astype(int), u.astype(int), :3][m]
        c, k, src_y = cap_sample(ground, gx0, gx1, wx, wy, tp); f = np.clip((500 - src_y) / 140, 0, 1)[..., None]
        self.img = np.where(k[..., None], self.img * (1 - f) + c * f, self.img)
    def lip(self, x0, x1, height, seed=0):
        """地表覆盖层:把组件脚下这段地表顶面(同一张图、同一位置的像素)再画一遍,盖在组件脚前,
        上沿是缓坡小土包,描边/高光沿用地表远边的样式。和下面的地面是同一块,所以没有接缝。"""
        ground, gx0, gx1, tp = self.platform; wx, wy = self.wx, self.wy
        h = lip_profile(wx, x0, x1, height, seed, tp); q = GRID / tp
        c, k, _ = cap_sample(ground, gx0, gx1, wx, wy, tp)
        m = k & (wx >= x0) & (wx <= x1) & (wy < h) & (h > q * .5) & (wy > -.35)
        rgb = c.copy()
        hi = (wy >= h - 2 * q) & (wy < h - q); rgb[hi] = rgb[hi] * .45 + EDGE_LIGHT / 255 * .55
        rgb[wy >= h - q] = EDGE_DARK / 255
        self.img[m] = rgb[m]
    def image(self): return Image.fromarray((np.clip(self.img, 0, 1) * 255).astype(np.uint8))

def player_sprite():
    a = np.array(Image.open(os.path.join(ASSETS, 'Art', 'Characters', 'Idle.png')).convert('RGBA'))[:, :267]
    a = harden(a); ys, xs = np.nonzero(a[..., 3]); return a, 160 / 1.63, ((xs.min() + xs.max()) / 2, ys.max())

# ================================================================ 主流程
def main():
    G, F = raw('ground'), np.array(Image.open(os.path.join(ART, 'fill.png')).convert('RGBA'))
    files = {}; P, PPPU, PPIV = player_sprite()
    # —— 门
    door = door_parts()
    for k in ('front', 'back'): files['door_frame_' + k] = save(door[k], 'door_frame_' + k)
    leaf_frames = {th: leaves(door, th) for th in LEAF_ANGLES}
    for th, im in leaf_frames.items(): files[f'door_leaves_{th:02d}'] = save(im, f'door_leaves_{th:02d}')
    dh = harden(raw('door')); bl = door_boulders(dh)
    foot_f = door_rubble(dh.shape, bl, ((1, -2.66, .03),))          # 前柱外侧一块圆石,压在土包坡上
    foot_b = door_rubble(dh.shape, bl, ((0, 2.66, .02),))
    union = dh.copy(); union[foot_f[..., 3] > 0] = foot_f[foot_f[..., 3] > 0]; union[foot_b[..., 3] > 0] = foot_b[foot_b[..., 3] > 0]
    sh_d = contact_shadow(union, DOOR_PPU, DOOR_ORIGIN, reach=.2)

    files['door_foot_front'] = save(foot_f, 'door_foot_front'); files['door_foot_back'] = save(foot_b, 'door_foot_back'); files['door_shadow'] = save(sh_d, 'door_shadow')

    def lip(sc, key, ox=0):
        x0, x1, hgt, seed = LIPS[key]; sc.lip(ox + x0, ox + x1, hgt, seed)

    def door_scene(sc, th, px=None, new=True):
        sc.ground(G, F, -8, 8)
        if not new:
            whole = raw('door'); sc.sprite(whole, DOOR_PPU, pivot=DOOR_ORIGIN)
            if px is not None: sc.sprite(P, PPPU, (px, 0), PPIV)
            return
        sc.sprite(sh_d, DOOR_PPU, pivot=DOOR_ORIGIN, blend=True)
        sc.sprite(leaf_frames[th], DOOR_PPU, pivot=DOOR_ORIGIN)
        sc.sprite(door['back'], DOOR_PPU, pivot=DOOR_ORIGIN); lip(sc, 'door_back'); sc.sprite(foot_b, DOOR_PPU, pivot=DOOR_ORIGIN)
        if px is not None: sc.sprite(P, PPPU, (px, 0), PPIV)
        sc.sprite(door['front'], DOOR_PPU, pivot=DOOR_ORIGIN); lip(sc, 'door_front'); sc.sprite(foot_f, DOOR_PPU, pivot=DOOR_ORIGIN)

    # —— 拉杆
    lev = lever_parts(); files['lever_base'] = save(lev['base'], 'lever_base'); files['lever_handle'] = save(lev['handle'], 'lever_handle')
    sh_l = contact_shadow(lev['base'], LEVER_PPU, LEVER_ORIGIN); files['lever_shadow'] = save(sh_l, 'lever_shadow')
    piv_world = ((LEVER_PIVOT[0] - LEVER_ORIGIN[0]) / LEVER_PPU, (LEVER_ORIGIN[1] - LEVER_PIVOT[1]) / LEVER_PPU)

    def lever_scene(sc, ox, angle, new=True):
        if not new:   # 原来:两个矩形切,手柄绕转盘中心转
            a = lev['whole']; Y = np.mgrid[0:a.shape[0], 0:a.shape[1]][0]; X = np.mgrid[0:a.shape[0], 0:a.shape[1]][1]
            hr = pick(a, (X >= 650) & (X < 1123) & (Y >= 111) & (Y < 795)); br = pick(a, (X >= 349) & (X < 1000) & (Y >= 730) & (Y < 1094))
            pv = ((730 - 730) / LEVER_PPU, (1094 - 880) / LEVER_PPU)
            sc.sprite(hr, LEVER_PPU, (ox + pv[0], pv[1]), (730, 880), angle=angle); sc.sprite(br, LEVER_PPU, (ox, 0), LEVER_ORIGIN); return
        sc.sprite(sh_l, LEVER_PPU, (ox, 0), LEVER_ORIGIN, blend=True)
        sc.sprite(lev['handle'], LEVER_PPU, (ox + piv_world[0], piv_world[1]), LEVER_PIVOT, angle=angle)
        sc.sprite(lev['base'], LEVER_PPU, (ox, 0), LEVER_ORIGIN); lip(sc, 'lever', ox)

    # —— 压板(Level01Artwork.Plate:宽 2.2 单位、纵向 ×1.5;只加覆盖层)
    plates = {}
    for prince, key, b in ((True, 'prince-plate', (303, 273, 1869, 580)), (False, 'fox-plate', (292, 336, 1881, 582))):
        plates[prince] = (harden(raw(key)), (b[2] - b[0]) / 2.2, ((b[0] + b[2]) / 2, b[3]))

    def plate_scene(sc, ox, prince, new=True):
        a, ppu, origin = plates[prince]; sc.sprite(a, ppu, (ox, 0), origin, vscale=1.5)
        if new: lip(sc, 'plate_left', ox); lip(sc, 'plate_right', ox)

    # —— 旗
    lut = door_stone_lut(); flag = flag_parts(lut); files['flag'] = save(flag['whole'], 'flag')
    sh_g = contact_shadow(flag['whole'], FLAG_PPU, FLAG_ORIGIN); files['flag_shadow'] = save(sh_g, 'flag_shadow')

    def flag_scene(sc, ox, new=True):
        if new: sc.sprite(sh_g, FLAG_PPU, (ox, 0), FLAG_ORIGIN, blend=True)
        sc.sprite(flag['whole'] if new else flag['before'], FLAG_PPU, (ox, 0), FLAG_ORIGIN)
        if new: lip(sc, 'flag', ox)

    # ============================================================ 评审图
    font = small = ImageFont.load_default()
    for f in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(f, 24); small = ImageFont.truetype(f, 18); break
        except Exception: pass
    sheet = Image.new('RGB', (1800, 4900), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    def T(x, y, s, big=False, col=(255, 255, 255)): d.text((x, y), s, font=font if big else small, fill=col)
    def put(sc, x, y): sheet.paste(sc.image(), (x, y))
    T(24, 16, '《小王子》Level01 · 机关组件 v4 —— 全部沿用 ArtV2 原画,只做切分 / 修边 / 落地处理', True)

    # ① 白边
    T(24, 64, '① 白边从哪来:不是贴图没抠干净,是"互动描边"——门被激活/移动时(压板一直在闪)轮廓外 2 个纹素被染成米白', True)
    for i, (glow, lab) in enumerate(((.85, '现在:门激活时(轮廓发白)'), (0., '改后:去掉这圈描边'))):
        sc = Scene(500, -3.0, -1.6, 3.6, 5.0); sc.sprite(raw('door'), DOOR_PPU, pivot=DOOR_ORIGIN, glow=glow); put(sc, 24 + i * 740, 140); T(24 + i * 740, 850, lab)
    # ② 落地
    T(24, 900, '② 埋进地里:柱脚前面再画一层同一段地表顶面(同一张图、同一位置),上沿是缓坡土包,柱脚像是长在土里', True)
    for i, new in enumerate((False, True)):
        sc = Scene(300, -3.6, -.6, -.5, .9); door_scene(sc, 0, None, new); put(sc, 24 + i * 900, 940); T(24 + i * 900, 1366, '现在' if not new else '改后')
    # ③ 推开
    T(24, 1410, '③ 推开:两扇门绕外侧合页往里转 0°→16°→32°→48°→64°→80°,转动时收窄、远端透视收缩、逐渐转入阴影', True)
    for i, th in enumerate(LEAF_ANGLES):
        sc = Scene(48, -3.1, 3.1, -.6, 6.6); door_scene(sc, th); put(sc, 24 + i * 296, 1450)
    # ④ 穿门
    T(24, 1820, '④ 穿门:左半边门框(前柱)挡在人前面,右半边门框(后柱)在人后面', True)
    for i, px in enumerate((-3.5, -1.95, .1, 1.95, 3.5)):
        sc = Scene(50, -4.6, 4.6, -.6, 6.6); door_scene(sc, 80, px); put(sc, 24 + i * 354, 1860) if i < 5 else None
    # ⑤ 分层
    T(24, 2240, '⑤ 门的分层(由后到前):门扇 → 后半门框 → 后柱地表覆盖 → [角色] → 前半门框 → 前柱地表覆盖;阴影压在地面上', True)
    x = 24
    for im, lab in ((door['leaf_l'] | door['leaf_r'] if False else leaf_frames[0], '门扇 ×6 帧'), (door['back'], '后半门框'), (door['front'], '前半门框')):
        tile = Image.new('RGBA', im.shape[1::-1], (30, 36, 70, 255)); tile.alpha_composite(Image.fromarray(im)); tile = tile.crop((80, 109, 1060, 1271)).resize((245, 290), Image.NEAREST)
        sheet.paste(tile.convert('RGB'), (x, 2280)); T(x, 2576, lab); x += 270
    for im, lab in ((foot_f, '前柱脚圆石'), (foot_b, '后柱脚圆石')):
        tile = Image.new('RGBA', im.shape[1::-1], (30, 36, 70, 255)); tile.alpha_composite(Image.fromarray(im)); tile = tile.crop((0, 1150, 1136, 1300)).resize((380, 50), Image.NEAREST)
        sheet.paste(tile.convert('RGB'), (x, 2300)); T(x, 2358, lab); x += 400
    # ⑥ 其他组件
    T(24, 2630, '⑥ 其他组件同样埋进地里;拉杆手柄与底座拆干净、转轴移到杆子入石处;旗去厚黑边、旗座换成门的石色', True)
    T(24, 2664, '压板形状不改,两端埋进地表;它们的白边同样来自互动描边(压板一直在闪),去掉即可', col=(200, 200, 220))
    y = 2700
    for new in (False, True):
        sc = Scene(300, -.75, 3.1, -.35, 1.35); sc.ground(G, F, -8, 20)
        lever_scene(sc, 0.0, 0, new); lever_scene(sc, 1.75, -45, new)
        put(sc, 24, y); T(30, y + 4, ('现在' if not new else '改后') + ' · 拉杆 静止 / 拉下 45°', col=(255, 230, 150))
        sc2 = Scene(300, -.5, 1.3, -.35, 1.95); sc2.ground(G, F, -8, 20); flag_scene(sc2, 0.25, new)
        put(sc2, 24 + sc.W + 20, y); T(30 + sc.W + 20, y + 4, ('现在' if not new else '改后') + ' · 旗', col=(255, 230, 150))
        y += max(sc.H, sc2.H) + 20
        sc3 = Scene(190, -1.5, 7.7, -.4, 1.2); sc3.ground(G, F, -8, 20); plate_scene(sc3, 0.0, True, new); plate_scene(sc3, 4.6, False, new)
        put(sc3, 24, y); T(30, y + 4, ('现在' if not new else '改后') + ' · 王子压板 / 狐狸压板', col=(255, 230, 150)); y += sc3.H + 40
    sheet.save(os.path.join(OUT, 'review.png'))

    # 推开 + 穿门 动图
    frames = []
    for th in LEAF_ANGLES + (80,) * 2:
        sc = Scene(40, -4.6, 4.6, -.6, 6.4); door_scene(sc, th, -3.6); frames.append(sc.image())
    for px in np.arange(-3.6, 3.8, .25):
        sc = Scene(40, -4.6, 4.6, -.6, 6.4); door_scene(sc, 80, px); frames.append(sc.image())
    frames[0].save(os.path.join(OUT, 'door_open.gif'), save_all=True, append_images=frames[1:], duration=[140] * (len(LEAF_ANGLES) + 2) + [70] * (len(frames) - len(LEAF_ANGLES) - 2), loop=0)

    manifest = dict(note='门的各部分与 ArtV2/door.png 同尺寸同坐标,沿用 Level01Artwork 的 190px/u 和原点 (570,1271);覆土/阴影为 280px/u。',
                    door=dict(ppu=DOOR_PPU, origin_px=DOOR_ORIGIN, leaf_angles=LEAF_ANGLES, hinge_px=[LEAF_C - LEAF_A, LEAF_C + LEAF_A], seam_px=SEAM,
                              sorting='门扇 < 后半门框 < 后柱地表覆盖 < 后柱圆石 < 角色 < 前半门框 < 前柱地表覆盖 < 前柱圆石;阴影在地面之上、门扇之下', ground_lips='Unity 里由 Span 同一套取样逻辑按组件所在地面生成;参数见 lips', lips=LIPS),
                    pivots='door_foot_*、各 *_shadow 与所属原图同尺寸同坐标系,锚点即原图原点',
                    lever=dict(ppu=LEVER_PPU, origin_px=LEVER_ORIGIN, new_pivot_px=LEVER_PIVOT, new_pivot_world=piv_world),
                    flag=dict(ppu=FLAG_PPU, origin_px=FLAG_ORIGIN), ground=dict(ppu=GROUND_PPU), files=files)
    with open(os.path.join(OUT, 'manifest.json'), 'w', encoding='utf-8') as f: json.dump(manifest, f, ensure_ascii=False, indent=2, default=float)
    print(f'输出 {len(files)} 个部件 → {OUT}')

if __name__ == '__main__': main()
