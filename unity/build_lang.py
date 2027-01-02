#!/usr/bin/env python3
"""收集 Unity 程式裡 T("…") 的文字，合併 src/lang.txt 和 unity/lang.txt，產生 Assets/Resources/lang.txt（Tab 分隔：繁中、簡中、英、日、韓）。缺翻譯會直接失敗。"""
import pathlib, re, sys
U = pathlib.Path(__file__).resolve().parent; root = U.parent; ns = {}
b = (root / 'build.py').read_text(encoding='utf-8'); exec(b[b.index('TW = '):b.index('rows = ')], ns)  # 共用網頁版的簡體字表
D = {}
for p in (root / 'src/lang.txt', U / 'lang.txt'):
    for l in p.read_text(encoding='utf-8').split('\n'):
        if l and l[0] != '#' and ' | ' in l: w = l.split(' | '); assert len(w) == 4, l; D[w[0]] = w
keys = []; cjk = re.compile('[\u4e00-\u9fff]')
for p in sorted((U / 'Assets/Scripts').rglob('*.cs')):
    t = re.sub(r'^\s*//.*$', '', p.read_text(encoding='utf-8'), flags=re.M)
    S = re.findall(r'"((?:[^"\\]|\\.)*)"', t)
    left = [s for s in S if cjk.search(s)]
    if p.name not in ('Art.cs', 'Lang.cs'): keys += left
keys = [k for k in dict.fromkeys(keys) if k != '夜市彈珠王']
miss = [k for k in keys if k not in D]
if miss: print('缺翻譯：\n' + '\n'.join(miss)); sys.exit(1)
out = []
for k in keys:
    w = D[k]; row = [k, ns['hans'](k)] + w[1:]; assert len({tuple(sorted(re.findall(r'\{\d\}', x))) for x in row}) == 1 and not any('\t' in x for x in row), row; out.append('\t'.join(row))
(U / 'Assets/Resources/lang.txt').write_text('\n'.join(out) + '\n', encoding='utf-8'); print('✓ 翻譯', len(out), '句 × 5 種語言')
unused = [l.split(' | ')[0] for l in (U / 'lang.txt').read_text(encoding='utf-8').split('\n') if ' | ' in l and l[0] != '#' and l.split(' | ')[0] not in keys]
if unused: print('沒用到：', unused)
