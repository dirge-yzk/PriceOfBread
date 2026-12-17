# (2011) 合流：c289ar/absrent_rw.py の写しを締めた（反証役 v 中 1＝月数は基準と文字で一致・腕に無い行は許さない・送りと埋めの差の行を分けて数える）。
# 元の注：(2010) c289ar：腕 Z の --rewritten-tables absrent_s@<この台本> の検算の台本。使い方：python -I -X utf8 absrent_rw.py <基準の absrent_s?.tsv> <腕の absrent_s?.tsv>  → 0＝宣言どおり・1＝外れ
# 宣言：sentNet と filledByCapital が、移す前の額から実際に移った額へ変わった（月数は持ち主が居る州だけ）。
# 検算：①行の鍵 (year,quarter,nation,region) は基準と腕で同じ（腕に無い行は 基準の billAbs・billLocal が 0 の行だけ）。②billAbs・billLocal・nAbsProducers は一致。
#       ③（締めた形）months は文字で一致・腕の sentNet・filledByCapital は基準以下（実際に移った額は移す前の額を超えない）。差のある行の数を最後に出す（読み物）。
import sys

def load(p):
    with open(p, 'rb') as f:
        L = f.read().split(b'\n')
    head = L[0].rstrip(b'\r').decode().split('\t')
    ix = {k: i for i, k in enumerate(head)}
    rows = {}
    for raw in L[1:]:
        if not raw.strip():
            continue
        c = raw.rstrip(b'\r').decode().split('\t')
        rows[tuple(c[ix[k]] for k in ('year', 'quarter', 'nation', 'region'))] = c
    return head, ix, rows

def main():
    hb, ix, b = load(sys.argv[1]); ha, _, a = load(sys.argv[2])
    if hb != ha:
        print('見出しが違う'); return 1
    nd = 0; nsep = {'sentNet': 0, 'filledByCapital': 0}
    for k, c in a.items():
        if k not in b:
            print(f'腕にだけある行 {k}'); return 1
    for k, cb in b.items():
        ca = a.get(k)
        if ca is None:
            print(f'腕に無い行がある（月数が違う） {k}'); return 1
        for n in ('billAbs', 'billLocal', 'nAbsProducers', 'months'):
            if ca[ix[n]] != cb[ix[n]]:
                print(f'{n} が違う {k} 基準 {cb[ix[n]]} 腕 {ca[ix[n]]}'); return 1
        diff = False
        for n in ('sentNet', 'filledByCapital'):
            x, y = float(cb[ix[n]]), float(ca[ix[n]])
            if y > x + 1e-6 + 1e-7 * abs(x):
                print(f'{n} が基準より大きい {k} 基準 {x} 腕 {y}'); return 1
            if ca[ix[n]] != cb[ix[n]]:
                diff = True; nsep[n] += 1
        nd += diff
    print(f'宣言どおり：{len(b)} 行・送る額か埋める額が違う行 {nd}（送る額 {nsep["sentNet"]}・埋める額 {nsep["filledByCapital"]}）・月数は全行一致')
    return 0

sys.exit(main())
