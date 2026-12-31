#!/usr/bin/env python3
"""Pause menu art in the main menu's style: same bitmap font, button frame and cream panel.

Writes to Assets/GameComponents/UI/Sprites/PauseMenu. Run with --check to compare the font
against the main menu's own buttons instead of writing anything.
"""
import os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.normpath(os.path.join(HERE, '..', 'Assets'))
MENU = os.path.join(ASSETS, 'Art', 'UI', 'MainMenu')
OUT = os.path.join(ASSETS, 'GameComponents', 'UI', 'Sprites', 'PauseMenu')

OUTLINE, WHITE, ORANGE, ORANGE_DARK, TEXT_SHADOW, DROP = '4a3a2e', 'f6f6f4', 'd18145', 'ba6c38', '783e1e', '564935'
CREAM, CREAM_SHADE = 'faf2cc', 'e8dcac'

FONT = {
    'A': '..###.. .##.##. ##...## ##...## ####### ##...## ##...##',
    'B': '######. ##...## ##...## ######. ##...## ##...## ######.',
    'C': '..####. .##..## ##..... ##..... ##..... .##..## ..####.',
    'D': '#####.. ##..##. ##...## ##...## ##...## ##..##. #####..',
    'E': '####### ##..... ##..... ######. ##..... ##..... #######',
    'F': '####### ##..... ##..... ######. ##..... ##..... ##.....',
    'G': '..##### .##.... ##..... ##..### ##...## .##..## ..#####',
    'H': '##...## ##...## ##...## ####### ##...## ##...## ##...##',
    'I': '.###### ...##.. ...##.. ...##.. ...##.. ...##.. .######',
    'K': '##...## ##..##. ##.##.. ####... #####.. ##.###. ##..###',
    'L': '.##.... .##.... .##.... .##.... .##.... .##.... .######',
    'M': '##...## ###.### ####### ##.#.## ##...## ##...## ##...##',
    'N': '##...## ###..## ####.## ##.#### ##..### ##...## ##...##',
    'O': '.#####. ##...## ##...## ##...## ##...## ##...## .#####.',
    'P': '######. ##...## ##...## ######. ##..... ##..... ##.....',
    'Q': '.#####. ##...## ##...## ##...## ##.#### ##..##. .####.#',
    'R': '######. ##...## ##...## ##..### #####.. ##.###. ##..###',
    'S': '.#####. ##...## ##..... .#####. .....## ##...## .#####.',
    'T': '.###### ...##.. ...##.. ...##.. ...##.. ...##.. ...##..',
    'U': '##...## ##...## ##...## ##...## ##...## ##...## .#####.',
    'V': '##...## ##...## ##...## ##...## .##.##. ..###.. ...#...',
    'X': '##...## .##.##. ..###.. ...#... ..###.. .##.##. ##...##',
    'Y': '.##..## .##..## .##..## ..####. ...##.. ...##.. ...##..',
    'W': '##.#.## ##.#.## ##.#.## ##.#.## ####### ###.### .#...#.',
    '?': '.#####. ##...## ....##. ...##.. ...##.. ....... ...##..',
    ':': '....... ..##... ..##... ....... ..##... ..##... .......',
    '-': '....... ....... ....... .###### ....... ....... .......',
    '+': '....... ...##.. ...##.. .###### ...##.. ...##.. .......',
}


def rgba(hex_colour, alpha=255):
    return tuple(int(hex_colour[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


def text_mask(text, scale=1):
    rows = [[] for _ in range(7)]
    for index, char in enumerate(text):
        glyph = FONT[char].split() if char != ' ' else ['.......'] * 7
        for y, row in enumerate(rows):
            row.extend(1 if c == '#' else 0 for c in glyph[y])
            if index < len(text) - 1: row.append(0)
    mask = np.array(rows, dtype=bool)
    columns = np.flatnonzero(mask.any(axis=0))   # glyphs sit on a fixed 8-pixel grid with side padding; centre on the ink
    mask = mask[:, columns[0]:columns[-1] + 1]
    return mask.repeat(scale, axis=0).repeat(scale, axis=1)


def stamp(image, mask, x, y, face, shadow, offset=1):
    h, w = mask.shape
    image[y + offset:y + offset + h, x + offset:x + offset + w][mask] = rgba(shadow)
    image[y:y + h, x:x + w][mask] = rgba(face)


def blank_button(width, height=25):
    """Dark outline, white inset, dark outline, orange with a darker base, then a drop shadow: same as btn_back.png."""
    a = np.zeros((height, width, 4), np.uint8)
    body = height - 3
    a[0:body, :] = rgba(OUTLINE)
    a[0, 0] = a[0, -1] = a[body - 1, 0] = a[body - 1, -1] = 0
    a[2:body - 2, 2:width - 2] = rgba(WHITE)
    a[4:body - 4, 4:width - 4] = rgba(OUTLINE)
    a[5:body - 5, 5:width - 5] = rgba(ORANGE)
    a[body - 8:body - 5, 5:width - 5] = rgba(ORANGE_DARK)
    a[body:height, 1:width - 1] = rgba(DROP)
    return a


# Title lettering from title-decorated.png: cream over green, dark outline, gold rim, teal drop shadow.
TITLE_CREAM, TITLE_GREEN, TITLE_GREEN_DARK, TITLE_OUTLINE, TITLE_GOLD, TITLE_SHADOW = 'fdf2bd', 'a3d65e', '8cc44a', '511e08', 'fbe16f', '0a3336'


def block_mask(text, scale=1):
    """The bitmap font made taller to match the title's block letters."""
    rows = [0, 1, 1, 2, 3, 4, 5, 5, 6]
    parts = []
    for char in text:
        glyph = FONT[char].split() if char != ' ' else ['.......'] * 7
        g = np.array([[c == '#' for c in glyph[r]] for r in rows], dtype=bool)
        parts.append(g)
        parts.append(np.zeros((9, 2), dtype=bool))    # room for the outline between letters
    mask = np.hstack(parts[:-1])
    columns = np.flatnonzero(mask.any(axis=0))
    mask = mask[:, columns[0]:columns[-1] + 1]
    return mask.repeat(scale, axis=0).repeat(scale, axis=1)


def grow(mask, n):
    out = mask.copy()
    for _ in range(n):
        step = out.copy()
        step[1:, :] |= out[:-1, :]; step[:-1, :] |= out[1:, :]
        step[:, 1:] |= out[:, :-1]; step[:, :-1] |= out[:, 1:]
        out = step
    return out


def title_text(text, scale=2):
    """RGBA page title in the main menu title's style."""
    mask = block_mask(text, scale)
    pad = scale * 3
    mask = np.pad(mask, pad)
    h, w = mask.shape
    a = np.zeros((h, w, 4), np.uint8)
    outline = grow(mask, scale)
    outer = grow(outline, scale)
    shadow = np.zeros_like(outer)
    shadow[scale:, scale:] = outer[:-scale, :-scale]
    a[shadow] = rgba(TITLE_SHADOW)
    a[outer] = rgba(TITLE_GOLD)
    a[outline] = rgba(TITLE_OUTLINE)
    rows = np.flatnonzero(mask.any(axis=1))
    top, height = rows[0], len(rows)
    split = top + int(round(height * .55))
    a[mask] = rgba(TITLE_CREAM)
    below = np.zeros_like(mask); below[split:] = mask[split:]
    a[below] = rgba(TITLE_GREEN)
    base = np.zeros_like(mask); base[top + height - scale:] = mask[top + height - scale:]
    a[base] = rgba(TITLE_GREEN_DARK)
    ys, xs = np.nonzero(a[..., 3])
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def small_text(text, outlined=False):
    """Small lettering stays in the main menu's crisp font, in the title's cream and green.
    On orange a drop shadow is enough; on the cream panel it needs the title's dark outline to read."""
    mask = np.pad(text_mask(text), 1)
    a = np.zeros((mask.shape[0] + 1, mask.shape[1] + 1, 4), np.uint8)
    full = np.pad(mask, ((0, 1), (0, 1)))
    shadow = np.zeros_like(full); shadow[1:, 1:] = full[:-1, :-1]
    a[shadow] = rgba(TEXT_SHADOW)
    if outlined: a[grow(full, 1)] = rgba(TITLE_OUTLINE)
    a[full] = rgba(TITLE_CREAM)
    below = np.zeros_like(full); below[5:] = full[5:]
    a[below] = rgba(TITLE_GREEN)
    ys, xs = np.nonzero(a[..., 3])
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def paste(image, sprite, x, y):
    h, w = sprite.shape[:2]
    region = image[y:y + h, x:x + w]
    visible = sprite[..., 3] > 0
    region[visible] = sprite[visible]


def button(text, width=140, height=25):
    a = blank_button(width, height)
    lettering = small_text(text)
    x = (width - lettering.shape[1]) // 2
    y = (height - 3 - lettering.shape[0]) // 2
    paste(a, lettering, x, y)
    return a


def panel(width, height, title):
    """Cream card from pixel_panel.png, with its title in the main menu title's lettering."""
    a = np.zeros((height, width, 4), np.uint8)
    body = height - 4
    a[0:body, :] = rgba(OUTLINE)
    a[0, 0] = a[0, -1] = a[body - 1, 0] = a[body - 1, -1] = 0
    a[2:body - 2, 2:width - 2] = rgba(WHITE)
    a[4:body - 4, 4:width - 4] = rgba(OUTLINE)
    a[5:body - 5, 5:width - 5] = rgba(CREAM)
    a[body - 8:body - 5, 5:width - 5] = rgba(CREAM_SHADE)
    a[body:height, 1:width - 1] = rgba(DROP)
    lettering = title_text(title)
    paste(a, lettering, (width - lettering.shape[1]) // 2, 9)
    return a


def label(text):
    return small_text(text, outlined=True)


def check():
    """Every glyph the main menu already shows has to match it, or the new buttons would read as a different font."""
    failed = 0
    for name, text in (('btn_back', 'BACK'), ('btn_fullscreen_off', 'FULLSCREEN: OFF'), ('btn_fullscreen_on', 'FULLSCREEN: ON'),
                       ('btn_quality_high', 'QUALITY: HIGH'), ('btn_quality_low', 'QUALITY: LOW')):
        source = np.array(Image.open(os.path.join(MENU, name + '.png')).convert('RGBA'))
        face = (source[7:14, :, :3] == rgba(WHITE)[:3]).all(axis=2)
        columns = np.flatnonzero(face[:, 5:-5].any(axis=0)) + 5
        face = face[:, columns[0]:columns[-1] + 1]
        mask = text_mask(text)
        same = face.shape == mask.shape and (face == mask).all()
        print(name, 'OK' if same else 'DIFF', face.shape, mask.shape)
        if not same:
            failed += 1
            for row in range(7):
                print(' src', ''.join('#' if c else '.' for c in face[row]))
                print(' new', ''.join('#' if c else '.' for c in mask[row]))
    source = np.array(Image.open(os.path.join(MENU, 'pixel_panel.png')).convert('RGBA'))
    title = (source[14:28, :, :3] == rgba(OUTLINE)[:3]).all(axis=2)
    columns = np.flatnonzero(title[:, 5:-5].any(axis=0)) + 5
    title = title[:, columns[0]:columns[-1] + 1]
    mask = text_mask('SETTINGS', 2)
    print('panel title', 'OK' if title.shape == mask.shape and (title == mask).all() else 'DIFF', title.shape, mask.shape)
    if title.shape == mask.shape and not (title == mask).all():
        for row in range(0, 14, 2):
            print(' src', ''.join('#' if c else '.' for c in title[row][::2]))
            print(' new', ''.join('#' if c else '.' for c in mask[row][::2]))
    failed += 0 if title.shape == mask.shape and (title == mask).all() else 1
    frame = np.array(Image.open(os.path.join(MENU, 'btn_back.png')).convert('RGBA'))
    made = blank_button(80)
    mismatch = (frame != made).any(axis=2)
    mismatch[7:15, 5:-5] = False   # the text area
    print('frame mismatched pixels outside text:', int(mismatch.sum()))
    return failed


def main():
    if '--check' in sys.argv:
        sys.exit(1 if check() else 0)
    os.makedirs(OUT, exist_ok=True)
    out = {
        'btn_resume': button('RESUME'), 'btn_main_menu': button('MAIN MENU'), 'btn_quit_game': button('QUIT GAME'),
        'btn_audio_settings': button('AUDIO SETTINGS'), 'btn_continue': button('CONTINUE'), 'btn_checkpoint': button('CHECKPOINT'),
        'btn_back': button('BACK', 80), 'btn_yes': button('YES', 80), 'btn_no': button('NO', 80),
        'btn_close': button('X', 25), 'btn_minus': button('-', 25), 'btn_plus': button('+', 25),
        'panel_settings': panel(220, 170, 'SETTINGS'), 'panel_resume': panel(220, 170, 'RESUME'), 'panel_audio': panel(220, 170, 'AUDIO'),
        'panel_main_menu': panel(220, 100, 'MAIN MENU?'), 'panel_quit_game': panel(220, 100, 'QUIT GAME?'),
        'label_bgm_volume': label('BGM VOLUME'), 'label_sfx_volume': label('SFX VOLUME'),
    }
    for name, image in out.items():
        Image.fromarray(image, 'RGBA').save(os.path.join(OUT, name + '.png'))
    print('wrote', len(out), 'sprites to', OUT)


if __name__ == '__main__':
    main()
