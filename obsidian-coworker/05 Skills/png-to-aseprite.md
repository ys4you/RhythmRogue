# Skill: PNG to Aseprite

Turn pixel-art PNGs into `.aseprite` files, so they open in Aseprite with the palette loaded and are ready to clean up, animate or tag. It writes the Aseprite format directly, so it also works where Aseprite isn't installed (like Claude's container). Ships with a tested Python script (`png2aseprite.py`).

## When to Use

- You have a clean PNG sprite (for example a `pixelify.py` result) and want it as an `.aseprite` to finish by hand.
- You want to convert a whole folder of PNGs at once.
- You have separate frame PNGs (`flame_0.png` ... `flame_3.png`) or a sprite sheet and want one animated `.aseprite`, with tags.
- You have separate parts (dark base, flame, glow) and want them as layers in one file.
- You only have an upscaled preview (a `-big.png`) and want the native-size sprite back.

Not for: messy or high-res AI renders. Run [[05 Skills/pixel-art-conversion]] (`pixelify.py`) first, then this.

Pipeline: DALL-E render > `pixelify.py` > `png2aseprite.py` > hand pass in Aseprite > Unity.

## How It Works

1. **Load** each PNG as RGBA. Fully transparent pixels are cleared so no hidden colours end up in the file.
2. **Optional:** key out a background colour (`--bg`) and undo a nearest-neighbour upscale (`--unscale`, exact detection, prints the factor).
3. **Arrange:** one file per PNG (default), all inputs as frames (`--frames`), all inputs as layers (`--layers`), or slice sheets into frames (`--sheet 32x32`, empty cells skipped).
4. **Palette:** every colour the art uses goes into the palette, darkest first. `--palette` sets the order (for example the area's 8 colours) and warns about colours that aren't in it. Pixels are never changed.
5. **Write** an RGBA `.aseprite` with cels cropped to the visible pixels, frame durations and tags. Same layout as the Sanctum battle `.aseprite` files in `06 Attachments`.

Tested December 4, 2026 on `wren-idle-32`, `baker-concept-32`, `mayor-concept-48`, the Sanctum plate and the 1024px Wren preview, plus frames, sheet, tags and layers cases. Every file was read back with an independent parser (`ase-parser`), and every frame and layer matched the source pixel for pixel. `--unscale --bg auto` on `wren-idle-32-big.png` gave back exactly `wren-idle-32.png`.

## Requirements

Python 3 and Pillow.

```bash
pip install pillow          # or: pip install pillow --break-system-packages
```

## The Script

Save as `png2aseprite.py`.

```python
#!/usr/bin/env python3
"""
png2aseprite.py - turn pixel-art PNGs into .aseprite files. Aseprite is not needed.

Writes the .aseprite format directly (RGBA colour mode, cels cropped like Aseprite
does). The colours the art uses go into the palette, so they show up as swatches.

Modes:
  default       every PNG becomes its own .aseprite, saved next to it
  --frames      all inputs become the frames of one file (an animation)
  --layers      all inputs become the layers of one frame (first input at the bottom)
  --sheet WxH   slice each PNG into WxH frames, left to right, top to bottom

Examples:
  python png2aseprite.py wren-idle-32.png
  python png2aseprite.py "06 Attachments"                    # every PNG in a folder
  python png2aseprite.py flame_0.png flame_1.png flame_2.png flame_3.png --frames --duration 150 --tag Burn
  python png2aseprite.py base.png flame.png glow.png --layers -o fire.aseprite
  python png2aseprite.py wren_idle.png wren_singLEFT.png --sheet 32x32 --frames --tag auto -o wren.aseprite
  python png2aseprite.py wren-idle-32-big.png --unscale --bg auto
"""
import argparse
import os
import re
import struct
import sys
import zlib
from collections import Counter

from PIL import Image, ImageChops


# ---------------------------------------------------------------- loading

def hex_to_rgb(h):
    """'#42333c' or '42333c' -> (66, 51, 60)."""
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def clear_hidden_rgb(img):
    """Set fully transparent pixels to (0,0,0,0), so no hidden colours end up in the file."""
    mask = img.getchannel('A').point(lambda v: 255 if v == 0 else 0)
    img.paste((0, 0, 0, 0), mask=mask)
    return img


def strip_background(img, bg):
    """Make every pixel that exactly matches the background colour transparent."""
    col = img.getpixel((0, 0))[:3] if bg == 'auto' else hex_to_rgb(bg)
    r, g, b = ImageChops.difference(img.convert('RGB'), Image.new('RGB', img.size, col)).split()
    # A pixel matches when its difference is 0 in all three channels.
    mask = ImageChops.lighter(ImageChops.lighter(r, g), b).point(lambda v: 255 if v == 0 else 0)
    img.paste((0, 0, 0, 0), mask=mask)
    return img


def detect_scale(img):
    """Return the biggest integer factor the image was nearest-neighbour upscaled by (1 = native)."""
    w, h = img.size
    data = img.tobytes()
    for k in range(min(w, h), 1, -1):
        if w % k or h % k:
            continue
        small = img.resize((w // k, h // k), Image.NEAREST)
        # Exact test: blowing the small version back up must give the same pixels.
        if small.resize((w, h), Image.NEAREST).tobytes() == data:
            return k
    return 1


def load(path, bg=None, unscale=False):
    """Open a PNG as clean RGBA, with optional background removal and unscaling."""
    img = Image.open(path).convert('RGBA')
    if bg:
        img = strip_background(img, bg)
    img = clear_hidden_rgb(img)
    if unscale:
        k = detect_scale(img)
        if k > 1:
            img = img.resize((img.width // k, img.height // k), Image.NEAREST)
            print(f'  {os.path.basename(path)}: unscaled by {k} to {img.width}x{img.height}')
    return img


def slice_sheet(img, fw, fh, name):
    """Cut a sprite sheet into fw x fh frames, skipping empty cells."""
    if img.width % fw or img.height % fh:
        print(f'  warning: {name} is {img.width}x{img.height}, not a multiple of {fw}x{fh}; the remainder is ignored')
    cells, empty = [], 0
    for y in range(0, img.height - fh + 1, fh):
        for x in range(0, img.width - fw + 1, fw):
            cell = img.crop((x, y, x + fw, y + fh))
            if cell.getchannel('A').getbbox():
                cells.append(cell)
            else:
                empty += 1
    if empty:
        print(f'  {name}: skipped {empty} empty cell(s)')
    return cells


def base_name(path):
    """File stem without a trailing frame number: 'flame_02.png' -> 'flame'."""
    stem = os.path.splitext(os.path.basename(path))[0]
    return re.sub(r'[ _-]*\d+$', '', stem) or stem


def expand_inputs(inputs):
    """Turn files and folders into a sorted list of PNG paths."""
    paths = []
    for p in inputs:
        if os.path.isdir(p):
            paths += sorted(os.path.join(p, f) for f in os.listdir(p) if f.lower().endswith('.png'))
        elif p.lower().endswith('.png') and os.path.isfile(p):
            paths.append(p)
        else:
            print(f'  skipped {p} (not a PNG file or folder)')
    return paths


# ---------------------------------------------------------------- palette and tags

def build_palette(images, fixed=None):
    """Colours used by the art, darkest first. A fixed palette keeps its order; extra colours go after it."""
    counts = Counter()
    for img in images:
        for n, (r, g, b, a) in img.getcolors(img.width * img.height) or []:
            if a:
                counts[(r, g, b)] += n
    if fixed:
        pal = [hex_to_rgb(h) for h in fixed]
        extra = [c for c in counts if c not in pal]
        if extra:
            print(f'  warning: {len(extra)} colour(s) are not in --palette, added at the end: '
                  + ' '.join('%02x%02x%02x' % c for c in extra[:8]))
        pal += sorted(extra, key=lambda c: -counts[c])
    else:
        pal = sorted(counts, key=lambda c: (0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2], c))
    if len(pal) > 256:
        print(f'  warning: {len(pal)} colours, the palette keeps the 256 most used')
        pal = sorted(pal, key=lambda c: -counts[c])[:256]
    return pal or [(0, 0, 0)]


def make_tags(groups, tag):
    """Tags as (from, to, name). 'auto' makes one tag per run of frames from the same file name."""
    if not tag or not groups:
        return []
    if tag != 'auto':
        return [(0, len(groups) - 1, tag)]
    if len(groups) < 2:
        return []
    runs = []
    for i, g in enumerate(groups):
        if runs and runs[-1][2] == g:
            runs[-1][1] = i
        else:
            runs.append([i, i, g])
    names = [r[2] for r in runs]
    # Drop the shared prefix ('wren_idle', 'wren_singLEFT' -> 'idle', 'singLEFT'), cut at a separator.
    prefix = os.path.commonprefix(names) if len(names) > 1 else ''
    prefix = prefix[:max(prefix.rfind('_'), prefix.rfind('-'), prefix.rfind(' ')) + 1]
    return [(a, b, (n[len(prefix):] or n)) for a, b, n in runs]


# ---------------------------------------------------------------- .aseprite writer

def ase_string(s):
    b = s.encode('utf-8')
    return struct.pack('<H', len(b)) + b


def chunk(ctype, data):
    return struct.pack('<IH', len(data) + 6, ctype) + data


def palette_chunk(colors):
    data = struct.pack('<III8x', len(colors), 0, len(colors) - 1)
    for r, g, b in colors:
        data += struct.pack('<HBBBB', 0, r, g, b, 255)
    return chunk(0x2019, data)


def layer_chunk(name):
    # flags 3 = visible + editable, normal layer, normal blend, full opacity
    return chunk(0x2004, struct.pack('<HHHHHHB3x', 3, 0, 0, 0, 0, 0, 255) + ase_string(name))


def tags_chunk(tags):
    data = struct.pack('<H8x', len(tags))
    for start, end, name in tags:
        data += struct.pack('<HHBH10x', start, end, 0, 0) + ase_string(name)
    return chunk(0x2018, data)


def cel_chunk(layer_index, img):
    """Compressed image cel, cropped to the visible pixels. None for an empty image."""
    bbox = img.getchannel('A').getbbox()
    if not bbox:
        return None
    crop = img.crop(bbox)
    data = struct.pack('<HhhBHh5xHH', layer_index, bbox[0], bbox[1], 255, 2, 0, crop.width, crop.height)
    return chunk(0x2005, data + zlib.compress(crop.tobytes()))


def write_aseprite(path, layer_names, frames, duration=100, tags=(), palette_hex=None):
    """
    Write an RGBA .aseprite file.
    frames: one list per frame with one RGBA image (or None) per layer; layer 0 is the bottom.
    """
    images = [img for frame in frames for img in frame if img is not None]
    w = max(img.width for img in images)
    h = max(img.height for img in images)
    if any(img.size != (w, h) for img in images):
        print(f'  note: inputs differ in size; canvas is {w}x{h}, everything is placed top-left')
    palette = build_palette(images, palette_hex)

    body = b''
    for i, frame in enumerate(frames):
        chunks = []
        if i == 0:
            chunks.append(palette_chunk(palette))
            chunks += [layer_chunk(n) for n in layer_names]
            if tags:
                chunks.append(tags_chunk(tags))
        chunks += [c for c in (cel_chunk(li, img) for li, img in enumerate(frame) if img is not None) if c]
        data = b''.join(chunks)
        body += struct.pack('<IHHH2xI', 16 + len(data), 0xF1FA, min(len(chunks), 0xFFFF),
                            duration, len(chunks)) + data

    # 128-byte header: 32 bpp, layer opacity valid, transparent index 0, 1:1 pixels, 16x16 grid
    header = struct.pack('<IHHHHHIHIIB3xHBBhhHH84x', 128 + len(body), 0xA5E0, len(frames), w, h,
                         32, 1, duration, 0, 0, 0, len(palette), 1, 1, 0, 0, 16, 16)
    with open(path, 'wb') as f:
        f.write(header + body)
    print(f'wrote {path} ({w}x{h}, {len(frames)} frame(s), {len(layer_names)} layer(s), '
          f'{len(palette)} colour(s){", tags " + ", ".join(t[2] for t in tags) if tags else ""})')


# ---------------------------------------------------------------- main

def main():
    ap = argparse.ArgumentParser(description='Turn pixel-art PNGs into .aseprite files.')
    ap.add_argument('inputs', nargs='+', help='PNG files and/or folders of PNGs')
    ap.add_argument('-o', '--out', help='output file (or output folder when converting several PNGs one by one)')
    mode = ap.add_mutually_exclusive_group()
    mode.add_argument('--frames', action='store_true', help='all inputs become frames of one file')
    mode.add_argument('--layers', action='store_true', help='all inputs become layers of one frame, first at the bottom')
    ap.add_argument('--sheet', help='slice each PNG into frames of this size, e.g. 32x32')
    ap.add_argument('--duration', type=int, default=100, help='frame duration in ms (default 100)')
    ap.add_argument('--tag', help="tag over all frames, or 'auto' for one tag per file name")
    ap.add_argument('--palette', nargs='+', help='hex colours to put first in the palette, in this order')
    ap.add_argument('--unscale', action='store_true', help='undo a nearest-neighbour upscale (for -big previews)')
    ap.add_argument('--bg', help="background colour to make transparent: a hex colour or 'auto' (top-left pixel)")
    ap.add_argument('--force', action='store_true', help='overwrite existing .aseprite files')
    args = ap.parse_args()

    paths = expand_inputs(args.inputs)
    if not paths:
        sys.exit('no PNG files found')
    sheet = None
    if args.sheet:
        m = re.fullmatch(r'(\d+)[xX](\d+)', args.sheet)
        if not m:
            sys.exit('--sheet must look like 32x32')
        sheet = (int(m.group(1)), int(m.group(2)))
        if args.layers:
            sys.exit('--sheet does not work with --layers')

    def frames_of(path):
        """(image, group name) for every frame in one input."""
        img = load(path, args.bg, args.unscale)
        cells = slice_sheet(img, *sheet, os.path.basename(path)) if sheet else [img]
        return [(c, base_name(path)) for c in cells]

    def save(out, layer_names, frames, groups):
        if os.path.exists(out) and not args.force:
            print(f'skipped {out} (already exists, use --force to overwrite)')
            return
        if not any(img for frame in frames for img in frame):
            print(f'skipped {out} (nothing visible)')
            return
        write_aseprite(out, layer_names, frames, args.duration, make_tags(groups, args.tag), args.palette)

    def default_out(path):
        return os.path.join(os.path.dirname(path), base_name(path) + '.aseprite')

    if args.layers:
        out = args.out or default_out(paths[0])
        imgs = [load(p, args.bg, args.unscale) for p in paths]
        names = [os.path.splitext(os.path.basename(p))[0] for p in paths]
        save(out, names, [imgs], [])
    elif args.frames:
        out = args.out or default_out(paths[0])
        items = [item for p in paths for item in frames_of(p)]
        save(out, [os.path.splitext(os.path.basename(out))[0]], [[img] for img, _ in items], [g for _, g in items])
    else:
        if args.out and len(paths) > 1:
            os.makedirs(args.out, exist_ok=True)
        for p in paths:
            stem = os.path.splitext(os.path.basename(p))[0]
            if args.out and len(paths) == 1:
                out = args.out
            else:
                out = os.path.join(args.out or os.path.dirname(p), stem + '.aseprite')
            items = frames_of(p)
            save(out, [stem], [[img] for img, _ in items], [g for _, g in items])


if __name__ == '__main__':
    main()
```

## Usage

```bash
# One sprite, saved next to it as wren-idle-32.aseprite
python png2aseprite.py wren-idle-32.png

# Every PNG in a folder, one .aseprite each (existing .aseprite files are skipped)
python png2aseprite.py path/to/sprites

# Frame PNGs into one animation, 150 ms per frame, one tag
python png2aseprite.py flame_0.png flame_1.png flame_2.png flame_3.png --frames --duration 150 --tag Burn

# Sheets into one character file, one tag per sheet (tags: idle, singLEFT)
python png2aseprite.py wren_idle.png wren_singLEFT.png --sheet 32x32 --frames --tag auto -o wren.aseprite

# Separate parts as layers, first file at the bottom
python png2aseprite.py fire_base.png fire_flame.png fire_glow.png --layers -o fire.aseprite

# An upscaled preview on magenta back to the native sprite
python png2aseprite.py wren-idle-32-big.png --unscale --bg auto -o wren.aseprite

# Palette in the Candle8 order, so the swatches match the area
python png2aseprite.py wren-idle-32.png --force --palette 42333c 9a5552 cd8769 eac378 5c668a 58979d 79d86d e0f0af
```

Flags: `-o` (output file, or a folder when converting several PNGs one by one), `--frames`, `--layers`, `--sheet WxH`, `--duration MS` (default 100), `--tag NAME` or `--tag auto`, `--palette HEX...`, `--unscale`, `--bg HEX|auto`, `--force` (overwrite).

## Naming

- `--frames` and `--layers` without `-o` name the file after the first input, minus its frame number (`flame_0.png` > `flame.aseprite`).
- `--tag auto` makes one tag per run of frames from the same file name, minus the frame number and the shared prefix: `wren_idle_0..3` and `wren_singLEFT_0..1` become tags `idle` and `singLEFT`. That matches the Character Art Scope plan (one file per character, tagged ranges).
- Layers are named after their PNG.

## Tips

- **It never overwrites** an existing `.aseprite` unless you pass `--force`, so a batch run can't wipe a file you already worked on by hand.
- **Sizes:** inputs of different sizes share a canvas the size of the biggest one, placed top-left. Keep frames and layers the same size (the battle background rule is 384x216 for every layer).
- **Semi-transparent pixels** (like a soft glow) are kept as they are.
- **After opening in Aseprite:** Sprite > Color Mode > Indexed locks drawing to the palette if you want that while cleaning up.
- **Single file by hand:** opening a PNG in Aseprite and saving as `.aseprite` does the same. The script wins for batches, frames with tags, layers and previews, and when Claude does the conversion.
