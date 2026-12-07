# (1684) 合流：fk (1682) が .cost の件数の行の名から旗名を消した（MultiNationSim.cs の CostLedger.Names の 2 行）＝腕 Z は --cost-allow で鍵の違いを許す。
# この台本は、許した行ごとに〈新の名の行の件数・係数・秒〉が〈基準の旧の名の行〉と同じ字かを確かめる（名を変えただけなら同じ）。違えば rc=1（恒等でない）。m1680/costrow.py の写しを名の頭 2 本へ。
# 使い方：python -I -X utf8 costrow.py <腕の .cost> <基準の .cost>
import sys
HEADS = ['清算：A-1 の生産者の一覧と', '清算：A-1 の写しを 0 へ戻した生産者']
def rows(p, head):
    out = []
    for ln in open(p, 'rb').read().decode('utf-8').split('\n'):
        ln = ln.rstrip('\r')
        if ln.startswith('  ' + head):
            f = ln.strip().split('\t'); out.append((f[0], '\t'.join(f[1:])))
    return out
ok = True
for head in HEADS:
    a, b = rows(sys.argv[1], head), rows(sys.argv[2], head)
    print(f'[{head}] 腕 {len(a)} 行・基準 {len(b)} 行')
    for (na, va), (nb, vb) in zip(a, b):
        print(f'  腕 {na[:50]}… {va}\n  基 {nb[:50]}… {vb}\n  値 {"同じ" if va == vb else "違う"}')
    ok = ok and len(a) == len(b) == 1 and a[0][1] == b[0][1]
print('判定：' + ('同じ（名だけが違う）' if ok else '違う'))
sys.exit(0 if ok else 1)
