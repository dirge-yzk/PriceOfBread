# (1442) c155ri 記録：(1437) の名簿の州（q1c_rows.tsv＝種×州・tier）の型 K（本国格）と型 C（植民地格）で、1870〜1950 年の railTrackEnd÷needEnd の中央と
# procureGot÷procureWant（州の在庫から届いた割合の和）を腕と基線で並べる（読むだけ）。
import sys, csv, statistics as st, collections
arm, base, roster = sys.argv[1], sys.argv[2], sys.argv[3]
typ = {}
for r in csv.DictReader(open(roster, encoding='utf-8'), delimiter='\t'): typ[(r['seed'], r['region'])] = 'K' if r['tier'] in ('Core', 'Integrated') else 'C'
def read(raw):
    phi = collections.defaultdict(list); got = collections.defaultdict(float); want = collections.defaultdict(float)
    for s in range(1, 11):
        with open(f"{raw}/trrail_s{s}.tsv", newline='', encoding='utf-8') as f:
            rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
            for row in rd:
                t = typ.get((str(s), row[ix['region']]))
                if t is None or int(row[ix['year']]) < 1870: continue
                try: tr = float(row[ix['railTrackEnd']]); nd = float(row[ix['needEnd']])
                except Exception: continue
                if nd > 0: phi[t].append(tr / nd)
                try: got[t] += float(row[ix['procureGotUnitsPerYear']] or 0); want[t] += float(row[ix['procureWantUnitsPerYear']] or 0)
                except Exception: pass
    return phi, got, want
A = read(arm); B = read(base)
print("型\t腕 φ の中央\t基線 φ の中央\t腕 届き÷want\t基線 届き÷want\t行（腕・基線）")
for t in ('K', 'C'):
    pa, pb = A[0][t], B[0][t]
    print(f"{t}\t{st.median(pa) if pa else float('nan'):.3f}\t{st.median(pb) if pb else float('nan'):.3f}\t{A[1][t] / A[2][t] if A[2][t] else float('nan'):.3f}\t{B[1][t] / B[2][t] if B[2][t] else float('nan'):.3f}\t{len(pa)}・{len(pb)}")
