# (1718) c213fb 紙の台本：食の 2 段の段 1 の 2 回目（旗 StapleTwoTierStock＝安い食の費用を在庫を見て解く・2 回目の買いを州の残りの必要を安い順に詰めて届く財の残りの在庫の割合で配る）。
# 使い方: python -X utf8 -I read_fb.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。表が無い種は数えず、数えた種の数を出す。
#   [A] c211f2/read_f2.py の全段（同じ数え方の 2 本＝(1715) の世界の読み read_f2.txt と同じ列：λ の分布・締めの後の不足のうち予算≧安い食の費用〔旧の式〕の分・
#       州×月の最安の財の入れ替わりの率・安い 3 財の値の対数の月の差・FoodFill（7 国）・主食の売れた量・飢えの死‰・人口・主食の値と越境の輸入量）。
#   [B] m1715/dailyfill.py（日用品の押し出し＝dailyFill が基準の 1/2 未満の国×種・人口の重みの平均）。
#   [C] この線の f2_s の列（(1718) で足した列・無ければ〈列なし〉）：
#       在庫で詰めた安い食の費用の和÷旧の式（M×最安の値）の和・締めの後の不足のうち予算≧在庫で詰めた費用の POP の分・
#       2 回目に売れた量の財ごとの割合と、2 回目の初めの残りの在庫の財ごとの割合（旗 1 で詰めの届く財は在庫の割合に寄る＝記録）。
import sys, os, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
STAPLES = ["パン", "米", "野菜", "ジャガイモ", "トウモロコシ"]


def run(script, args):
    p = subprocess.run([sys.executable, "-X", "utf8", "-I", os.path.join(HERE, "..", script)] + args, capture_output=True)
    sys.stdout.write(p.stdout.decode("utf-8", "replace"))
    if p.returncode != 0:
        sys.stdout.write(f"  （{script} rc={p.returncode}）{p.stderr.decode('utf-8', 'replace')[-400:]}\n")


def f2tot(raw, seed):
    path = os.path.join(raw, f"f2_s{seed}.tsv")
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        lines = [l.rstrip("\r") for l in f.read().decode("utf-8").split("\n") if l.strip()]
    head = lines[0].split("\t")
    if "cMinStockSum" not in head:
        return "nocol"
    tot = {}
    for l in lines[1:]:
        r = l.split("\t")
        for k, c in enumerate(head[3:], 3):
            try:
                v = float(r[k])
            except (ValueError, IndexError):
                continue
            if v == v:
                tot[c] = tot.get(c, 0.0) + v
    return tot


def fmt(v, d=4):
    return "nan" if v is None else f"{v:.{d}f}"


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_fb 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
    print("[A] c211f2/read_f2.py（同じ数え方の 2 本）")
    print("  ※[A] の〈予言〉の札は (1714) c211f2 の物。この線 (1718) の予言は事前登録 measurements/m1718_20261208_prereg_fb.txt の §0-2（と追記）で読む。")
    run("c211f2/read_f2.py", [base, arm, str(sb), str(n)])
    print("[B] m1715/dailyfill.py（日用品の押し出し・記録）")
    run("m1715/dailyfill.py", [base, arm, str(sb), str(n)])
    print("[C] (1718) f2_s の足した列（記録）")
    for side, raw in (("基準", base), ("腕", arm)):
        tabs = [f2tot(raw, s) for s in range(sb, sb + n)]
        have = [t for t in tabs if isinstance(t, dict)]
        if not have:
            print(f"  {side}: 列なし（f2_s が無いか (1718) の前の表）")
            continue
        tot = {}
        for t in have:
            for k, v in t.items():
                tot[k] = tot.get(k, 0.0) + v
        old, new = tot.get("cMinOldSum", 0.0), tot.get("cMinStockSum", 0.0)
        un, uas = tot.get("unmetFoodQty", 0.0), tot.get("unmetAboveMinStockQty", 0.0)
        print(f"  {side}: 種 {len(have)}・在庫で詰めた安い食の費用÷旧の式 {fmt(new / old if old > 0 else None)}・"
              f"締めの後の不足のうち予算≧在庫で詰めた費用の POP の分 {fmt(uas / un if un > 0 else None)}（旧の式の分 {fmt(tot.get('unmetAboveMinQty', 0.0) / un if un > 0 else None)}）")
        g2 = [tot.get(f"got2Good{k}Qty", 0.0) for k in range(5)]
        r2 = [tot.get(f"rest2Good{k}Qty", 0.0) for k in range(5)]
        s2, sr = sum(g2), sum(r2)
        print("    2 回目に売れた量の割合：" + "・".join(f"{STAPLES[k]} {fmt(g2[k] / s2 if s2 > 0 else None, 3)}" for k in range(5)))
        print("    2 回目の初めの残りの在庫の割合：" + "・".join(f"{STAPLES[k]} {fmt(r2[k] / sr if sr > 0 else None, 3)}" for k in range(5)))
    main_d(base, arm, sb, n)


def swing(raw, seed):
    """(1723) [D] 往復の数え（tp20 F1 の世界の写し）：f2_s の 2 回目に売れた量 got2GoodK（国×四半期×主食 5 財）が前の四半期の 8 倍以上か 1/8 以下になった件数。
    床＝その国×四半期の marketNeedQty の 1e-3（床より小さい値は床に置く＝両方が床の組は数えない）。返り値＝(件数, 比べた組の数) か None（表か列が無い）。"""
    path = os.path.join(raw, f"f2_s{seed}.tsv")
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        lines = [l.rstrip("\r") for l in f.read().decode("utf-8").split("\n") if l.strip()]
    ix = {c: k for k, c in enumerate(lines[0].split("\t"))}
    if "got2Good0Qty" not in ix:
        return None
    prev, n, pairs = {}, 0, 0
    for l in lines[1:]:
        r = l.split("\t")
        try:
            fl = 1e-3 * float(r[ix["marketNeedQty"]])
            v = [float(r[ix[f"got2Good{k}Qty"]]) for k in range(5)]
        except (ValueError, IndexError):
            continue
        if not (fl > 0):
            continue
        nat = r[ix["nation"]]
        cur = [max(x, fl) if x == x else fl for x in v]
        if nat in prev:
            for k in range(5):
                a, b = prev[nat][k], cur[k]
                if a <= fl and b <= fl:
                    continue
                pairs += 1
                if b >= 8 * a or 8 * b <= a:
                    n += 1
        prev[nat] = cur
    return n, pairs


def main_d(base, arm, sb, n):
    print("[D] (1723) 往復の数え（記録）：2 回目に売れた量の財ごとの値が前の四半期の 8 倍以上か 1/8 以下になった国×四半期×財（f2_s・tp20 F1 の首都州の需要の数えの世界の写し）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [swing(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if g is not None]
        cnt, pairs = sum(g[0] for g in have), sum(g[1] for g in have)
        print(f"  {side}: 種 {len(have)}・件数 {cnt}・比べた組 {pairs}・率 {fmt(cnt / pairs if pairs > 0 else None)}")


if __name__ == "__main__":
    main()
