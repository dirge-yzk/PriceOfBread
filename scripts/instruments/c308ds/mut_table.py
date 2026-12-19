# (2081) c308ds 突然変異の表：盤の木の trx から TE2・TE1・D1〜D4 の赤と緑を形ごとに並べる。
#   呼び方：python -I -X utf8 mut_table.py <作業フォルダ> <名 …>（名＝board_pre board_new board_mu131 …）
import sys, re, os
W = sys.argv[1]; tags = sys.argv[2:]
keys = ['TE1_', 'TE2_', 'TE3_', 'TE5_', 'TE6_', 'D1_', 'D2_', 'D3_', 'D4_']
print('形\t' + '\t'.join(k.rstrip('_') for k in keys) + '\t他の赤')
for t in tags:
    p = os.path.join(W, t + '.trx')
    if not os.path.exists(p): print(t + '\t欠け'); continue
    s = open(p, encoding='utf-8').read()
    res = {}
    for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]*)"[^>]*outcome="(\w+)"', s):
        res[m.group(1).split('.')[-1]] = m.group(2)
    row, other = [], []
    for k in keys:
        v = [o for n, o in res.items() if n.startswith(k)]
        row.append('—' if not v else ('緑' if all(o == 'Passed' for o in v) else '赤'))
    for n, o in res.items():
        if o != 'Passed' and not any(n.startswith(k) for k in keys): other.append(n[:40])
    print(t + '\t' + '\t'.join(row) + '\t' + (','.join(other) or '0'))
