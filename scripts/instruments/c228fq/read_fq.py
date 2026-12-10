# (1769) c228fq 紙の台本：食の 2 段の段 1 の 2 回目の縛り（(b′)＝一部だけ縛られる層の F2Q を籠の値 p̄＝Σ F2W×買い値の不動点で縛る）。
# 使い方: python -X utf8 -I read_fq.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。予言は事前登録 measurements/m1769_20261210_prereg_fq.txt の §4。
#   [A]〜[G] c218so/read_so.py をそのまま呼ぶ（λ の分布・締めの後の不足・FoodFill・主食の売れた量・飢えの死‰・人口・値と越境の輸入・往復・(b) の州×月・国×四半期の売れ残り）。
#   [H] (1769) (b′) の州×月の読み（この線で足した f2_s の bpLeftBuyN・bpLeftBuyUnmetQty・bpLeftBuyLeftQty）：同じ州×月に、締めの後に籠の主食の在庫が残り、
#       残りの予算でその最も値の安い在庫から不足を買い切れる POP の不足が正（売れ残りと買える不足の同居）の率（÷regionMonthN）と、その売れ残り÷その不足。
import sys, os, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))


def table(raw, seed):
    path = os.path.join(raw, f"f2_s{seed}.tsv")
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        lines = [l.rstrip("\r") for l in f.read().decode("utf-8").split("\n") if l.strip()]
    return lines[0].split("\t"), [l.split("\t") for l in lines[1:]]


def bp(raw, seed):
    t = table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    if "bpLeftBuyN" not in ix:
        return "nocol"
    cols = ("bpLeftBuyN", "regionMonthN", "bpLeftBuyLeftQty", "bpLeftBuyUnmetQty", "regLeftUnmetN")
    s = [0.0] * len(cols)
    for r in rows:
        try:
            vals = [float(r[ix[c]]) for c in cols]
        except (ValueError, IndexError):
            continue
        for k in range(len(cols)):
            if vals[k] == vals[k]:
                s[k] += vals[k]
    return s


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_fq 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
    p = subprocess.run([sys.executable, "-X", "utf8", "-I", os.path.join(HERE, "..", "c218so", "read_so.py"), base, arm, str(sb), str(n)], capture_output=True)
    sys.stdout.write(p.stdout.decode("utf-8", "replace").replace("\r\n", "\n"))
    if p.returncode != 0:
        sys.stdout.write(f"  （read_so.py rc={p.returncode}）{p.stderr.decode('utf-8', 'replace')[-400:]}\n")
    print("[H] (1769) (b′) 売れ残りと買える不足の同居（州×月・記録）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [bp(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, list)]
        if not have:
            print(f"  {side}: 列なし（f2_s が無いか (1769) の前の表）")
            continue
        s = [sum(g[k] for g in have) for k in range(5)]
        rate = s[0] / s[1] if s[1] > 0 else None
        ratio = s[2] / s[3] if s[3] > 0 else None
        print(f"  {side}: 種 {len(have)}・同居の州×月の率 {'nan' if rate is None else f'{rate:.4f}'}（{s[0]:.0f}／州×月 {s[1]:.0f}）・その売れ残り÷その不足 "
              f"{'nan' if ratio is None else f'{ratio:.4f}'}・同居の不足の和 {s[3]:.4g}・(b) の州×月 {s[4]:.0f}")


if __name__ == "__main__":
    main()
