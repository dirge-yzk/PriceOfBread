# (1923) c270sm 紙の台本：補助の上乗せの大きさと、組合が合法か容認の国×年に落ちる分を種ごとに数える（記録・門ではない）。
# 呼び方：python -I -X utf8 paper_sm.py <基線の生> [<腕の生>|-] [種の起点=1] [種の数=10]
# 読む表：fiscal_s<n>.tsv（月×国・ledgerSubsidyPerMonth＝国庫の補助の欄・ledgerStateFactoryPerMonth＝国営の欄〔追記 3：案 C の 2 の 68 は補助の欄でなく国営の欄の戻りを動かす〕）・sbu_s<n>.tsv（四半期×国・law・regionMonths・wageGain）。
import sys, os, csv

def seed_stats(d, s):
    fp = os.path.join(d, f"fiscal_s{s}.tsv"); up = os.path.join(d, f"sbu_s{s}.tsv")
    if not (os.path.exists(fp) and os.path.exists(up)):
        return None
    legal = set(); wage = 0.0; wage_sub = 0.0
    with open(up, encoding="utf-8", newline="") as f:
        for r in csv.DictReader(f, delimiter="\t"):
            if float(r["regionMonths"]) > 0:
                legal.add((r["nation"], r["year"]))
            wage += float(r["wageGain"])
    sub = 0.0; sub_legal = 0.0; months = 0; months_sub = 0; sfac = 0.0
    with open(fp, encoding="utf-8", newline="") as f:
        for r in csv.DictReader(f, delimiter="\t"):
            v = -float(r["ledgerSubsidyPerMonth"]); months += 1   # 台帳の欄は支出が負＝正の支出へ直す
            sfac += float(r["ledgerStateFactoryPerMonth"])   # 国営の欄は台帳の符号のまま（国庫の側から見た正味）
            if v > 0:
                months_sub += 1
            sub += v
            if (r["nation"], r["year"]) in legal:
                sub_legal += v
    return dict(sub=sub, sub_legal=sub_legal, wage=wage, months=months, months_sub=months_sub, legal_ny=len(legal), sfac=sfac)

def main():
    a = sys.argv[1:]
    if not a:
        print(__doc__ or "引数：<基線の生> [<腕の生>|-] [種の起点] [種の数]"); sys.exit(2)
    base = a[0]; arm = a[1] if len(a) > 1 and a[1] != "-" else None
    s0 = int(a[2]) if len(a) > 2 else 1; n = int(a[3]) if len(a) > 3 else 10
    print("seed\tside\tsubsidySum\tsubsidyInUnionLegalNY\tlegalShare\tunionWageGainSum\tmonthsWithSubsidy\tmonths\tunionLegalNY\tledgerStateFactorySum")
    tot = {}
    for s in range(s0, s0 + n):
        for side, d in (("base", base), ("arm", arm)):
            if d is None:
                continue
            st = seed_stats(d, s)
            if st is None:
                print(f"{s}\t{side}\tMISSING"); continue
            sh = st["sub_legal"] / st["sub"] if st["sub"] > 0 else 0.0
            print(f"{s}\t{side}\t{st['sub']:.6g}\t{st['sub_legal']:.6g}\t{sh:.4f}\t{st['wage']:.6g}\t{st['months_sub']}\t{st['months']}\t{st['legal_ny']}\t{st['sfac']:.6g}")
            t = tot.setdefault(side, [0.0, 0.0, 0.0, 0.0])
            t[0] += st["sub"]; t[1] += st["sub_legal"]; t[2] += st["wage"]; t[3] += st["sfac"]
    for side, t in tot.items():
        print(f"TOTAL\t{side}\t{t[0]:.6g}\t{t[1]:.6g}\t{(t[1] / t[0] if t[0] > 0 else 0):.4f}\t{t[2]:.6g}\t\t\t\t{t[3]:.6g}")
    if "base" in tot and "arm" in tot and tot["base"][0] > 0:
        print(f"RATIO\tarm/base\tsubsidy={tot['arm'][0] / tot['base'][0]:.4f}\tunionWage={(tot['arm'][2] / tot['base'][2] if tot['base'][2] > 0 else float('nan')):.4f}\tstateFactory={(tot['arm'][3] / tot['base'][3] if tot['base'][3] != 0 else float('nan')):.4f}")

if __name__ == "__main__":
    main()
