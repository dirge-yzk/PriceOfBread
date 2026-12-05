# (1625) c189sw 予言の当たり外れ（記録・採否は合流の M と S11 の止める線と単体の機構の試験）。read_sw.sh の出力フォルダを読む（エンジンの関数を呼ばない）。
#   使い方: python -I -X utf8 judge_sw.py <出力フォルダ> [band=lo,hi]   （band＝国営の席の割合 1950 年の腕の帯・M は 0.45,0.75・S11 は渡さない＝基線より下がるかだけ）
import sys, re
O = sys.argv[1]
kw = dict(a.split('=', 1) for a in sys.argv[2:] if '=' in a)
band = tuple(float(x) for x in kw['band'].split(',')) if 'band' in kw else None

def rows(name):
    try:
        return open(f'{O}/{name}', encoding='utf-8').read().splitlines()
    except OSError:
        return []

def h24(side, key, year):
    ls = rows('head24.txt')
    hdr = next((l.split('\t') for l in ls if l.startswith('side\tkey\t')), None)
    for l in ls:
        c = l.split('\t')
        if hdr and len(c) > 2 and c[0] == side and c[1] == key:
            return float(c[hdr.index(str(year))])
    return float('nan')

def hr(side, key, year):
    ls = rows('head_read.txt')
    hdr = next((l.split('\t') for l in ls if l.startswith('side\tkey\t')), None)
    for l in ls:
        c = l.split('\t')
        if hdr and len(c) > 2 and c[0] == side and c[1] == key:
            return float(c[hdr.index(str(year))].split(' ')[0])
    return float('nan')

def vbx(key):
    for l in rows('vb_extra.txt'):
        c = l.split('\t')
        if c[0] == key:
            return float(c[1]), float(c[2])
    return float('nan'), float('nan')

def gdp(side):
    for l in rows('gdpgrow.txt'):
        if l.startswith(side + '\t'):
            m = re.search(r'中央 ([0-9.]+)', l)
            if m:
                return float(m.group(1))
    return float('nan')

def mark(ok):
    return '当たり' if ok else '外れ'

out = []
sa, sb = h24('arm', 'share', 1950), h24('base', 'share', 1950)
if band:
    out.append(f'P1 国営の席の割合 1950 年 腕 {sa:.4g}（基線 {sb:.4g}）帯 {band[0]}〜{band[1]}：{mark(band[0] <= sa <= band[1])}')
else:
    out.append(f'P1 国営の席の割合 1950 年 腕 {sa:.4g}＜基線 {sb:.4g}：{mark(sa < sb)}')
rb, ra = vbx('stateReg1950')
if band:   # M：事前登録 §6 の帯（P2 110〜155・P3 の上 6.9e4）も見る（反証役の低 3）
    out.append(f'P2 国営が過半の州 1950 年 腕 {ra:.4g}（基線 {rb:.4g}）帯 110〜155：{mark(110 <= ra <= 155)}')
else:
    out.append(f'P2 国営が過半の州 1950 年 腕 {ra:.4g}＜基線 {rb:.4g}：{mark(ra < rb)}')
ca, cb = hr('arm', 'capK', 1930), hr('base', 'capK', 1930)
if band:
    out.append(f'P3 資本家の層 1930 年 腕 {ca:.4g}（基線 {cb:.4g}）帯 基線より上〜6.9e4：{mark(cb < ca <= 6.9e4)}')
else:
    out.append(f'P3 資本家の層 1930 年 腕 {ca:.4g}＞基線 {cb:.4g}：{mark(ca > cb)}')
ga, gb = gdp('arm'), gdp('base')
out.append(f'P4 世界の実質 GDP の伸び 1850→1950 腕 {ga:.3g}・基線 {gb:.3g}（記録・向きの予言なし）')
da = sum(h24('arm', 'stDone', y) for y in (1910, 1920, 1930, 1940, 1950))
db = sum(h24('base', 'stDone', y) for y in (1910, 1920, 1930, 1940, 1950))
out.append(f'P5 国営の完成の数 1900〜1949 年（10 年ごとの種の中央の和）腕 {da:.4g}＞基線 {db:.4g}（建て直しの置き換え）：{mark(da > db)}')
for l in rows('statefac.txt'):
    if '1920〜1939' in l or l.startswith('#'):
        out.append('P6 記録 statefac ' + l.strip())
for l in rows('extra_sw.txt'):   # 反証役の中 1・中 2 の記録（R1 目標 1 の割合・R2 1950 年の待ち・R3 1930〜1950 の AI の着工・R4 建設の支出）
    c = l.split('\t')
    if c[0] == 'R1' or (c[0] == 'R2' and c[1] == '1950') or (c[0] in ('R3', 'R4') and c[1] == '1930〜1950'):
        out.append('記録 ' + l.strip())
print('\n'.join(out))
