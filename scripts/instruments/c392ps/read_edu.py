# (2445) c392ps 教育の請求と払いのずれの読み手（記録だけ・門ではない）。
#   python -I -X utf8 read_edu.py <計器つきの生のフォルダ> [初めの種=1] [終わりの種=10]
# 数＝Σ|請求×支払い率−同じ月の払い|÷Σ払い（払い＝国庫の台帳 ledgerEducationPerMonth の符号を返した数・国×月の全行）を 4 つの期間ごとに出す。
# 列の名は両方を受ける：(2445) から claimEducationPerMonth（今の値段×量）・前の生は claimLastMonthEducationPerMonth（先月の払い÷先月の率）。薬代は claimMedicineSubsidyPerMonth・claimLastMonthWelfareSubsidyPerMonth。
# 薬代の払いは台帳 ledgerWelfarePerMonth に給付と混ざるので、ずれは読まず請求の大きさだけを出す。
import csv, os, sys
from multiprocessing import Pool
PER = ((1783, 1799), (1800, 1849), (1850, 1899), (1900, 1949))
def f(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) != float('inf') else 0.0
def pick(ix, *names):
    for n in names:
        if n in ix: return ix[n]
    raise SystemExit(f'列が無い：{names}')
def one(path):
    o = {p: [0.0] * 6 for p in PER}   # |ずれ|・払い・請求×率・率<1 の行・行・薬代の請求
    with open(path, encoding='utf-8') as h:
        r = csv.reader(h, delimiter='\t'); ix = {k: i for i, k in enumerate(next(r))}
        e = pick(ix, 'claimEducationPerMonth', 'claimLastMonthEducationPerMonth'); m = pick(ix, 'claimMedicineSubsidyPerMonth', 'claimLastMonthWelfareSubsidyPerMonth')
        y, q, l = ix['year'], ix['payRateShare'], ix['ledgerEducationPerMonth']
        for x in r:
            p = next((a for a in PER if a[0] <= int(x[y]) <= a[1]), None)
            if p is None: continue
            rate = f(x[q]); c = f(x[e]) * rate; paid = -f(x[l]); t = o[p]
            t[0] += abs(c - paid); t[1] += paid; t[2] += c; t[3] += rate < 1; t[4] += 1; t[5] += f(x[m])
    return o
if __name__ == '__main__':
    d = sys.argv[1]; a = int(sys.argv[2]) if len(sys.argv) > 2 else 1; b = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    with Pool(min(6, b - a + 1)) as pool: res = pool.map(one, [os.path.join(d, f'fiscal_s{s}.tsv') for s in range(a, b + 1)])
    print('期間\tずれ÷払い\t請求×率÷払い\t率<1の行\t行\t種ごとのずれ÷払い')
    for p in PER:
        s = [sum(o[p][k] for o in res) for k in range(6)]
        per = ' '.join(f'{o[p][0] / o[p][1]:.3f}' if o[p][1] > 0 else 'nan' for o in res)
        print(f'{p[0]}-{p[1]}\t{s[0] / s[1] if s[1] else float("nan"):.3f}\t{s[2] / s[1] if s[1] else float("nan"):.3f}\t{s[3]}\t{s[4]}\t{per}')
