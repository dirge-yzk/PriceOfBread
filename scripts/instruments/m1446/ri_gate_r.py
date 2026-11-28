# (1446) 合流：c155ri/ri_gate.py の写し（種の起点 SB だけ足した・門は同じ）
# (1442) c155ri 腕 B の門（事前登録 measurements/m1442_20261128_prereg_ri.txt の〈史実の桁の線〉と〈作る物の大きさの下限〉）。
# 使い方：python ri_gate.py <腕の ins> <基線の ins>
# G1 下限：10 種の 1913 年の RailTrack（trrail_s の railTrackEnd）の和が基線の 1/10 以上。
# G2 史実の桁：英・米・普・露・仏の 1913 年の線路の長さ（10 種の平均×k・k＝1.14498 km／単位を腕の前に固定）が史実の 1/10〜10 倍。
#    基線ですでに帯の外の国（米）は〈元からの弱さ〉＝記録。
# 記録：非有限の railTrackEnd の行の数。新÷旧（和）。
import sys, csv, collections, math, os
SB = int(os.environ.get("SB", "1"))   # (1446) 合流の写し：種の起点（S11 は 11）
arm, base = sys.argv[1], sys.argv[2]
K = 1.14498
HIST = {'イギリス': 38000, 'アメリカ': 400000, 'プロイセン': 40000, 'ロシア': 70000, 'フランス': 40800}
def read(raw):
    T = collections.defaultdict(float); bad = 0; seeds = 0
    for s in range(SB, SB + 10):
        try: f = open(f"{raw}/trrail_s{s}.tsv", newline='', encoding='utf-8')
        except FileNotFoundError: continue
        seeds += 1
        with f:
            rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
            for row in rd:
                try: v = float(row[ix['railTrackEnd']])
                except Exception: v = float('nan')
                if not math.isfinite(v): bad += 1; continue
                if row[ix['year']] != '1913': continue
                T[row[ix['nation']]] += v; T['*'] += v
    return T, bad, seeds
A, abad, an = read(arm); B, bbad, bn = read(base)
fail = 0
print(f"種の数 腕 {an}・基線 {bn}・非有限の railTrackEnd の行 腕 {abad}・基線 {bbad}")
lo = B['*'] / 10
ok = A['*'] >= lo
fail += 0 if ok else 1
print(f"G1 1913 年の RailTrack の 10 種の和：腕 {A['*']:.6g}・基線 {B['*']:.6g}・新÷旧 {A['*'] / B['*'] if B['*'] else float('nan'):.3f}・下限 {lo:.6g} → {'通る' if ok else '落ちる'}")
print("G2 国\t腕 km\t基線 km\t史実 km\t腕の比\t基線の比\t判定")
for n, h in HIST.items():
    ak = A[n] / max(an, 1) * K; bk = B[n] / max(bn, 1) * K
    ar, br = ak / h, bk / h
    inb = 0.1 <= br <= 10; ina = 0.1 <= ar <= 10
    if not inb: v = '記録（基線ですでに帯の外＝元からの弱さ）'
    elif ina: v = '通る'
    else: v = '落ちる'; fail += 1
    print(f"G2 {n}\t{ak:.5g}\t{bk:.5g}\t{h}\t{ar:.3f}\t{br:.3f}\t{v}")
print("全体：" + ("通る" if fail == 0 else f"落ちる {fail}"))
sys.exit(0 if fail == 0 else 1)
