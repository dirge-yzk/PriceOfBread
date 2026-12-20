# (2131) 合流：.cost の 2 本を行ごとに比べ、件数の列が全ての行で一致するか・単価と推定の秒の列が違う行はどれかを出す。
#   python -I -X utf8 scripts/instruments/m2131/costcmp.py <腕の .cost> <基準の .cost> [単価が変わってよい行の旧の単価,...]
#   件数の列の違いが 1 本でもあれば、または予言に無い行の単価が違えば、終了コード 1。
import re, sys

def rows(p):
    out, est, on, fid = {}, None, False, []
    for ln in open(p, encoding='utf-8').read().split('\n'):
        ln = ln.rstrip('\r')
        if ln.startswith('  名前\t件数'):
            on = True; continue
        if ln.startswith('推定の計算量'):
            on = False
            m = re.search(r'推定の計算量（1試合）: ([\d.]+) 秒', ln); est = m.group(1) if m else ln; continue
        if on and ln.startswith('  '):
            f = ln.strip().split('\t'); out[f[0]] = f[1:]
        if re.match(r'^  seed\d+\texact', ln): fid.append(ln)
    return out, est, fid

a, ea, fa = rows(sys.argv[1]); b, eb, fb = rows(sys.argv[2])
allowed = set(x for x in (sys.argv[3].split(',') if len(sys.argv) > 3 else []) if x)
bad = 0
print(f'行の数 腕 {len(a)}・基準 {len(b)}')
if set(a) != set(b):
    print('行の名前の集合が違う'); bad = 1
cnt_diff = [k for k in sorted(set(a) & set(b)) if a[k][0] != b[k][0]]
print(f'件数の列が違う行 {len(cnt_diff)} 本')
for k in cnt_diff[:6]: print('  ', k[:50], a[k][0], b[k][0])
if cnt_diff: bad = 1
for k in sorted(set(a) & set(b)):
    if a[k][1:] != b[k][1:]:
        ok = len(b[k]) > 1 and b[k][1].strip() in allowed
        print(('  予言どおり ' if ok else '  予言の外 ') + k[:40] + f'  件数 {a[k][0]}  単価 {b[k][1]}→{a[k][1]}  秒 {b[k][2]}→{a[k][2]}')
        if not ok: bad = 1
print(f'推定 基準 {eb} 秒 → 腕 {ea} 秒（差 {float(ea) - float(eb):+.1f}）')
print('種ごとの忠実度の行 ' + ('一致' if fa == fb else '違う') + f'（{len(fa)} 行）')
if fa != fb: bad = 1
print('判定：' + ('件数の列・忠実度は一致・違いは予言した単価の行と推定の秒だけ' if not bad else '予言の外の違いあり'))
sys.exit(bad)
