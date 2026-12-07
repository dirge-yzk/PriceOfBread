# (1684) 合流：uw の P6（事前登録 [19] の中 2）＝統一で名乗る国（北ドイツ連邦・ドイツ・イタリア）が種ごとに現れたか・最初の年を、基線の生と腕の生に同じ定義で掛けて並べる（記録だけ・採否に使わない）。
# 読むのは nation_s の列 nation と displayName（どちらかが名に一致した最初の行の年）。エンジンの関数は読まない。
# 使い方：python -I -X utf8 formcount.py <基線の生> <腕の生> <種の起点> [種の数=10]
import sys, os
NAMES = ['北ドイツ連邦', 'ドイツ', 'イタリア']
def first_years(d, sd):
    p = os.path.join(d, f'nation_s{sd}.tsv')
    if not os.path.exists(p):
        return None
    lines = open(p, 'rb').read().decode('utf-8').splitlines()
    h = lines[0].split('\t'); iy = h.index('year'); i1 = h.index('nation'); i2 = h.index('displayName')
    out = {}
    for ln in lines[1:]:
        f = ln.split('\t')
        if len(f) <= i2:
            continue
        for n in NAMES:
            if n not in out and (f[i1] == n or f[i2] == n):
                out[n] = f[iy]
    return out
base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3]); n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
for tag, d in (('基線', base), ('腕', arm)):
    cnt = {k: 0 for k in NAMES}; rows = []
    for sd in range(sb, sb + n):
        fy = first_years(d, sd)
        if fy is None:
            rows.append(f'  種 {sd} 表なし'); continue
        for k in fy:
            cnt[k] += 1
        rows.append(f'  種 {sd} ' + '・'.join(f'{k} {fy.get(k, "-")}' for k in NAMES))
    print(f'[{tag}] {d}\n  名乗った種の数 ' + '・'.join(f'{k} {cnt[k]}/{n}' for k in NAMES))
    print('\n'.join(rows))
