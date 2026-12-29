#!/usr/bin/env python3
"""產生標題招牌（五種語言的 SVG，文字已轉成外框，不需要字型），寫進 src/index.html 的 LOGO。
改完樣式後執行：python3 src/logo.py && python3 build.py"""
import json, pathlib, re
from ctypes import *
FT = CDLL('libfreetype.so.6'); LIB = c_void_p(); FT.FT_Init_FreeType(byref(LIB)); FT.FT_Get_Char_Index.argtypes = [c_void_p, c_ulong]; FT.FT_Load_Glyph.argtypes = [c_void_p, c_uint, c_int]; V = POINTER(c_long * 2)
class Funcs(Structure): _fields_ = [('m', CFUNCTYPE(c_int, V, c_void_p)), ('l', CFUNCTYPE(c_int, V, c_void_p)), ('q', CFUNCTYPE(c_int, V, V, c_void_p)), ('c', CFUNCTYPE(c_int, V, V, V, c_void_p)), ('shift', c_int), ('delta', c_long)]
class Font:
    def __init__(s, path):
        s.f = c_void_p(); assert not FT.FT_New_Face(LIB, path.encode(), 0, byref(s.f)); s.em = cast(s.f.value + 136, POINTER(c_ushort))[0]
    def glyph(s, ch): # 回傳 [(指令, 點…)]，字型單位；位移依 FreeType 2 的 64 位元結構
        g = FT.FT_Get_Char_Index(s.f, ord(ch)); assert g, '字型沒有這個字：' + ch; assert not FT.FT_Load_Glyph(s.f, g, 1); out = []
        k = lambda n: lambda *a: out.append((n, *[(v[0][0], v[0][1]) for v in a[:-1]])) or 0
        T = dict(Funcs._fields_); fn = Funcs(*[T[n](k(n.upper())) for n in 'mlqc'], 0, 0); slot = cast(s.f.value + 152, POINTER(c_void_p))[0]; assert not FT.FT_Outline_Decompose(c_void_p(slot + 200), byref(fn), None); return out
ZH = Font('/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc'); EN = Font('/usr/share/fonts/opentype/inter/Inter-Black.otf')
num = lambda v: ('%.1f' % v).rstrip('0').rstrip('.')
# (文字, 字高, 上下位移)：重點字大一點，其餘高低錯落
NAMES = {
 'zh-Hant': [('夜', 60, -3), ('市', 60, 3), ('彈', 76, 0), ('珠', 76, 0), ('王', 76, 0)],
 'zh-Hans': [('夜', 60, -3), ('市', 60, 3), ('弹', 76, 0), ('珠', 76, 0), ('王', 76, 0)],
 'ja': [('ビ', 58, -2), ('ー', 58, 0), ('玉', 72, 0), ('キ', 58, 2), ('ン', 58, -2), ('グ', 58, 2)],
 'ko': [('구', 74, -2), ('슬', 74, 2), ('왕', 80, 0)],
 'en': [(c, 60, 0) for c in 'Marble'] + [(' ', 20, 0)] + [(c, 60, 0) for c in 'King']}
def glyphs(lg):
    f = EN if lg == 'en' else ZH; x = 0; out = []
    for ch, size, dy in NAMES[lg]:
        if ch == ' ': x += size; continue
        g = f.glyph(ch); P = [p for c in g for p in c[1:]]; x0, x1 = min(p[0] for p in P), max(p[0] for p in P); y0, y1 = min(p[1] for p in P), max(p[1] for p in P); s = size / f.em
        base = 73 if lg == 'en' else 52 + (y0 + y1) / 2 * s # 中日韓以字身置中，英文對齊基線
        out += [('Z' if c[0] == 'M' and i else '') + c[0] + ' '.join(num(x + (a - x0) * s) + ' ' + num(base + dy - b * s) for a, b in c[1:]) for i, c in enumerate(g)] + ['Z']; x += (x1 - x0) * s + (5 if lg == 'en' else 5)
    return ''.join(out), x - 5
def logo(lg):
    d, w = glyphs(lg); L = 46; W = round(L + w + 34)
    return (f'<svg viewBox="0 0 {W} 104" preserveAspectRatio="xMinYMid" aria-hidden="true"><defs>'
     '<linearGradient id="lgy" x1="0" y1="0" x2="0" y2="1"><stop offset=".1" stop-color="#fff6c8"/><stop offset=".5" stop-color="#ffd93f"/><stop offset=".95" stop-color="#ffa510"/></linearGradient>'
     '<radialGradient id="lgl" cx=".35" cy=".3" r=".8"><stop offset="0" stop-color="#ffc9b8"/><stop offset=".45" stop-color="#ff2f1c"/><stop offset="1" stop-color="#a00a02"/></radialGradient>'
     '<radialGradient id="lgg"><stop offset="0" stop-color="#ff6a3c" stop-opacity=".8"/><stop offset="1" stop-color="#ff6a3c" stop-opacity="0"/></radialGradient>'
     '<radialGradient id="lgm" cx=".34" cy=".3" r=".75"><stop offset="0" stop-color="#e6fbff"/><stop offset=".4" stop-color="#4fbce2"/><stop offset=".85" stop-color="#0d5c96"/><stop offset="1" stop-color="#06365e"/></radialGradient>'
     f'<path id="lgt" d="{d}"/></defs>'
     # 燈籠
     '<g transform="translate(23 40)"><circle r="40" fill="url(#lgg)"/><path d="M0 -40V-22" stroke="#ffd93f" stroke-width="3"/><path d="M0 22V48M-7 22V43M7 22V43" stroke="#ffb31a" stroke-width="3.5" stroke-linecap="round"/><ellipse rx="22" ry="20" fill="url(#lgl)"/><path d="M-10 -18Q-19 0 -10 18M0 -20V20M10 -18Q19 0 10 18" fill="none" stroke="#7d0a04" stroke-width="1.8" opacity=".6"/><rect x="-11" y="-25" width="22" height="7" rx="2" fill="#ffd93f"/><rect x="-11" y="18" width="22" height="7" rx="2" fill="#ffb31a"/></g>'
     # 字：暗紅厚度、紅邊、金字
     f'<g transform="translate({L} 0)" stroke-linejoin="round"><use href="#lgt" y="6" fill="#5c0b07" stroke="#5c0b07" stroke-width="17"/><use href="#lgt" fill="#b01a10" stroke="#b01a10" stroke-width="17"/><use href="#lgt" fill="url(#lgy)" stroke="url(#lgy)" stroke-width="{1.5 if lg == "en" else 3.2}"/></g>'
     # 彈珠
     f'<g transform="translate({W-20} 21)"><circle r="19" fill="#5c0b07"/><circle r="17" fill="url(#lgm)"/><path d="M-10 3C-7 -8 6 -10 11 -3C6 -4 -2 -2 -10 3Z" fill="#ffe36b" opacity=".9"/><path d="M-7 8C-1 1 8 1 12 4C8 9 -1 12 -7 8Z" fill="#ff8f7a" opacity=".9"/><ellipse cx="-7" cy="-9" rx="5" ry="3" transform="rotate(-38 -7 -9)" fill="#fff"/></g></svg>')
if __name__ == '__main__':
    p = pathlib.Path(__file__).parent / 'index.html'; t = p.read_text()
    t, n = re.subn(r'^const LOGO=.*$', lambda m: 'const LOGO=' + json.dumps({k: logo(k) for k in NAMES}, ensure_ascii=False, separators=(',', ':')) + ';', t, flags=re.M); assert n == 1, '找不到 const LOGO='
    p.write_text(t)
