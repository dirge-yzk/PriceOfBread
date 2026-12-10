# (1780) c232fx 紙の台本：食の 2 段の段 1 の 2 回目の縛る値を両側の不動点（区間ごとの厳密な解）にした線の読み（c228fq/read_fq.py の写し）。
# 使い方: python -X utf8 -I read_fx.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。予言は事前登録 measurements/m1780_20261211_prereg_fx.txt の §2。
#   [A]〜[G] c218so/read_so.py をそのまま呼ぶ・[H] は c228fq と同じ（f2_s の bpLeftBuyN ほか）。
#   [I] (1780) 届かない残りの国×四半期（紙の見積もり＝計器に州×月の列が無い）：f2_s の行で、2 回目の初めの在庫の和 Σ rest2GoodK が全て売れ（Σrest2−got2≦1e-9×Σrest2・Σrest2＞0）、
#       かつ締めの後の不足 unmetFoodQty＞0 の行の数と、その不足の和・在庫 0（Σrest2＝0）で不足が正の行の数。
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


def short(raw, seed):
    t = table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    need = ["got2Qty", "unmetFoodQty"] + [f"rest2Good{k}Qty" for k in range(5)]
    if any(c not in ix for c in need):
        return "nocol"
    s = [0, 0.0, 0, 0.0, 0]   # 全て売れて不足の行・その不足・在庫 0 で不足の行・その不足・行の数
    for r in rows:
        try:
            g2 = float(r[ix["got2Qty"]]); un = float(r[ix["unmetFoodQty"]]); rest = sum(float(r[ix[f"rest2Good{k}Qty"]]) for k in range(5))
        except (ValueError, IndexError):
            continue
        s[4] += 1
        if not (un > 0):
            continue
        if rest > 0 and rest - g2 <= 1e-9 * rest:
            s[0] += 1; s[1] += un
        elif rest == 0:
            s[2] += 1; s[3] += un
    return s


def part_i(base, arm, sb, n):
    print("[I] (1780) 届かない残りの国×四半期（紙の見積もり・記録）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [short(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, list)]
        if not have:
            print(f"  {side}: 列なし")
            continue
        s = [sum(g[k] for g in have) for k in range(5)]
        print(f"  {side}: 種 {len(have)}・行 {s[4]}・2 回目の在庫が全て売れ不足が残る行 {s[0]}（{s[0] / s[4] if s[4] else 0:.4f}）・その不足の和 {s[1]:.6g}・"
              f"在庫 0 で不足が残る行 {s[2]}（{s[2] / s[4] if s[4] else 0:.4f}）・その不足の和 {s[3]:.6g}")


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_fx 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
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
    part_i(base, arm, sb, n)


if __name__ == "__main__":
    main()
