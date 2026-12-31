#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
新地面(v2)后期处理:把 incoming/ 里生成的三张图处理成游戏可用的贴图。
  1. 去掉纯色背景,alpha 只留 0/255
  2. 量化到 6px 的美术像素格(按 228 像素/单位显示时,每个美术像素和门的一样大)
  3. 石头按亮度映射到门的石头颜色,藤蔓/玫瑰保持原色
  4. 地面、浮石台:布局整理成 [左端头 | 可无缝平铺的中段 | 右端头];深层岩体:四方向无缝平铺
输出到 v5/,并出一张整段关卡的预览图。
用法: python3 ground_v2.py
"""
import importlib.util, json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
IN, OUT = os.path.join(HERE, 'incoming'), os.path.join(HERE, 'v5')
os.makedirs(OUT, exist_ok=True)
sys.argv = [sys.argv[0], os.path.join(OUT, '_scratch')]
spec = importlib.util.spec_from_file_location('c', os.path.join(HERE, 'artv2_components.py'))
c = importlib.util.module_from_spec(spec); spec.loader.exec_module(c)

Q = 6                          # 生成图里一个美术像素的边长
SEAM = 18                      # 端头靠中段那侧可以切缝的宽度(美术像素)
PPU = Q * c.DOOR_PPU / 5       # 228:门是 5px 一个美术像素、190 像素/单位
LUT = c.door_stone_lut()

def load(name): return np.array(Image.open(os.path.join(IN, name)).convert('RGB')).astype(int)

def cutout(rgb, keep_all=False):
    """以左上角颜色为背景,留下最大的那块前景(含内部空洞填补)。"""
    d = np.abs(rgb - rgb[4, 4]).sum(2); fg = d > 40
    lab, _ = nd.label(fg); big = lab == np.argmax(np.bincount(lab.ravel())[1:]) + 1
    keep = nd.binary_fill_holes(big)
    for i in range(1, lab.max() + 1):         # 和主体分开的小块(垂下的藤蔓、玫瑰)也保留
        part = lab == i
        if (keep_all or part.sum() > 120) and part.sum() > 20 and not (part & keep).any(): keep |= part
    return keep

def best_phase(rgb):
    """找像素格的相位:让每格内颜色方差最小。"""
    best = None
    for py in range(Q):
        for px in range(Q):
            sub = rgb[py:, px:]; h, w = sub.shape[0] // Q, sub.shape[1] // Q
            b = sub[:h * Q, :w * Q].reshape(h, Q, w, Q, 3).astype(float)
            v = b.var(axis=(1, 3)).mean()
            if best is None or v < best[0]: best = (v, py, px)
    return best[1], best[2]

def plant_mask(rgb):
    """原图上的藤蔓(绿)和玫瑰(红):按色相认出来。"""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return ((g > r + 6) & (g > b - 10)) | ((r > g + 85) & (r > b + 60) & (g < 115))

def quantize(rgb, mask, colors=30):
    """量化到 Q 像素一格。石头和植物分开取色、分开压缩调色板,植物格的 alpha 标记为 254 以便后面跳过换色。"""
    py, px = best_phase(rgb); rgb, mask = rgb[py:, px:], mask[py:, px:]
    h, w = rgb.shape[0] // Q, rgb.shape[1] // Q
    blocks = lambda a, ch: a[:h * Q, :w * Q].reshape(h, Q, w, Q, *ch).swapaxes(1, 2).reshape(h, w, Q * Q, *ch)
    blk, mblk, pblk = blocks(rgb, (3,)), blocks(mask, ()), blocks(plant_mask(rgb), ())
    m = mblk.mean(2) > .5; plant = pblk.mean(2) > .3
    pw = pblk[..., None]
    stone_c = np.nanmedian(np.where(~pw, blk, np.nan), axis=2); plant_c = np.nanmedian(np.where(pw, blk, np.nan), axis=2)
    small = np.where(plant[..., None], plant_c, np.where(np.isnan(stone_c), plant_c, stone_c))
    small = np.nan_to_num(small).astype(np.uint8)
    out_rgb = small.copy()
    for sel, k in ((~plant, colors), (plant, 8)):
        if sel.sum() < k: continue
        pal = Image.fromarray(small[sel][None]).quantize(colors=k, method=Image.Quantize.MEDIANCUT).convert('RGB')
        out_rgb[sel] = np.array(pal)[0]
    lab, n = nd.label(m); sizes = np.bincount(lab.ravel()); m &= sizes[lab] >= 14      # 去掉孤立碎点
    out = np.zeros((h, w, 4), np.uint8); out[..., :3] = out_rgb; out[..., 3] = np.where(m, np.where(plant, 254, 255), 0)
    return out

def door_colors(a, darken=1.0):
    """石头按亮度换成门的颜色;绿叶、红玫瑰不动。"""
    m = a[..., 3] > 0; st = a[..., 3] == 255                 # alpha 254 = 植物格,不换色
    L = np.clip(c.lum(a) * darken, 0, 255).astype(int)
    o = a.copy(); o[st, :3] = np.clip(LUT[L[st]], 0, 255); o[m, 3] = 255; return o

def seam_cols(cost):
    """竖向最小代价切缝:cost 为 (H, O),返回每行的切分列。"""
    H, O = cost.shape; E = cost.copy(); back = np.zeros((H, O), int)
    for r in range(1, H):
        prev = np.pad(E[r - 1], 1, constant_values=np.inf)
        choices = np.stack([prev[:-2], prev[1:-1], prev[2:]]); k = np.argmin(choices, 0)
        E[r] += choices[k, np.arange(O)]; back[r] = np.arange(O) + k - 1
    cut = np.zeros(H, int); cut[-1] = int(np.argmin(E[-1]))
    for r in range(H - 1, 0, -1): cut[r - 1] = np.clip(back[r, cut[r]], 0, O - 1)
    return cut

def diff(a, b):
    """两块 RGBA 的差异:alpha 不一致代价很高。"""
    return np.abs(a[..., :3].astype(float) - b[..., :3]).sum(-1) * ((a[..., 3] > 0) & (b[..., 3] > 0)) + 4000 * ((a[..., 3] > 0) != (b[..., 3] > 0))

def wrap_x(strip, x0, length, overlap):
    """从 strip 的 [x0, x0+length+overlap) 做一段左右无缝的中段,长 length。"""
    s = strip[:, x0:x0 + length + overlap].copy(); tail, head = s[:, length:], s[:, :overlap]
    cut = seam_cols(diff(tail, head)); out = s[:, :length].copy()
    for r, k in enumerate(cut): out[r, :k] = tail[r, :k]
    return out

def wrap_xy(tex, size, overlap):
    t = wrap_x(tex, 0, size, overlap)                                    # 先左右
    rot = np.ascontiguousarray(t.transpose(1, 0, 2))
    rot = np.concatenate([rot, rot[:, :overlap]], axis=1) if rot.shape[1] < size + overlap else rot
    full = np.ascontiguousarray(tex[:size + overlap, :size].transpose(1, 0, 2))
    full[:, :size] = rot[:, :size]
    return np.ascontiguousarray(wrap_x(full, 0, size, overlap).transpose(1, 0, 2))

def surface_rows(a):
    """顶面:远边(第一行不透明)和前沿高光所在行,用来定行走线。"""
    m = a[..., 3] > 0; cols = np.flatnonzero(m.any(0)); mid = cols[len(cols) // 4: 3 * len(cols) // 4]
    tops = [np.flatnonzero(m[:, x])[0] for x in mid]; L = c.lum(a)
    lip = []
    for x in mid[::3]:
        col = L[:, x]; t = np.flatnonzero(m[:, x])[0]
        seg = col[t + 3:t + 40]; lip.append(t + 3 + int(np.argmax(np.diff(seg) < -40)) if (np.diff(seg) < -40).any() else t + 15)
    return int(np.median(tops)), int(np.median(lip))

def cap_piece(a, x0, x1, keep_left):
    """端头 = a[:, x0:x1];在靠中段那侧 SEAM 列宽的范围里,沿最暗的一条路径(石头之间的缝)切开,
    只保留端头那一侧。端头画在中段上面,所以无论中段铺到哪个相位,接口都落在石缝上。"""
    piece = a[:, x0:x1].copy(); H = piece.shape[0]
    band = piece[:, -SEAM:] if keep_left else piece[:, :SEAM]
    cost = c.lum(band) + 600 * (band[..., 3] == 0)
    cut = seam_cols(cost ** 1.5)
    for r in range(H):
        if keep_left: piece[r, piece.shape[1] - SEAM + cut[r] + 1:] = 0
        else: piece[r, :cut[r]] = 0
    return piece

def cut_bottom(a, band=34):
    """岩壁底边:在最下 band 行里沿最暗的横向路径(石头之间的缝)切开,只留上面,和深层岩体顺着石缝相接。"""
    H = a.shape[0]; strip = a[H - band:]; T = np.ascontiguousarray(strip.transpose(1, 0, 2))
    cost = c.lum(T) + 600 * (T[..., 3] == 0); cut = seam_cols(cost ** 1.5)
    o = a.copy()
    for x, k in enumerate(cut): o[H - band + k + 1:, x] = 0
    return o

def build_strip(name, cap, mid_len, overlap=24, darken=1.0, bottom=False):
    rgb = load(name); a = door_colors(quantize(rgb, cutout(rgb)), darken)
    xs = np.flatnonzero((a[..., 3] > 0).any(0)); ys = np.flatnonzero((a[..., 3] > 0).any(1))
    a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    if bottom: a = cut_bottom(a)
    W = a.shape[1]; mid = wrap_x(a, cap + SEAM, mid_len, overlap)
    left, right = cap_piece(a, 0, cap + SEAM, True), cap_piece(a, W - cap - SEAM, W, False)
    out = np.concatenate([left, mid, right], axis=1)      # 贴图布局:[左端头 cap+SEAM | 中段 | 右端头 SEAM+cap]
    return out, surface_rows(out)

def up(a): return np.kron(a, np.ones((Q, Q, 1), np.uint8))   # 回到 6px 一格的显示尺寸

def main():
    ground, (g_top, g_lip) = build_strip('ground_gen_01.png', cap=40, mid_len=150, bottom=True)
    floating, (f_top, f_lip) = build_strip('floating_gen_01.png', cap=34, mid_len=150)
    fill = door_colors(quantize(load('fill_gen_01.png'), np.ones((1024, 1024), bool), 26))   # 和岩壁同一套颜色;往下变暗统一按深度乘系数(cliff.DEPTH)
    fill = wrap_xy(fill, 140, 22)
    g_walk, f_walk = (g_top + g_lip) // 2, (f_top + f_lip) // 2
    files = {}
    for n, im in (('ground_v2', ground), ('floating_v2', floating), ('fill_v2', fill)):
        Image.fromarray(up(im)).save(os.path.join(OUT, n + '.png')); files[n] = n + '.png'
    meta = dict(ppu=PPU, art_pixel=Q, note='显示 228 像素/单位时,每个美术像素与门一样大;布局 [左端头 | 中段(可平铺) | 右端头],端头画在中段上面',
                ground=dict(size=[ground.shape[1] * Q, ground.shape[0] * Q], walk_row=g_walk * Q, cap_px=40 * Q, seam_px=SEAM * Q, tile_px=150 * Q),
                floating=dict(size=[floating.shape[1] * Q, floating.shape[0] * Q], walk_row=f_walk * Q, cap_px=34 * Q, seam_px=SEAM * Q, tile_px=150 * Q),
                fill=dict(size=[fill.shape[1] * Q, fill.shape[0] * Q], tiles='四方向'))
    with open(os.path.join(OUT, 'manifest.json'), 'w', encoding='utf-8') as f: json.dump(meta, f, ensure_ascii=False, indent=2)
    print(json.dumps(meta, ensure_ascii=False))
    preview(up(ground), g_walk * Q, up(floating), f_walk * Q, up(fill))

# ---------------------------------------------------------------- 预览:一整段关卡
def span(sc, tex, walk, x0, x1, y, cap, seam, tile):
    """中段从 x0+cap 铺到 x1-cap(按相位重复),左右端头(各 cap+seam 宽)盖在上面;行走线在 y。"""
    wx, wy = sc.wx, sc.wy; sx = (wx - x0) * PPU; width = (x1 - x0) * PPU; W = tex.shape[1]
    sy = np.clip((walk - (wy - y) * PPU).astype(int), 0, tex.shape[0] - 1); oky = (walk - (wy - y) * PPU >= 0) & (walk - (wy - y) * PPU < tex.shape[0])
    def put(mask, src_x):
        px = tex[sy, np.clip(src_x.astype(int), 0, W - 1)]; k = mask & oky & (px[..., 3] > 0); sc.img[k] = px[..., :3][k] / 255
    put((sx >= cap) & (sx < width - cap), cap + seam + ((sx - cap) % tile))
    put((sx >= 0) & (sx < cap + seam), sx)
    put((sx >= width - cap - seam) & (sx < width), W - (width - sx))

def fill_below(sc, tex, x0, x1, top, seed=0):
    """深层岩体:左右边缘按美术像素格做成参差的石头边,外侧一圈描边色。"""
    wx, wy = sc.wx, sc.wy; q = Q / PPU; rng = np.random.default_rng(seed)
    rows = np.floor(wy / q).astype(int); off = (np.sin(rows * .37 + rng.uniform(0, 6)) * 2.2 + np.sin(rows * .13 + rng.uniform(0, 6)) * 3.1).round() * q
    m = (wx >= x0 + off + 3 * q) & (wx < x1 - off - 3 * q) & (wy < top)
    edge = (wx >= x0 + off + 2 * q) & (wx < x1 - off - 2 * q) & (wy < top) & ~m; sc.img[edge] = np.array([44, 23, 51]) / 255
    u = ((wx * PPU) % tex.shape[1]).astype(int); v = ((-wy * PPU) % tex.shape[0]).astype(int)
    sc.img[m] = tex[v, u, :3][m] / 255

def preview(G, gw, Fl, fw, Fi):
    door = c.door_parts(); lf = c.leaves(door, 0); P, PP, PV = c.player_sprite()
    lev = c.lever_parts(); flag = c.flag_parts(LUT)
    plates = [(c.harden(c.raw(k)), (b[2] - b[0]) / 2.2, ((b[0] + b[2]) / 2, b[3])) for k, b in (('prince-plate', (303, 273, 1869, 580)), ('fox-plate', (292, 336, 1881, 582)))]
    gm = json.load(open(os.path.join(OUT, 'manifest.json'), encoding='utf-8'))
    G_, F_ = gm['ground'], gm['floating']
    sc = c.Scene(64, -4.5, 25.5, -4.0, 7.0)
    for i, (x0, x1, y) in enumerate(((-4.5, 11.5, 0), (14.0, 25.5, -1.2))):
        fill_below(sc, Fi, x0 + .35, x1 - .35, y - .9, seed=i)
        span(sc, G, gw, x0, x1, y, G_['cap_px'], G_['seam_px'], G_['tile_px'])
    span(sc, Fl, fw, 16.0, 21.5, 3.2, F_['cap_px'], F_['seam_px'], F_['tile_px'])
    sc.sprite(lf, 190, pivot=c.DOOR_ORIGIN); sc.sprite(door['back'], 190, pivot=c.DOOR_ORIGIN)
    sc.sprite(P, PP, (6.6, 0), PV); sc.sprite(door['front'], 190, pivot=c.DOOR_ORIGIN)
    pw = ((c.LEVER_PIVOT[0] - c.LEVER_ORIGIN[0]) / c.LEVER_PPU, (c.LEVER_ORIGIN[1] - c.LEVER_PIVOT[1]) / c.LEVER_PPU)
    sc.sprite(lev['handle'], c.LEVER_PPU, (4.2 + pw[0], pw[1]), c.LEVER_PIVOT); sc.sprite(lev['base'], c.LEVER_PPU, (4.2, 0), c.LEVER_ORIGIN)
    a, ppu, o = plates[0]; sc.sprite(a, ppu, (9.0, 0), o, vscale=1.5)
    a, ppu, o = plates[1]; sc.sprite(a, ppu, (18.6, 3.2), o, vscale=1.5)
    sc.sprite(flag['whole'], c.FLAG_PPU, (23.6, -1.2), c.FLAG_ORIGIN)
    im = sc.image()
    font = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); break
        except Exception: pass
    sheet = Image.new('RGB', (im.width + 48, im.height + 80), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 16), '新地面 v2 预览:地面 / 深层岩体 / 浮石台 + 门、拉杆、压板、旗(未做脚部埋土,只看风格是否统一)', font=font, fill=(255, 255, 255))
    sheet.paste(im, (24, 60)); sheet.save(os.path.join(OUT, 'preview.png')); print('preview', sheet.size)

if __name__ == '__main__': main()
