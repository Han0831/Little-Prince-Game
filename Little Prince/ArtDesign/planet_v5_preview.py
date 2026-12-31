#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""星球(默认 planet_v5,也可传 planet_ai)放在终点平台和两块浮石右边的预览(和游戏里一样:星球 38 像素/单位,圆心在平台尽头右 9、下 9)。"""
import os, json, importlib.util
import numpy as np
from PIL import Image
import sys
NAME = sys.argv[1] if len(sys.argv) > 1 else 'planet_v5'          # 要在载入 ground_v2 之前读,它会改 sys.argv
HERE = os.path.dirname(os.path.abspath(__file__)); V5 = os.path.join(HERE, 'v5')
spec = importlib.util.spec_from_file_location('fp', os.path.join(HERE, 'final_preview.py')); fp = importlib.util.module_from_spec(spec); spec.loader.exec_module(fp)
c, g, it = fp.c, fp.g, fp.it
meta = json.load(open(os.path.join(V5, NAME + '.json'))) if NAME == 'planet_v5' else dict(pixels=42, centre=[623, 705])
pl = np.array(Image.open(os.path.join(V5, NAME + '.png')))
kit = it.Kit(); P, PP, PV = kit.P
sc = c.Scene(48, -8, 21, -7, 5.0)
fp.ground_end(sc, 0); fp.stones(sc, 0)
sc.sprite(pl, meta['pixels'], (9, -9), meta['centre'], blend=True)        # 游戏里星球用默认精灵材质,半透明混合;放在地面后面画
sc.sprite(P, PP, (2.6 + .6, .75), PV)
im = sc.image(); im.save(os.path.join(V5, NAME + '_preview_scene.png'))
x0, y0 = int((5.5 + 8) * 48), int((5.0 - 2.4) * 48)
im.crop((x0, y0 - 150, x0 + 340, y0 + 120)).resize((680, 540), Image.NEAREST).save(os.path.join(V5, NAME + '_top.png')); print(im.size)
