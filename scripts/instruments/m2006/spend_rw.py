# (2006) 合流（波288）：腕 Z の --rewritten-tables spend_s@<この台本> の検算の台本（c288pi の宣言を渡すため・合流が書いた）。
# c288pi は EconomyStep.cs:1693 で、不在地主の産地の請求の spend の行（kind=extra・止まった工場の再開の発注）を在地の持ち主の層から首都の投資家の層へ付け直した。
# 検算：①その行（kind=extra・slotName＝止まった工場の再開の発注）を除いた行は、基準と腕で順序つきでバイト一致。
#       ②その行は (bucket, firstQuarter, lastQuarter, nationUid) ごとに、全ての階級の和（pay・qty・receipt・stateTake）が一致（相対 1e-7＋絶対 1e-6＝表の 10 桁の丸めの和）。
# 使い方：python -I -X utf8 spend_rw.py <基準の spend_s?.tsv> <腕の spend_s?.tsv>  → 0＝宣言どおり・1＝外れ（最初の行に理由）
import sys

SLOT = '止まった工場の再開の発注'


def load(p):
    with open(p, 'rb') as f:
        lines = f.read().split(b'\n')
    head = lines[0].rstrip(b'\r').decode('utf-8').split('\t')
    ix = {k: i for i, k in enumerate(head)}
    other, sums, nre = [], {}, 0
    for raw in lines[1:]:
        if not raw.strip():
            continue
        c = raw.rstrip(b'\r').decode('utf-8').split('\t')
        if c[ix['kind']] == 'extra' and c[ix['slotName']] == SLOT:
            nre += 1
            k = (c[ix['bucket']], c[ix['firstQuarter']], c[ix['lastQuarter']], c[ix['nationUid']])
            s = sums.setdefault(k, [0.0, 0.0, 0.0, 0.0])
            for j, col in enumerate(('payPerMonth', 'qtyPerMonth', 'receiptPerMonth', 'stateTakePerMonth')):
                v = float(c[ix[col]])
                if v == v:
                    s[j] += v
            continue
        other.append(raw.rstrip(b'\r'))
    return lines[0].rstrip(b'\r'), other, sums, nre


def main():
    hb, ob, sb, nb = load(sys.argv[1])
    ha, oa, sa, na = load(sys.argv[2])
    if hb != ha:
        print('見出しが違う'); return 1
    if ob != oa:
        n = next((i for i, (x, y) in enumerate(zip(ob, oa)) if x != y), min(len(ob), len(oa)))
        print(f'付け直しの行の外が違う（行 {n}・基準 {len(ob)} 行・腕 {len(oa)} 行）'); return 1
    if set(sb) != set(sa):
        print(f'付け直しの行の (窓・国) の集合が違う（基準 {len(sb)}・腕 {len(sa)}）'); return 1
    worst = 0.0
    for k in sb:
        for x, y in zip(sb[k], sa[k]):
            d = abs(x - y)
            if d > 1e-6 + 1e-7 * max(abs(x), abs(y)):
                print(f'付け直しの行の階級の和が違う {k} 基準 {x} 腕 {y}'); return 1
            worst = max(worst, d)
    print(f'宣言どおり：付け直しの行の外 {len(ob)} 行がバイト一致・付け直しの行 基準 {nb}／腕 {na}・(窓・国) {len(sb)} 組の階級の和が一致（最大の差 {worst:.3g}）')
    return 0


sys.exit(main())
