# (1680) 合流：fc (1677) が .cost の件数の行の名から旗名を消した（MultiNationSim.cs の CostLedger.Names）＝腕 Z は --cost-allow 主食の台帳と配り直し で鍵の違いを許す。
# この台本は、許した行について〈新の名の行の件数・係数・秒〉が〈基準の旧の名の行〉と同じ字かを確かめる（名を変えただけなら同じ）。違えば rc=1（恒等でない）。
# 使い方：python -I -X utf8 costrow.py <腕の .cost> <基準の .cost> [<名の頭>=主食の台帳と配り直し]
import sys
def rows(p, head):
    out = []
    for ln in open(p, 'rb').read().decode('utf-8').split('\n'):
        ln = ln.rstrip('\r')
        if ln.startswith('  ' + head):
            f = ln.strip().split('\t'); out.append((f[0], '\t'.join(f[1:])))
    return out
head = sys.argv[3] if len(sys.argv) > 3 else '主食の台帳と配り直し'
a, b = rows(sys.argv[1], head), rows(sys.argv[2], head)
print(f'腕 {len(a)} 行・基準 {len(b)} 行')
for (na, va), (nb, vb) in zip(a, b):
    print(f'  腕 {na[:40]}… {va}\n  基 {nb[:40]}… {vb}\n  値 {"同じ" if va == vb else "違う"}')
ok = len(a) == len(b) == 1 and a[0][1] == b[0][1]
print('判定：' + ('同じ（名だけが違う）' if ok else '違う'))
sys.exit(0 if ok else 1)
