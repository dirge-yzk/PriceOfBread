"""(2251) 線 c348sc の世界での効きを、種の揺れの入らない所だけで読む（記録だけ・門ではない・腕の前に書いた）。
使い方：python -I -X utf8 sc_first.py <基準の生> <腕の生> <種の始め> <種の終わり>
1) 基準で途中に建った国が無い種（1・2・5）だけ、全ての表を基準とバイトで比べる（一致・違う・腕だけ・基準だけ）。ほかの種は軌道が分かれる見込みなので大きさだけを比べる。
2) invfin（為替・国の締めごと）を行の順に比べ、基準と最初に違う行（四半期・締めの番号・年・国・列）を出す。
3) pinit の途中で建った国の一番早い物と、その国の 2 回目の締めの為替を基準と腕で 1 対 1 に並べる。軌道が分かれた後の国は対にしない。
4) その国のその年の為替の偏りの列（s4cost の fxBiasPinnedShare・fxBiasMeanRaw）。"""
# (2328) 印：m2326 から後の生（木 5fdb28119 以後）では使えない。建国の国が親から物価を継ぎ（(2322) c363nb 項 1）、助走を継いだ国の pinit の最初の行が出ない＝3) の〈途中で建った国の一番早い物〉の読みが合わない。
import filecmp, glob, os, re, sys
print('sc_first.py：m2326 から後の生では使えない＝建国の国が物価を継ぎ pinit の最初の行が出ない（(2322)）。m2321 までの生だけに掛ける', file=sys.stderr)
B, A, S0, S1 = sys.argv[1].rstrip('/'), sys.argv[2].rstrip('/'), int(sys.argv[3]), int(sys.argv[4])
def rows(d, t, s):
    p = f'{d}/{t}_s{s}.tsv'
    if not os.path.exists(p): return []
    with open(p, encoding='utf-8') as f: return [l.rstrip('\n').split('\t') for l in f]
for s in range(S0, S1 + 1):
    nm = lambda d: {re.sub(r'_s\d+\.tsv$', '', os.path.basename(p)) for p in glob.glob(f'{d}/*_s{s}.tsv')}
    b, a = nm(B), nm(A); same, diff = [], []
    full = not [r for r in rows(B, 'pinit', s)[1:] if r[0] != 'w0']
    eq = (lambda p, q: filecmp.cmp(p, q, shallow=False)) if full else (lambda p, q: os.path.getsize(p) == os.path.getsize(q))
    for t in sorted(b & a): (same if eq(f'{B}/{t}_s{s}.tsv', f'{A}/{t}_s{s}.tsv') else diff).append(t)
    print(f'種 {s}\t共通 {len(b & a)}・{"バイト一致" if full else "大きさが同じ"} {len(same)}・違う {len(diff)}\t腕だけ {sorted(a - b)}\t基準だけ {sorted(b - a)}' + (f'\t違う表 {diff}' if len(diff) <= 25 else ''))
    x, y = rows(B, 'invfin', s), rows(A, 'invfin', s); h = x[0]; hit = None
    for i in range(1, max(len(x), len(y))):
        if i >= len(x) or i >= len(y): hit = (i, 'どちらかが短い', '', '', '', []); break
        if x[i] != y[i]:
            hit = (i, x[i][0], x[i][1], x[i][2], x[i][3], [(h[k], x[i][k], y[i][k]) for k in range(len(h)) if x[i][k] != y[i][k]][:4]); break
    print('  為替の表の最初の違い\t' + ('無し（全行一致）' if hit is None else f'行 {hit[0]} 四半期 {hit[1]} 締め {hit[2]} {hit[3]} 年 {hit[4]} {hit[5]}'))
    for d, tag in ((B, '基準'), (A, '腕')):
        new = [r for r in rows(d, 'pinit', s)[1:] if r[0] != 'w0']
        print(f'  途中で基準を置いた国（{tag}）\t{len(new)}\t' + ' '.join(f'{r[1]}:{r[2]}' for r in new[:9]))
        if new:
            n = new[0][1]; z = [r for r in (x if d == B else y)[1:] if r[3] == n][:4]
            print(f'    一番早い国 {n} の締めごとの為替\t' + ' '.join(f'{r[0]}={r[4]}' for r in z))
            c = rows(d, 's4cost', s); i1, i2, i3 = (c[0].index(k) for k in ('fxBiasObs', 'fxBiasPinnedShare', 'fxBiasMeanRaw'))
            print('    為替の偏り（年 観測の数 留めの割合 平均の生の値）\t' + ' / '.join(f'{r[0]} {r[i1]} {r[i2]} {r[i3]}' for r in [r for r in c[1:] if r[2] == n][:2]))
