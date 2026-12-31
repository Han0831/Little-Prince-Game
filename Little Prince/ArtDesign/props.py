#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
压板和旋转桥(v2):把 incoming/plate_gen_01.png、bridge_gen_01.png 处理成游戏贴图。
  压板:底座切成 后半(槽口和后沿,画在踏板后面)/ 前半(正面,挡住踏板下半截),两块踏板(靴印、爪印),
        正面圆孔里放一颗像素宝石(状态灯)。
  桥:  底座(石轴中心 = 桥的转轴),桥板按 [左端头 | 一块石砖(可平铺) | 右端头] 排,接口都落在砖缝上。
所有部件与门同一像素格(6 texel 一个美术像素,228 像素/单位)、同一套石头颜色。
输出 v5/props/*.png、v5/props/props.json、v5/props_preview.png
"""
import json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
import importlib.util

HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5'); OUT = os.path.join(V5, 'props')
os.makedirs(OUT, exist_ok=True)
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g, PPU, Q = it.c, it.g, it.PPU, it.Q
ART = Q / PPU

def objects(name):
    """量化 + 换成门的颜色,按空白行/空白列拆成单个物件(一个物件可以由几块不相连的石头组成)。"""
    rgb = g.load(name); a = g.door_colors(g.quantize(rgb, g.cutout(rgb, keep_all=True)))
    m = a[..., 3] > 0; out = []
    def bands(v, gap):
        idx = np.flatnonzero(v); groups = []
        for x in idx:
            if groups and x - groups[-1][1] <= gap: groups[-1][1] = x
            else: groups.append([x, x])
        return groups
    for r0, r1 in bands(m.any(1), 3):
        for c0, c1 in bands(m[r0:r1 + 1].any(0), 3):
            sub = m[r0:r1 + 1, c0:c1 + 1]; rows = np.flatnonzero(sub.any(1)); y0, y1 = r0 + rows[0], r0 + rows[-1]
            im = a[y0:y1 + 1, c0:c1 + 1].copy()
            if (im[..., 3] > 0).sum() >= 60: out.append((y0, c0, im))
    return out

def save(a, name): Image.fromarray(g.up(a)).save(os.path.join(OUT, name + '.png')); return name

# ---------------------------------------------------------------- 压板
def plate():
    """底座 = 一圈马蹄形圆月岩:中间(后)/ 两侧(前)分开,踏板夹在中间、两边被两侧岩石压住。"""
    objs = sorted(objects('plate_gen_02.png'), key=lambda o: o[1]); base, boot, paw = [o[2] for o in objs[1:4]]
    H, W = base.shape[:2]; A = base[..., 3] > 0
    tops = np.array([np.flatnonzero(A[:, x])[0] if A[:, x].any() else H for x in range(W)])
    low = tops > tops.min() + .4 * H; lab1, n1 = nd.label(low); best = np.argmax(np.bincount(lab1)[1:]) + 1   # 最宽的一段凹口
    hollow = np.flatnonzero(lab1 == best); h0, h1 = hollow.min(), hollow.max()
    middle, sides = base.copy(), base.copy(); middle[:, :h0] = 0; middle[:, h1 + 1:] = 0; sides[:, h0:h1 + 1] = 0
    mid_top = int(np.median(tops[h0:h1 + 1]))
    # 状态宝石:中间那块岩石上最大的陨石坑
    L = c.lum(base); hole = (L < 95) & A; hole[:mid_top + 3] = False; hole[:, :h0] = False; hole[:, h1 + 1:] = False; hole[H - 3:] = False
    lab, n = nd.label(hole); big = np.argmax(np.bincount(lab.ravel())[1:]) + 1; hy, hx = [float(v) for v in nd.center_of_mass(lab == big)]
    sink = 5
    th, tw = boot.shape[:2]; tx = int((h0 + h1) / 2 - tw / 2); tread_top = mid_top + 6 - th       # 踏板底部压进中间岩石 6 个美术像素
    meta = dict(size=[W * Q, H * Q], origin=[W * Q / 2, (H - sink) * Q], gem=[hx * Q, hy * Q],
                tread=dict(size=[tw * Q, th * Q], left=tx * Q, top=tread_top * Q), depression=2 * ART)
    save(middle, 'plate_back'); save(sides, 'plate_front'); save(boot, 'plate_tread_prince'); save(paw, 'plate_tread_fox')
    gem = np.zeros((5, 5, 4), np.uint8)                                # 菱形像素宝石,白色,游戏里按状态染色
    for y in range(5):
        for x in range(5):
            d = abs(x - 2) + abs(y - 2)
            if d <= 2: gem[y, x] = (255, 255, 255, 255) if d <= 1 else (185, 185, 200, 255)
    save(gem, 'plate_gem')
    return dict(back=middle, front=sides, boot=boot, paw=paw, gem=gem), meta

# ---------------------------------------------------------------- 桥
def bridge():
    """桥墩:几块圆月岩叠成,石轮中心 = 转轴。桥板:一排圆月岩,在岩石之间最细的地方切成 [左端头 | 一块(可平铺) | 右端头]。"""
    objs = objects('bridge_gen_04.png'); slab = max(objs, key=lambda o: o[2].shape[1])[2]
    rest = sorted((o for o in objs if o[2] is not slab and o[2].size > 2000), key=lambda o: o[1]); hinge = rest[-1][2]
    Lh = c.lum(hinge); hole = (Lh < 70) & nd.binary_erosion(hinge[..., 3] > 0, iterations=2); hole[int(hinge.shape[0] * .5):] = False
    lab, n = nd.label(hole); big = np.argmax(np.bincount(lab.ravel())[1:]) + 1; ay, ax = [float(v) for v in nd.center_of_mass(lab == big)]
    H, W = slab.shape[:2]; A = slab[..., 3] > 0
    plants = g.plant_mask(slab[..., :3].astype(int)); stone = A & ~plants
    height = np.array([stone[:, x].sum() for x in range(W)], float)
    tops = np.array([np.flatnonzero(stone[:, x])[0] if stone[:, x].any() else H for x in range(W)])
    # 岩石之间:厚度的局部最小处
    necks = [x for x in range(3, W - 3) if height[x] == height[x - 3:x + 4].min() and height[x] <= np.median(height) - 2]
    merged = []
    for x in necks:
        if merged and x - merged[-1] <= 8: merged[-1] = (merged[-1] + x) // 2; continue
        merged.append(x)
    plant_cols = plants.any(0)
    spans = [(a, b) for a, b in zip(merged, merged[1:]) if 10 < b - a < 50 and not plant_cols[a:b + 1].any()]
    tile = sorted(spans, key=lambda s: abs((s[0] + s[1]) / 2 - W / 2))[0]
    lc, rc = slab[:, :merged[0]], slab[:, merged[-1]:]
    cap = max(lc.shape[1], rc.shape[1]); left_pad = cap - lc.shape[1]
    pad = lambda a, n, left: np.concatenate([np.zeros((H, n, 4), np.uint8), a] if left else [a, np.zeros((H, n, 4), np.uint8)], axis=1)
    strip = np.concatenate([pad(lc, cap - lc.shape[1], True), slab[:, tile[0]:tile[1]], pad(rc, cap - rc.shape[1], False)], axis=1)
    walk = int(np.percentile(tops[A.any(0)], 35))
    stone_rows = np.flatnonzero(stone.any(1)); thickness = (stone_rows.max() - walk + 1) * ART
    # 桥墩:石轮半埋在土石堆里,坐在地面上(hinge_gen_01.png)。原画像素比门粗、尺寸大,按 16px 一格重新像素化到门的格子,
    # 只留石轮和左边的土石堆(右边那半会悬在断崖外)。转轴 = 石轮中心。
    g.Q = 16; rgb = g.load('hinge_gen_01.png'); hg = g.door_colors(g.quantize(rgb, g.cutout(rgb))); g.Q = Q
    m = hg[..., 3] > 0; ys, xs = np.nonzero(m); hg = hg[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    Lh = c.lum(hg); Hh, Wh = Lh.shape; hole = (Lh < 75) & (hg[..., 3] > 0); hole[int(Hh * .75):] = False; hole[:, :int(Wh * .3)] = False; hole[:, int(Wh * .75):] = False
    lab, n = nd.label(hole); big = np.argmax(np.bincount(lab.ravel())[1:]) + 1; ay, ax = [float(v) for v in nd.center_of_mass(lab == big)]
    top_rows = np.array([np.flatnonzero(hg[:, x, 3] > 0)[0] if (hg[:, x, 3] > 0).any() else Hh for x in range(Wh)])
    radius = ay - top_rows[int(ax)]                                    # 石轮半径 ≈ 圆心到它顶上的距离
    # 只取石轮(连同缠在上面的藤蔓):画在地面后面,圆心 = 原来的转轴(地面下 0.315),左半边被断崖挡住
    Y, X = np.mgrid[0:Hh, 0:Wh]; disc = (X - ax) ** 2 + (Y - ay) ** 2 <= (radius + 1.2) ** 2
    hg[~disc] = 0; ys, xs = np.nonzero(hg[..., 3] > 0); y0, x0 = ys.min(), xs.min()
    hg = hg[y0:ys.max() + 1, x0:xs.max() + 1]; ay -= y0; ax -= x0
    ring = (hg[..., 3] > 0) & ~nd.binary_erosion(hg[..., 3] > 0); hg[ring, :3] = (44, 23, 51)   # 补齐圆边描边
    ground_row = ay - .315 / ART
    hinge = hg
    save(strip, 'bridge_slab'); save(hinge, 'bridge_hinge')
    meta = dict(hinge=dict(size=[hinge.shape[1] * Q, hinge.shape[0] * Q], axle=[ax * Q, ay * Q], radius=radius * ART),
                slab=dict(size=[strip.shape[1] * Q, H * Q], walk=walk * Q, cap=cap * Q, seam=0, tile=(tile[1] - tile[0]) * Q, thickness=thickness, leftPad=left_pad * Q))
    return dict(hinge=hinge, strip=strip), meta

# ---------------------------------------------------------------- 预览
def main():
    P, pm = plate(); B, bm = bridge()
    json.dump(dict(ppu=PPU, plate=pm, bridge=bm), open(os.path.join(OUT, 'props.json'), 'w'), indent=1)
    print(json.dumps(dict(plate=pm, bridge=bm)))
    kit = it.Kit(); font = small = ImageFont.load_default()
    for fp in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc'):
        try: font = ImageFont.truetype(fp, 26); small = ImageFont.truetype(fp, 19); break
        except Exception: pass
    up = lambda a: g.up(a)
    def plate_at(w, ox, tread, pressed, colour):
        sc = w.sc; o = pm['origin']
        sc.sprite(up(P['back']), PPU, (ox, 0), o)
        ty = (o[1] - pm['tread']['top']) / PPU - (pm['depression'] if pressed else 0)
        sc.sprite(up(tread), PPU, (ox - (o[0] - pm['tread']['left']) / PPU, ty), (0, 0))
        sc.sprite(up(P['front']), PPU, (ox, 0), o)
        gem = up(P['gem']).copy(); m = gem[..., 3] > 0; gem[m, :3] = (gem[m, :3] * np.array(colour) / 255).astype(np.uint8)
        sc.sprite(gem, PPU, (ox + (pm['gem'][0] - o[0]) / PPU, (o[1] - pm['gem'][1]) / PPU), (gem.shape[1] / 2, gem.shape[0] / 2))
        hw = pm['size'][0] / 2 / PPU; w.lip(ox - hw - .2, ox - hw + .32, .10, 11); w.lip(ox + hw - .32, ox + hw + .2, .10, 21)
    def bridge_at(sc, ox, oy, length, angle, gx0):
        """深层岩体 → 桥板 → 石轮 → 地面条带(石轮在地面后面,左半边被挡住)。转轴在地面下 0.315,桥面顶 = 地面。"""
        S = up(B['strip']); hm = bm['hinge']; sm = bm['slab']; py = oy - .315
        g.fill_below(sc, it.FI, gx0 + .35, ox - .35, oy - .9)
        strip = np.zeros((S.shape[0], int(length * PPU), 4), np.uint8); cap, tile = sm['cap'], sm['tile']
        x = cap; ph = 0
        while x < strip.shape[1] - cap:
            n = min(tile - ph, strip.shape[1] - cap - x); strip[:, x:x + n] = S[:, cap + ph:cap + ph + n]; x += n; ph = (ph + n) % tile
        strip[:, :cap][S[:, :cap, 3] > 0] = S[:, :cap][S[:, :cap, 3] > 0]
        rc = S[:, -cap:]; strip[:, -cap:][rc[..., 3] > 0] = rc[rc[..., 3] > 0]
        t = np.radians(angle); top = (ox - .315 * np.sin(t), py + .315 * np.cos(t))
        sc.sprite(strip, PPU, top, (sm['leftPad'], sm['walk']), angle=angle)
        sc.sprite(up(B['hinge']), PPU, (ox, py), hm['axle'])
        g.span(sc, it.GT, it.WALK, gx0, ox, oy, it.GM['cap_px'], it.GM['seam_px'], it.GM['tile_px'])
    rows = []
    for new in (True,):
        w = it.World(kit, 110, -2.0, 14.5, -2.4, 3.2, -8, 20, True)
        plate_at(w, 0.2, P['boot'], False, (92, 194, 255)); plate_at(w, 3.6, P['paw'], True, (255, 224, 110))
        rows.append(w.sc.image())
        s2 = c.Scene(110, -2.0, 14.5, -3.2, 4.5); bridge_at(s2, 6.5, 0, 7.5, 0, -8); rows.append(s2.image())
        zb = c.Scene(260, 3.6, 9.4, -1.6, 1.6); bridge_at(zb, 6.5, 0, 3.0, 0, -8); rows.append(zb.image())
        s3 = c.Scene(110, -2.0, 14.5, -3.2, 4.5); bridge_at(s3, 6.5, 0, 7.5, 50, -8); rows.append(s3.image())
    zoom = it.World(kit, 330, -1.4, 1.8, -.6, 1.1, -8, 20, True); plate_at(zoom, 0.2, P['boot'], False, (92, 194, 255))
    Wd = rows[0].width + 48; Ht = sum(r.height for r in rows) + zoom.sc.H + 60 + 40 * 4
    sheet = Image.new('RGB', (max(Wd, zoom.sc.W + 48), Ht), (12, 15, 34)); d = ImageDraw.Draw(sheet)
    d.text((24, 14), '新压板 + 新旋转桥(光晕已去掉)', font=font, fill=(255, 255, 255)); y = 60
    for im, lab in zip(rows + [zoom.sc.image()], ['压板:王子(未踩,灯蓝)/ 狐狸(踩下,灯暖黄)', '旋转桥:放平', '桥墩放大', '旋转桥:抬起 50°', '压板放大']):
        d.text((24, y), lab, font=small, fill=(255, 230, 150)); y += 28; sheet.paste(im, (24, y)); y += im.height + 12
    sheet.save(os.path.join(V5, 'props_preview.png')); print('preview', sheet.size)

if __name__ == '__main__': main()
