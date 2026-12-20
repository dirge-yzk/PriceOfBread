# (2139) c323uh 紙の台本：組合の頭数を月の締めの後の実際の量へ（root1221_window.md 案 E の組合の分）
# 使い方：python -I -X utf8 paper_uh.py <基線の生> <腕の生> <種の起点> <種の数>
#   例（合流の M）：paper_uh.py D:/PoB_work/keep_2125/base_ins <M の ins> 1 10
#   例（S11）    ：paper_uh.py <S11 基線の ins> <S11 腕の ins> 11 10
# 読む表：sbu_s（組合の移転 wageGain・超過 excessSum・対象の数 eligN・この線の計器の列 uh*）・fslot_s（州の頭数 headsSum）。
# 出す物：期ごとの 腕÷基線 と、腕の計器の列（uhHeadsAct÷uhHeadsWin・uhAbsDiff÷uhHeadsWin・uhHeadsScaleNow÷uhHeadsAct）。
# 記録だけ（点の予言は門にしない）。〈働いた〉の観測量は 腕の uhAbsDiff÷uhHeadsWin（0 なら書き直しが効いていない）。
import csv, os, sys

PER = [(1783, 1819), (1820, 1859), (1860, 1899), (1900, 1950)]


def per(y):
    for i, (a, b) in enumerate(PER):
        if a <= y <= b:
            return i
    return None


def load(d, t, s, cols):
    p = os.path.join(d, f"{t}_s{s}.tsv")
    out = [[0.0] * len(cols) for _ in PER]
    have = None
    if not os.path.exists(p):
        return None, None
    with open(p, encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t")
        h = next(r)
        idx = {c: i for i, c in enumerate(h)}
        have = [c in idx for c in cols]
        for row in r:
            try:
                k = per(int(row[idx["year"]]))
            except (ValueError, KeyError, IndexError):
                continue
            if k is None:
                continue
            for j, c in enumerate(cols):
                if have[j]:
                    try:
                        out[k][j] += float(row[idx[c]])
                    except (ValueError, IndexError):
                        pass
    return out, have


def ratio(a, b):
    return f"{a / b:.4f}" if b else "-"


def main():
    sys.stdout.reconfigure(newline="\n")   # measurements/ は LF
    base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    sb = ["wageGain", "excessSum", "eligN", "uhN", "uhHeadsWin", "uhHeadsAct", "uhAbsDiff", "uhHeadsScaleNow"]
    fs = ["headsSum"]
    tot_b = [[0.0] * len(sb) for _ in PER]
    tot_a = [[0.0] * len(sb) for _ in PER]
    fb = [0.0] * len(PER)
    fa = [0.0] * len(PER)
    seeds = 0
    print("seed\tperiod\twageGain(arm/base)\texcessSum(arm/base)\teligN(arm/base)\tfslotHeads(arm/base)\tarm_uhAct/uhWin\tarm_uhAbsDiff/uhWin\tarm_uhScaleNow/uhAct\tarm_uhN")
    for s in range(s0, s0 + n):
        b, _ = load(base, "sbu", s, sb)
        a, ha = load(arm, "sbu", s, sb)
        bf, _ = load(base, "fslot", s, fs)
        af, _ = load(arm, "fslot", s, fs)
        if b is None or a is None or bf is None or af is None:
            print(f"{s}\t欠け（表が無い）")
            continue
        seeds += 1
        for k in range(len(PER)):
            for j in range(len(sb)):
                tot_b[k][j] += b[k][j]
                tot_a[k][j] += a[k][j]
            fb[k] += bf[k][0]
            fa[k] += af[k][0]
            uh = ha[4]
            print(f"{s}\t{PER[k][0]}-{PER[k][1]}\t{ratio(a[k][0], b[k][0])}\t{ratio(a[k][1], b[k][1])}\t{ratio(a[k][2], b[k][2])}\t{ratio(af[k][0], bf[k][0])}\t"
                  + (f"{ratio(a[k][5], a[k][4])}\t{ratio(a[k][6], a[k][4])}\t{ratio(a[k][7], a[k][5])}\t{int(a[k][3])}" if uh else "-\t-\t-\t-"))
    print(f"# 和（{seeds} 種）")
    for k in range(len(PER)):
        print(f"all\t{PER[k][0]}-{PER[k][1]}\t{ratio(tot_a[k][0], tot_b[k][0])}\t{ratio(tot_a[k][1], tot_b[k][1])}\t{ratio(tot_a[k][2], tot_b[k][2])}\t{ratio(fa[k], fb[k])}\t"
              f"{ratio(tot_a[k][5], tot_a[k][4])}\t{ratio(tot_a[k][6], tot_a[k][4])}\t{ratio(tot_a[k][7], tot_a[k][5])}\t{int(tot_a[k][3])}")
    print(f"# 基線の組合の移転の和（wageGain）＝{sum(x[0] for x in tot_b):.6g}・腕＝{sum(x[0] for x in tot_a):.6g}")


if __name__ == "__main__":
    main()
