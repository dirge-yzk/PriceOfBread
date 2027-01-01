# (2447) 義務教育と健康保険（薬代）の、請求×支払い率と同じ月の払いのずれ（記録だけ・門ではない・上がっても失敗と読まない：量は先月の値のため）。c392ps/read_edu.py に、反証役の求めた薬代の読みを足した形。
#   python -I -X utf8 read_claims.py <計器つきの生のフォルダ> [初めの種=1] [終わりの種=10]
# 教育の払い＝−ledgerEducationPerMonth。薬代の払い＝−ledgerWelfarePerMonth−claimWelfarePerMonth×payRateShare（給付の払いは請求×率ちょうど＝Fiscal.PayRelief）。ずれ＝Σ|請求×率−払い|÷Σ払い（国×月の全行・自国の通貨のままの和）。列の名は前の生（claimLastMonth…）と (2445) からの生の両方を受ける。
import csv, sys
from multiprocessing import Pool
PER = ((1783, 1799), (1800, 1849), (1850, 1899), (1900, 1949))


def f(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) != float('inf') else 0.0


def pick(ix, *names): return next(ix[n] for n in names if n in ix)


def one(path):
    o = {p: [0.0] * 8 for p in PER}
    with open(path, encoding='utf-8-sig', newline='') as h:
        r = csv.reader(h, delimiter='\t'); ix = {k: i for i, k in enumerate(next(r))}
        e = pick(ix, 'claimEducationPerMonth', 'claimLastMonthEducationPerMonth'); m = pick(ix, 'claimMedicineSubsidyPerMonth', 'claimLastMonthWelfareSubsidyPerMonth')
        y, q, l, w, cw = (ix[k] for k in ('year', 'payRateShare', 'ledgerEducationPerMonth', 'ledgerWelfarePerMonth', 'claimWelfarePerMonth'))
        for x in r:
            p = next((a for a in PER if a[0] <= int(x[y]) <= a[1]), None)
            if p is None: continue
            k = f(x[q]); t = o[p]; a, pa = f(x[e]) * k, -f(x[l]); b, pb = f(x[m]) * k, -f(x[w]) - f(x[cw]) * k
            for i, v in enumerate((abs(a - pa), pa, a, abs(b - pb), pb, b, k < 1, 1)): t[i] += v
    return o


if __name__ == '__main__':
    d = sys.argv[1]; a, b = (int(x) for x in (sys.argv[2:4] or (1, 10)))
    with Pool(5) as pool: res = pool.map(one, [f'{d}/fiscal_s{s}.tsv' for s in range(a, b + 1)])
    g = lambda x, y: f'{x / y:.3f}' if y > 0 else '-'
    print('期間\t教育のずれ÷払い\t教育の請求×率÷払い\t薬代のずれ÷払い\t薬代の請求×率÷払い\t率<1の行\t行\t種ごとの教育のずれ\t種ごとの薬代のずれ')
    for p in PER:
        s = [sum(o[p][k] for o in res) for k in range(8)]
        print(f'{p[0]}-{p[1]}', g(s[0], s[1]), g(s[2], s[1]), g(s[3], s[4]), g(s[5], s[4]), int(s[6]), int(s[7]), ' '.join(g(o[p][0], o[p][1]) for o in res), ' '.join(g(o[p][3], o[p][4]) for o in res), sep='\t')
