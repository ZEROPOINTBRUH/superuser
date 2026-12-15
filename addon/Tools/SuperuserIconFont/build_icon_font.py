#!/usr/bin/env python3
"""Builds Superuser's icon font from its SVG art.

Clients joining a server don't receive loose SVGs (they live in an in-memory file system the image loader can't read),
but they do receive fonts. So every icon is drawn as a glyph of one TrueType font instead:

  Assets/ui/actions/*.svg          action and section icons, 24 grid, 1.5 strokes
  Assets/ui/branding/superuser-mark.svg   the logo mark, 64 grid
    -> strokes turned into outlines (picosvg, the same caps, joins and widths), overlaps merged (skia-pathops)
    -> Assets/fonts/superuser-icons/SuperuserIcons.ttf   family "Superuser Icons", one glyph per icon at U+E000 + n
       (Private Use Area, names in alphabetical order), each glyph filling a 1 em square like the SVG's view box
    -> Assets/Code/UI/Controls/SuperuserIconGlyphs.csx   icon name -> its character, for SuperuserIcons

Run after adding or changing an SVG, and commit the three outputs together:

  python3 -m venv /tmp/iconfont-venv
  /tmp/iconfont-venv/bin/pip install -r Tools/SuperuserIconFont/requirements.txt
  /tmp/iconfont-venv/bin/python Tools/SuperuserIconFont/build_icon_font.py

The output is byte-for-byte reproducible from the SVGs with the pinned requirements.
"""

import pathlib
import re
import sys

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.areaPen import AreaPen
from fontTools.pens.cu2quPen import Cu2QuPen
from fontTools.pens.recordingPen import RecordingPen
from fontTools.pens.reverseContourPen import ReverseContourPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.svgLib.path import parse_path
from fontTools.ttLib import newTable
from fontTools.ttLib.tables._g_a_s_p import GASP_DOGRAY, GASP_SYMMETRIC_SMOOTHING
from picosvg.svg import SVG
from picosvg.svg_pathops import union

ROOT = pathlib.Path(__file__).resolve().parents[2]
ACTIONS = ROOT / "Assets/ui/actions"
BRANDING = [ROOT / "Assets/ui/branding/superuser-mark.svg"]
FONT_DIR = ROOT / "Assets/fonts/superuser-icons"
FONT = FONT_DIR / "SuperuserIcons.ttf"
GLYPHS_CSX = ROOT / "Assets/Code/UI/Controls/SuperuserIconGlyphs.csx"

FAMILY = "Superuser Icons"
UPM = 2400  # 100 units per unit of the 24 grid
FIRST_CODEPOINT = 0xE000
MAX_ERROR = 1.0  # font units allowed between a cubic curve and its quadratic replacement
FIXED_TIME = 0  # head created/modified: fixed so the file is reproducible
NAME_RE = re.compile(r"^[a-z0-9]+(-[a-z0-9]+)*$")

COPYRIGHT = (
    "Superuser icons by chomnr. Some outlines derive from Lucide (https://lucide.dev): "
    "Copyright (c) Cole Bemis 2013-2022 (Feather, MIT) and Lucide Contributors 2022, ISC licence."
)
LICENCE = (
    "ISC licence for the Lucide-derived icons: Permission to use, copy, modify, and/or distribute this software for any "
    "purpose with or without fee is hereby granted, provided that the above copyright notice and this permission notice "
    "appear in all copies. See Assets/ui/actions/LICENSES.md."
)


def sources():
    """(icon name, svg path), sorted by name; the order fixes each icon's code point."""
    found = {p.stem: p for p in ACTIONS.glob("*.svg")}
    for path in BRANDING:
        if path.stem in found:
            sys.exit(f"icon name clash: {path.stem}")
        found[path.stem] = path
    for name in found:
        if not NAME_RE.match(name):
            sys.exit(f"icon name must be lower-case words joined by '-': {name}")
    return sorted(found.items())


def outline(path):
    """The SVG as one filled outline (svg commands) and its view box size."""
    text = path.read_text(encoding="utf-8").replace("currentColor", "#FFFFFF")
    svg = SVG.fromstring(text).topicosvg()
    view_box = svg.view_box()
    if view_box.x != 0 or view_box.y != 0 or view_box.w != view_box.h:
        sys.exit(f"{path.name}: the view box must be a square at 0,0")
    shapes = [shape.as_cmd_seq() for shape in svg.shapes()]
    if not shapes:
        sys.exit(f"{path.name}: nothing to draw")
    merged = list(union(shapes, ["nonzero"] * len(shapes)))
    return merged, view_box.w


def glyph(path):
    commands, size = outline(path)
    d = " ".join(cmd + " " + " ".join(f"{v:g}" for v in args) for cmd, args in commands)
    scale = UPM / size

    recorded = RecordingPen()
    # SVG y runs down from the top; a glyph's y runs up from the baseline, which sits at the em's bottom
    parse_path(d, TransformPen(recorded, (scale, 0, 0, -scale, 0, UPM)))

    area = AreaPen()
    recorded.replay(area)
    tt = TTGlyphPen(None)
    # TrueType wants outer contours clockwise (negative area); the flip may have turned them round
    target = ReverseContourPen(tt) if area.value > 0 else tt
    recorded.replay(Cu2QuPen(target, MAX_ERROR, reverse_direction=False))
    return tt.glyph()


def build_font(icons):
    glyph_names = [".notdef"] + [name.replace("-", "_") for name, _ in icons]
    fb = FontBuilder(UPM, isTTF=True)
    fb.setupGlyphOrder(glyph_names)
    fb.setupCharacterMap({FIRST_CODEPOINT + i: glyph_names[i + 1] for i in range(len(icons))})

    empty = TTGlyphPen(None).glyph()
    glyphs = {".notdef": empty}
    for (name, path), glyph_name in zip(icons, glyph_names[1:]):
        glyphs[glyph_name] = glyph(path)
    fb.setupGlyf(glyphs)
    glyf = fb.font["glyf"]
    metrics = {}
    for n in glyph_names:
        glyf[n].recalcBounds(glyf)
        metrics[n] = (UPM, getattr(glyf[n], "xMin", 0))
    fb.setupHorizontalMetrics(metrics)

    # One line is exactly one em: the glyph square fills the line box, so a label's font-size is the icon's size
    fb.setupHorizontalHeader(ascent=UPM, descent=0, lineGap=0)
    fb.setupNameTable({
        "copyright": COPYRIGHT,
        "familyName": FAMILY,
        "styleName": "Regular",
        "uniqueFontIdentifier": "SuperuserIcons-Regular",
        "fullName": FAMILY + " Regular",
        "psName": "SuperuserIcons-Regular",
        "version": "Version 1.000",
        "licenseDescription": LICENCE,
    })
    fb.setupOS2(
        sTypoAscender=UPM, sTypoDescender=0, sTypoLineGap=0,
        usWinAscent=UPM, usWinDescent=0,
        fsSelection=0x40 | 0x80,  # REGULAR, USE_TYPO_METRICS
        version=4, usWeightClass=400, achVendID="CHMR",
        ulUnicodeRange1=0, ulUnicodeRange2=1 << (60 - 32),  # bit 60: Private Use Area
    )
    fb.setupPost(keepGlyphNames=True)
    fb.setupMaxp()
    font = fb.font
    font["head"].created = FIXED_TIME
    font["head"].modified = FIXED_TIME
    font["head"].fontRevision = 1.0

    gasp = newTable("gasp")
    gasp.gaspRange = {0xFFFF: GASP_DOGRAY | GASP_SYMMETRIC_SMOOTHING}
    font["gasp"] = gasp
    return font


def glyphs_csx(icons):
    cases = "\n".join(
        f'\t\t\tcase "{name}": return "\\u{FIRST_CODEPOINT + i:04X}";' for i, (name, _) in enumerate(icons)
    )
    return (
        "// Generated by Tools/SuperuserIconFont/build_icon_font.py from Assets/ui/actions/*.svg and the branding mark:\n"
        "// don't edit, run the generator.\n"
        "/// <summary>\n"
        "/// The icon font's characters (<c>Assets/fonts/superuser-icons</c>, family \"Superuser Icons\"), one per icon name.\n"
        "/// </summary>\n"
        "public static class SuperuserIconGlyphs\n"
        "{\n"
        "\t/// <summary>The character that draws <paramref name=\"icon\"/> (\"close\"), or \"\" for a name the font doesn't have.</summary>\n"
        "\tpublic static string Of( string icon )\n"
        "\t{\n"
        "\t\tswitch ( icon )\n"
        "\t\t{\n"
        f"{cases}\n"
        "\t\t\tdefault: return \"\";\n"
        "\t\t}\n"
        "\t}\n"
        "}\n"
    )


def main():
    icons = sources()
    font = build_font(icons)
    FONT_DIR.mkdir(parents=True, exist_ok=True)
    font.save(FONT, reorderTables=True)
    (FONT_DIR / "LICENSES.md").write_text(
        (ACTIONS / "LICENSES.md").read_text(encoding="utf-8"), encoding="utf-8", newline="\n"
    )
    GLYPHS_CSX.write_text(glyphs_csx(icons), encoding="utf-8", newline="\n")
    print(f"{len(icons)} icons -> {FONT.relative_to(ROOT)} ({FONT.stat().st_size} bytes), {GLYPHS_CSX.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
