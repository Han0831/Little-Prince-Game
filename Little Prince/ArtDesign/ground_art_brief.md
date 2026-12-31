# 新地面美术需求(按门的风格)

风格参考:`Assets/Levels/Level01/ArtV2/door.png`(玫瑰藤蔓拱门)。
出图时请把这两张一起附上:
- `door.png`:要对齐的风格。
- `Assets/Levels/Level01/ArtV2/ground.png`:要对齐的布局(顶面、前沿、岩壁)。

## 为什么要重画
| | 门(door.png) | 现在的地面(ground.png) |
|---|---|---|
| 像素大小 | 约 5 个图像像素 = 1 个美术像素,游戏里 190 像素/单位 | 像素更细,游戏里 280 像素/单位 |
| 石头造型 | 大块圆润的石头、大陨石坑、左上方暖色亮边 | 很多小而平的鹅卵石 |
| 配色 | 偏粉的灰紫(#927890、#a6899c、#c6aca3),描边 #2c1733 | 偏饱和的深紫 |
| 装饰 | 玫瑰藤蔓 | 零星小红花 |

## 需要的图(3 张)

三张都必须是**真正的透明背景**:不要白底、不要黑底、边缘不要发光或投影——之前的白边就是这类问题造成的。像素边缘要硬,不要抗锯齿糊边。

### 1. 地面顶盖:`ground_v2.png`,1860 × 846
布局和现在的 ground.png 一样,这样代码几乎不用改:
- **行走线在第 190 行(从上往下数)**,角色站在这条线上。
- 第 100–130 行左右:顶面远边。波浪形轮廓,深色描边下面一条浅色高光,上面散几块圆石。
- 第 130–245 行:可以走的顶面。浅灰紫色,散布小陨石坑、小石子,偶尔有小玫瑰。
- 第 245–255 行:前沿,一条浅色波浪高光线。
- 第 255–760 行:**岩壁,用和门柱一样大小、一样造型的大圆石砌成**(每块约 100–200 像素),带陨石坑和暖色亮边;整体比门暗 15–20%(在顶面下方的阴影里)。
- 第 760–846 行:石头逐渐变暗,过渡到下面的深层岩体(底边不透明没关系)。
- **x 0–294 和 1566–1860 是左右两端的断崖**(圆润的断口);**中间 x 294–1566 必须左右无缝平铺**(左边缘能接上右边缘)。
- 悬崖边缘偶尔垂下几条玫瑰藤蔓(画法和门上的藤蔓一样),只放在中段,而且要稀疏。

### 2. 深层岩体:`fill_v2.png`,1254 × 1254
- 放在岩壁下方,把下面全部填满。**必须上下左右四个方向都能无缝平铺。**
- 同样的大圆陨石坑石头,但整体更暗(比门暗约 30%);不要花,不要藤蔓。

### 3. 浮石台:`floating_v2.png`,2160 × 728
- 布局和现在的 `floating.png` 一样:**行走线在第 310 行**,上面是顶面,下面是石头的底部(大石块、往下垂的尖)。
- x 0–250 和 1910–2160 是两端;中间部分无缝平铺。

## 可以直接粘贴的提示词(给出图工具用,记得附上 door.png)
英文提示词出图效果一般更稳定:
> Pixel art game terrain tile for a 2D side-scroller, matching EXACTLY the style of the attached rose-vine moon-stone door: same pixel size (chunky ~5 px pixels), same palette (pinkish grey-lilac stone #927890 / #a6899c / #c6aca3, dark plum outline #2c1733, warm peach rim light from the upper left), same large rounded stones with deep circular craters. Canvas 1860×846, transparent background, no glow, no drop shadow, crisp pixel edges. Layout: a walkable light lilac top surface band with a wavy dark-outlined far edge near y=100–130 and a light highlight lip at y≈250; below it a cliff face made of big rounded crater stones (like the door pillars), 15–20% darker than the door; occasional red rose vines draping over the cliff edge. Left and right ends are rounded broken cliff edges; the middle section must tile seamlessly horizontally.

中文版(工具支持中文时可用):
> 2D 横版游戏的像素风地形贴图,风格必须和附图的玫瑰藤蔓月石门完全一致:同样的像素大小(约 5 像素一个大像素点),同样的配色(偏粉的灰紫石头 #927890 / #a6899c / #c6aca3,深梅紫描边 #2c1733,左上方暖桃色亮边),同样的大块圆润石头和深圆陨石坑。画布 1860×846,透明背景,不要发光,不要投影,像素边缘清晰。布局:上面是一条可以走的浅灰紫顶面,远边在 y=100–130 附近,是带深色描边的波浪线;y≈250 处有一条浅色高光前沿;下面是由大圆陨石坑石头砌成的岩壁(像门柱那样),比门暗 15–20%;悬崖边偶尔垂下红玫瑰藤蔓。左右两端是圆润的断崖口,中间部分必须能左右无缝平铺。

深层岩体那张,把提示词改成:*1254×1254 的无缝平铺贴图,同样的大圆陨石坑石头,整体暗约 30%,不要植物,不要透明*(英文:*1254×1254 seamless tileable texture of the same big rounded crater stones, about 30% darker, no plants, no transparency*)。

## 图到了之后我来做
1. 对照门检查像素大小和配色;有偏差就按亮度映射到门的石头颜色。
2. 重新硬裁切 alpha(只留 0/255,不留半透明毛边),检查中段和深层岩体能无缝平铺。
3. 修改 `Level01Artwork`,让地面以 190 像素/单位显示(和门一致);修改 `ReferenceSprites.shader`,让按世界坐标铺的深层岩体用同样的密度。
4. 已经说好的其他部分照做:组件脚埋进地面、门的前后柱分层、推开动画、去掉互动描边。

把图放到 `Little Prince/ArtDesign/incoming/` 里告诉我,或者直接在对话里发给我。
