"""Draw docs/keyboard.svg: the C64 keyboard with the PC keys that type each key.
Run from the project root: python tools/keyboard_svg.py. The table follows src/keyboard.fs."""
from xml.sax.saxutils import escape

U = 52          # one key unit in pixels
GAP = 4
H = 66         # key height
X0, Y0 = 20, 70
# (C64 legend, width in units, JIS key, US key); None: same as the legend (letters, digits)
ROWS = [
    [("←", 1, "半/全", "`"), *[(d, 1, None, None) for d in "1234567890"],
     ("+", 1, "-", "-"), ("-", 1, "^", "="), ("£", 1, "¥", "—"),
     ("CLR\nHOME", 1, "Home", "Home"), ("INST\nDEL", 1, "BS", "BS")],
    [("CTRL", 1.5, "Tab", "Tab"), *[(c, 1, None, None) for c in "QWERTYUIOP"],
     ("@", 1, "@", "["), ("*", 1, "[", "]"), ("↑", 1, "ろ/End", "End"),
     ("RESTORE", 1.5, "PageUp", "PageUp")],
    [("RUN\nSTOP", 1, "Esc", "Esc"), ("SHIFT\nLOCK", 1, "—", "—"),
     *[(c, 1, None, None) for c in "ASDFGHJKL"],
     (":", 1, ";", ";"), (";", 1, ":", "'"), ("=", 1, "]", "\\"), ("RETURN", 2, "Enter", "Enter")],
    [("C=", 1, "左Ctrl", "左Ctrl"), ("SHIFT", 1.5, "左Shift", "左Shift"),
     *[(c, 1, None, None) for c in "ZXCVBNM"],
     (",", 1, None, None), (".", 1, None, None), ("/", 1, None, None),
     ("SHIFT", 1.5, "右Shift", "右Shift"), ("CRSR\n↑↓", 1, "↓ ↑", "↓ ↑"), ("CRSR\n←→", 1, "→ ←", "→ ←")],
]
FKEYS = [("f1\nf2", "F1 F2"), ("f3\nf4", "F3 F4"), ("f5\nf6", "F5 F6"), ("f7\nf8", "F7 F8")]
JIS, US, BOTH = "#1565c0", "#d35400", "#555"

out = []
def text(x, y, s, size, color="#222", weight="normal"):
    out.append(f'<text x="{x:.1f}" y="{y:.1f}" font-size="{size}" fill="{color}" '
               f'font-weight="{weight}" text-anchor="middle">{escape(s)}</text>')

def key(x, y, w, legend, jis, us, fill="#f4efe6"):
    pw = w * U - GAP
    out.append(f'<rect x="{x:.1f}" y="{y}" width="{pw:.1f}" height="{H - GAP}" rx="6" '
               f'fill="{fill}" stroke="#6b5b45" stroke-width="1.5"/>')
    cx = x + pw / 2
    lines = legend.split("\n")
    big = 20 if len(lines) == 1 and len(lines[0]) <= 2 else 12
    top = y + (24 if jis is not None else 34) - (7 if len(lines) > 1 else 0)
    for i, line in enumerate(lines):
        text(cx, top + i * 13, line, big, weight="bold")
    if jis is None:
        return
    if jis == us:
        text(cx, y + H - 12, jis, 12, BOTH)
    else:
        text(cx, y + H - 22, jis, 12, JIS, "bold")
        text(cx, y + H - 9, us, 12, US, "bold")

y = Y0
for row in ROWS:
    x = X0
    for legend, w, jis, us in row:
        key(x, y, w, legend, jis, us)
        x += w * U
    y += H
key(X0 + 3.5 * U, y, 9, "SPACE", "Space", "Space")
fx = X0 + 16 * U + 24
for i, (legend, pc) in enumerate(FKEYS):
    key(fx, Y0 + i * H, 1.4, legend, pc, pc, fill="#e8dcc8")

width = int(fx + 1.4 * U + 20)
height = Y0 + 5 * H + 60
text(width / 2, 32, "C64 のキーと、それを入力する PC のキー(位置対応)", 18, weight="bold")
ly = height - 28
out.append(f'<rect x="{X0}" y="{ly - 11}" width="12" height="12" fill="{JIS}"/>')
out.append(f'<text x="{X0 + 18}" y="{ly}" font-size="12" fill="#222">JIS キーボード</text>')
out.append(f'<rect x="{X0 + 130}" y="{ly - 11}" width="12" height="12" fill="{US}"/>')
out.append(f'<text x="{X0 + 148}" y="{ly}" font-size="12" fill="#222">US キーボード</text>')
out.append(f'<rect x="{X0 + 260}" y="{ly - 11}" width="12" height="12" fill="{BOTH}"/>')
out.append(f'<text x="{X0 + 278}" y="{ly}" font-size="12" fill="#222">共通。'
           '英字・数字・, . / は同じ位置。— は割り当てなし。f2・f4・f6・f8 は Shift 付き</text>')

svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" '
       f'viewBox="0 0 {width} {height}" font-family="Segoe UI, Meiryo, Hiragino Sans, sans-serif">\n'
       f'<rect width="100%" height="100%" fill="#ffffff"/>\n'
       f'<rect x="{X0 - 10}" y="{Y0 - 10}" width="{16 * U + 16}" height="{5 * H + 16}" rx="10" fill="#8a7a64"/>\n'
       + "\n".join(out) + "\n</svg>\n")
open("docs/keyboard.svg", "w", encoding="utf-8", newline="\n").write(svg)
print("docs/keyboard.svg", width, height)
