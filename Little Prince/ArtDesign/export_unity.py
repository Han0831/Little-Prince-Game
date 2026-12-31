#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
把定稿的美术导出到 Unity:Assets/Levels/Level01/ArtV3/
  地面: ground.png / fill.png / floating.png(v5,228 像素/单位)
  门:   door_leaves_00..80、door_frame_back、door_frame_front(带贴地压暗),与 ArtV2/door.png 同尺寸同原点
  拉杆、旗、压板: 带贴地压暗,与 ArtV2 原图同尺寸同原点
  阴影: *_shadow.png(半透明,与所属原图同坐标)
  埋土: lip_*.png(228 像素/单位,锚点 = 组件原点,含脚边石子)
坐标、锚点、像素密度写在 ArtV3/art.json,Level01Artwork 读这个文件。
"""
import importlib.util, json, os, shutil
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
DST = os.path.normpath(os.path.join(HERE, '..', 'Assets', 'Levels', 'Level01', 'ArtV3'))
os.makedirs(DST, exist_ok=True)
spec = importlib.util.spec_from_file_location('it', os.path.join(HERE, 'integrate.py')); it = importlib.util.module_from_spec(spec); spec.loader.exec_module(it)
c, g, PPU, ART = it.c, it.g, it.PPU, it.ART
LEAF_ANGLES = c.LEAF_ANGLES

def save(a, name): Image.fromarray(np.asarray(a, np.uint8)).save(os.path.join(DST, name + '.png')); return name

# 每个组件脚下埋土的范围(相对组件原点):(x0, x1, 最高高度, 随机种子, [(石子, x, y), ...])
LIPS = dict(
    door_back=(1.05, 3.10, .26, 8, [(2, 2.95, -.02), (5, 1.22, -.05)]),
    door_front=(-3.10, -1.05, .26, 3, [(0, -3.0, -.04), (3, -1.25, -.06), (6, -2.1, -.10)]),
    lever=(-.70, .56, .14, 5, [(4, .55, -.04), (1, -.62, -.06)]),
    plate=[(-1.45, -.78, .10, 11, []), (.78, 1.45, .10, 21, [(5, 1.30, -.06)])],
    flag=(-.38, .48, .10, 31, [(3, .45, -.05)]),
)
CLEAN_COL = 730      # 地面中段里一段没有藤蔓/玫瑰的位置(中段内的列),埋土从这里开始取样

def cliff_ends(fl, cl, walk, right_shade=.82, reach=.55):
    """浮石台两端总是露在外面:把悬崖侧壁按每行的轮廓贴进两端,右端镜像并暗一档。"""
    out = fl.copy(); A = fl[..., 3] > 0; H, W = fl.shape[:2]; CH, CW = cl.shape[:2]; inset = 3 * it.Q
    for r in range(walk + 54, H):
        cols = np.flatnonzero(A[r])
        if len(cols) == 0: continue
        for side in (0, 1):
            e = cols[0] if side == 0 else cols[-1]
            for k in range(int(CW * reach)):
                x = e + k if side == 0 else e - k
                if not (0 <= x < W) or not A[r, x]: continue
                p = cl[r % CH, min(CW - 1, k + inset)]
                if p[3] == 0: continue
                out[r, x, :3] = np.clip(p[:3] * (1 if side == 0 else right_shade), 0, 255)
    return out

def bake_lip(parts):
    """在 228 像素/单位的网格上渲染埋土(和 integrate.World.lip 同一算法),输出透明底 RGBA + 锚点。"""
    if isinstance(parts, tuple): parts = [parts]
    x0 = min(p[0] for p in parts) - .3; x1 = max(p[1] for p in parts) + .3
    front = (it.LIP - it.WALK) / PPU; top = max(p[2] for p in parts) + .1
    W, H = int(round((x1 - x0) * PPU)), int(round((top + front + .1) * PPU))
    sc = c.Scene(PPU, x0, x0 + W / PPU, -front - .1, -front - .1 + H / PPU)
    sc.img[:] = -1                                                       # 标记"没画过"
    gm = it.GM; gx0 = x0 - (gm['cap_px'] + CLEAN_COL + 3 * gm['tile_px']) / PPU   # 让 x0 落在干净那段的开头
    w = it.World.__new__(it.World); w.new = True; w.sc = sc; w.gx = (gx0, gx0 + 60)
    for lx0, lx1, h, seed, pebbles in parts:
        w.lip(lx0, lx1, h, seed); w.pebbles(pebbles)
    out = np.zeros((H, W, 4), np.uint8); m = sc.img[..., 0] >= 0
    out[m, :3] = np.clip(sc.img[m] * 255, 0, 255); out[m, 3] = 255
    pivot = (-x0 * PPU, H - (front + .1) * PPU)                         # 组件原点 (0,0) 在这张图里的像素位置(y 向下)
    return out, pivot

def main():
    kit = it.Kit(); art = dict(groundPixels=PPU, artPixel=ART)
    # —— 地面
    for n in ('ground', 'fill', 'cliff'): shutil.copy(os.path.join(it.V5, n + '_v2.png'), os.path.join(DST, n + '.png'))
    save(cliff_ends(np.array(Image.open(os.path.join(it.V5, 'floating_v2.png'))), np.array(Image.open(os.path.join(it.V5, 'cliff_v2.png'))), it.M['floating']['walk_row']), 'floating')
    art['ground'] = dict(it.GM); art['floating'] = dict(it.M['floating']); art['fill'] = dict(it.M['fill'])
    # —— 门
    door = kit.door; oy = c.DOOR_ORIGIN[1]
    for th in LEAF_ANGLES: save(it.ao(c.leaves(door, th), 190, oy), f'door_leaves_{th:02d}')
    save(kit.ao['back'], 'door_frame_back'); save(kit.ao['front'], 'door_frame_front'); save(kit.sh['door'], 'door_shadow')
    art['door'] = dict(pixels=190, origin=list(c.DOOR_ORIGIN), size=list(door['front'].shape[1::-1]), leafAngles=list(LEAF_ANGLES))
    # —— 拉杆 / 旗 / 压板
    save(kit.ao['lever'], 'lever_base'); save(kit.lev['handle'], 'lever_handle'); save(kit.sh['lever'], 'lever_shadow')
    art['lever'] = dict(pixels=c.LEVER_PPU, origin=list(c.LEVER_ORIGIN), pivot=list(c.LEVER_PIVOT), size=list(kit.lev['base'].shape[1::-1]))
    save(kit.ao['flag'], 'checkpoint'); save(kit.sh['flag'], 'flag_shadow')
    art['flag'] = dict(pixels=c.FLAG_PPU, origin=list(c.FLAG_ORIGIN))
    for i, key in enumerate(('prince-plate', 'fox-plate')):
        save(kit.ao['plates'][i], key); save(kit.sh['plates'][i], key + '_shadow')
    # —— 埋土
    art['lips'] = {}
    for name, parts in LIPS.items():
        im, pivot = bake_lip(parts); save(im, 'lip_' + name)
        art['lips'][name] = dict(pivot=[round(pivot[0], 2), round(pivot[1], 2)], size=list(im.shape[1::-1]))
    with open(os.path.join(DST, 'art.json'), 'w', encoding='utf-8') as f: json.dump(art, f, ensure_ascii=False, indent=1, default=float)
    print('导出到', DST); print(sorted(os.listdir(DST)))

if __name__ == '__main__': main()
