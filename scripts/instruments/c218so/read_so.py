# (1734) c218so 紙の台本：食の 2 段の段 1 の 2 回目の配り（旗 StapleTwoTierSpread＝籠の全体で届かない残りの必要を籠の財へ市場の必要の和の割合で記す・配りの分母に予算 0 の POP を入れない）。
# 使い方: python -X utf8 -I read_so.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。表か列が無い種は数えず、数えた種の数を出す。予言は事前登録 measurements/m1734_20261209_prereg_so.txt の §5。
#   [A] c211f2/read_f2.py の全段（λ の分布・締めの後の不足・最安の財の入れ替わり・FoodFill・主食の売れた量・飢えの死‰・人口・主食の値と越境の輸入）。
#   [D] (1723) の往復の数え（c213fb/read_fb.py の swing をそのまま呼ぶ＝2 回目に売れた量 got2GoodK の国×四半期×財の 8 倍の線）。
#   [E] (1734) 首都州の需要の往復（この線で足した f2_s の capDemGoodKQty＝首都州の主食 5 財の LastDemand の四半期の最後の月の値＝tp20 F1 の〈需要〉の列の世界の写し）：
#       国×四半期×財で前の四半期の 8 倍以上か 1/8 以下。床＝その行の 5 財の和の 1e-3（床より小さい値は床に置く・両方が床の組は数えない）。
#   [F] (1734) (b) の州×月の読み（この線で足した regLeftUnmetN・regLeftQty・regUnmetQty）：予算≧在庫で詰めた費用の POP の不足と籠の売れ残りが同じ州×月に両方正の率（÷regionMonthN）と、その売れ残り÷不足。
#   [G] m1724/leftover.py（国×四半期の売れ残り＝州をまたぐ上界の読み・(1724) と同じ数え）。
import sys, os, subprocess, importlib.util

HERE = os.path.dirname(os.path.abspath(__file__))
STAPLES = ["パン", "米", "野菜", "ジャガイモ", "トウモロコシ"]


def run(script, args):
    p = subprocess.run([sys.executable, "-X", "utf8", "-I", os.path.join(HERE, "..", script)] + args, capture_output=True)
    sys.stdout.write(p.stdout.decode("utf-8", "replace").replace("\r\n", "\n"))   # 子の改行の CR を落とす（親の文字モードが CR を足す＝二重の CR にしない）
    if p.returncode != 0:
        sys.stdout.write(f"  （{script} rc={p.returncode}）{p.stderr.decode('utf-8', 'replace')[-400:]}\n")


def load_fb():
    spec = importlib.util.spec_from_file_location("read_fb", os.path.join(HERE, "..", "c213fb", "read_fb.py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def table(raw, seed):
    path = os.path.join(raw, f"f2_s{seed}.tsv")
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        lines = [l.rstrip("\r") for l in f.read().decode("utf-8").split("\n") if l.strip()]
    return lines[0].split("\t"), [l.split("\t") for l in lines[1:]]


def fmt(v, d=4):
    return "nan" if v is None else f"{v:.{d}f}"


def capswing(raw, seed):
    t = table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    if "capDemGood0Qty" not in ix:
        return "nocol"
    prev, n, pairs = {}, 0, 0
    per = [0] * 5
    for r in rows:
        try:
            v = [float(r[ix[f"capDemGood{k}Qty"]]) for k in range(5)]
        except (ValueError, IndexError):
            continue
        v = [x if x == x else 0.0 for x in v]
        fl = 1e-3 * sum(v)
        if not (fl > 0):
            continue
        nat = r[ix["nation"]]
        cur = [max(x, fl) for x in v]
        if nat in prev:
            pf, pv = prev[nat]
            for k in range(5):
                a, b = pv[k], cur[k]
                if a <= pf and b <= fl:
                    continue
                pairs += 1
                if b >= 8 * a or 8 * b <= a:
                    n += 1
                    per[k] += 1
        prev[nat] = (fl, cur)
    return n, pairs, per


def regleft(raw, seed):
    t = table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    if "regLeftUnmetN" not in ix:
        return "nocol"
    s = [0.0, 0.0, 0.0, 0.0]
    for r in rows:
        try:
            vals = [float(r[ix[c]]) for c in ("regLeftUnmetN", "regionMonthN", "regLeftQty", "regUnmetQty")]
        except (ValueError, IndexError):
            continue
        for k in range(4):
            if vals[k] == vals[k]:
                s[k] += vals[k]
    return s


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_so 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
    print("[A] c211f2/read_f2.py（同じ数え方の 2 本・〈予言〉の札は (1714) の物＝この線の予言は事前登録 m1734 の §5）")
    run("c211f2/read_f2.py", [base, arm, str(sb), str(n)])
    load_fb().main_d(base, arm, sb, n)
    print("[E] (1734) 首都州の需要の往復（capDemGoodKQty・国×四半期×財の 8 倍の線・記録）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [capswing(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, tuple)]
        if not have:
            print(f"  {side}: 列なし（f2_s が無いか (1734) の前の表）")
            continue
        cnt, pairs = sum(g[0] for g in have), sum(g[1] for g in have)
        per = [sum(g[2][k] for g in have) for k in range(5)]
        print(f"  {side}: 種 {len(have)}・件数 {cnt}・比べた組 {pairs}・率 {fmt(cnt / pairs if pairs > 0 else None)}・財ごとの件数 " + "・".join(f"{STAPLES[k]} {per[k]}" for k in range(5)))
    print("[F] (1734) (b) の州×月の読み（記録）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [regleft(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, list)]
        if not have:
            print(f"  {side}: 列なし（f2_s が無いか (1734) の前の表）")
            continue
        s = [sum(g[k] for g in have) for k in range(4)]
        print(f"  {side}: 種 {len(have)}・不足と売れ残りが同じ州×月に両方正の率 {fmt(s[0] / s[1] if s[1] > 0 else None)}（{s[0]:.0f}／州×月 {s[1]:.0f}）・その売れ残り÷不足 {fmt(s[2] / s[3] if s[3] > 0 else None)}")
    print("[G] m1724/leftover.py（国×四半期・州をまたぐ上界の読み・記録）")
    for side, raw in (("基準", base), ("腕", arm)):
        print(f"  {side}:")
        run("m1724/leftover.py", [raw, str(sb), str(n)])


if __name__ == "__main__":
    main()
