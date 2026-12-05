# (1634) c191fd の〈働いたか〉の判定の台本：事前登録 measurements/m1634_20261205_prereg_fd.txt 追記 3 の W1〜W3 と同じ式（腕の前に固定・動かさない）。
#   読むのは aib_s だけ（M と S11 の両方の生にある表）。エンジンの関数は呼ばない。
# 使い方: python -I -X utf8 judge_fd.py armM=<ins> baseM=<ins> armS=<ins> baseS=<ins> [m=1-10] [s=11-20]
#   合流の M（種 1〜10）と S11（種 11〜20）の腕を、それぞれの基線（M＝D:/PoB_work/keep_1633/base_ins・S11＝E:/PoB_work/keep_1633/a11）と並べる。
#   W1（着工の純増）：AI の着工 1900〜1949 年の和の種の中央値の比（腕÷基線）＝M と S11 を合わせた 20 種で 1.10 以上、かつ M と S11 のそれぞれで 1.00 以上。
#   W2（道が通った確かめ・W1 の代わりにはならない）：州の最良の数の比（20 種）1.08 以上、かつ待ちのある州の着工の割合（腕の 20 種の中央値）0.08〜0.40。
#   W3（詰まった待ちの錠が出ていない）：AI の +1 が拒まれた回数（refusedCount）の比（20 種）3.0 未満。
#   〈働いた〉＝W1 かつ W2 かつ W3。そうでなければ〈働いていない〉＝採らない（2 の⑯ を閉じる）。
#   記録：枠で落ちた回（skipRoomCount）の比・予算で戻った回の比・腕の待ちの理由の内訳（予算〔建材の採算〕・国庫・門）・着工しない待ちの予約が入口の支出に占める割合。
import csv, os, sys, statistics as st
csv.field_size_limit(10**9)
SHARE = 0.10   # SelfPlay.FacilityBuildOutlayShare（入口の月の枠＝0.10×buffer）
COLS = ('startedCount', 'bestRegionCount', 'skipRoomCount', 'refusedCount', 'returnFundingCount',
        'pendRegionStartedCount', 'pendAffordLowCount', 'pendTreasuryLowCount', 'pendGateClosedCount', 'pendIdleOtherCount', 'pendBuildingCount')

def fl(x):
    try: return float(x)
    except Exception: return float('nan')

def seed(ins, s):
    d = {c: 0.0 for c in COLS}
    have = set()
    idle = spend = 0.0
    p = f'{ins}/aib_s{s}.tsv'
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            if not (1900 <= int(r['year']) <= 1949): continue
            for c in COLS:
                if c in r: have.add(c); d[c] += fl(r[c])
            if 'pendIdleOutlayPerMonth' in r:
                enters = fl(r['calls']) - fl(r['returnFundingCount'])
                e = enters * (SHARE * fl(r['bufferEntryMean']) - fl(r['roomEntryPerMonthMean']))   # 入口の支出（工事＋待ちの予約）の和
                x = fl(r['pendIdleOutlayPerMonth'])
                if enters > 0 and e == e and x == x: idle += x; spend += e
    for c in COLS:
        if c not in have: d[c] = float('nan')
    d['idleShare'] = idle / spend if spend > 0 else float('nan')
    d['pendStartShare'] = d['pendRegionStartedCount'] / d['startedCount'] if d['startedCount'] > 0 else float('nan')
    return d

def med(per, k):
    xs = [p[k] for p in per if p is not None and p[k] == p[k]]
    return st.median(xs) if xs else float('nan')

def ratio(a, b, k):
    x, y = med(a, k), med(b, k)
    return x / y if y and y == y and y > 0 else float('nan')

def rng(t):
    a, b = t.split('-'); return range(int(a), int(b) + 1)

def main():
    kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
    sm, ss = rng(kw.get('m', '1-10')), rng(kw.get('s', '11-20'))
    aM = [seed(kw['armM'], s) for s in sm]; bM = [seed(kw['baseM'], s) for s in sm]
    aS = [seed(kw['armS'], s) for s in ss]; bS = [seed(kw['baseS'], s) for s in ss]
    a20, b20 = aM + aS, bM + bS
    print(f'# armM {kw["armM"]}  baseM {kw["baseM"]}  armS {kw["armS"]}  baseS {kw["baseS"]}')
    miss = sum(1 for p in a20 + b20 if p is None)
    print(f'欠けた種の表\t{miss}')
    rM, rS, r20 = ratio(aM, bM, 'startedCount'), ratio(aS, bS, 'startedCount'), ratio(a20, b20, 'startedCount')
    best20 = ratio(a20, b20, 'bestRegionCount')
    ps20 = med(a20, 'pendStartShare')
    ref20 = ratio(a20, b20, 'refusedCount')
    w1 = r20 >= 1.10 and rM >= 1.00 and rS >= 1.00
    w2 = best20 >= 1.08 and 0.08 <= ps20 <= 0.40
    w3 = ref20 < 3.0
    print(f'W1 着工の比\t20 種 {r20:.3f}（1.10 以上）\tM {rM:.3f}・S11 {rS:.3f}（各 1.00 以上）\t{"当たり" if w1 else "外れ"}')
    print(f'W2 最良の数の比\t20 種 {best20:.3f}（1.08 以上）\t待ちのある州の着工の割合 {ps20:.3f}（0.08〜0.40）\t{"当たり" if w2 else "外れ"}')
    print(f'W3 拒まれた +1 の比\t20 種 {ref20:.3f}（3.0 未満）\t{"当たり" if w3 else "外れ"}')
    print(f'判定\t{"働いた" if (w1 and w2 and w3) else "働いていない＝採らない（2 の⑯ を閉じる）"}')
    print('# 記録（採否に使わない）')
    print(f'枠で落ちた回の比（20 種）\t{ratio(a20, b20, "skipRoomCount"):.3f}\t最良の数の比 {best20:.3f} と同じ大きさなら〈最良は増えたが枠で落ちた〉')
    print(f'予算で戻った回の比（20 種）\t{ratio(a20, b20, "returnFundingCount"):.3f}')
    for k in ('pendBuildingCount', 'pendGateClosedCount', 'pendAffordLowCount', 'pendTreasuryLowCount', 'pendIdleOtherCount'):
        print(f'腕の {k}（1900〜1949 の和・20 種の中央値）\t{med(a20, k):.4g}')
    print(f'着工しない待ちの予約÷入口の支出（腕・20 種の中央値）\t{med(a20, "idleShare"):.3f}')

main()
