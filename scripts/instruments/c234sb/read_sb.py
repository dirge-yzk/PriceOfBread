# (1785) c234sb 紙の台本：食の 2 段の 2 回目の予算の縛り（2 の㊱ (f)）の読み（c232fx/read_fx.py を呼び、[J] を足す）。
# 使い方: python -X utf8 -I read_sb.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。予言は事前登録 measurements/m1785_20261211_prereg_sb.txt の §2。
#   [A]〜[I] c232fx/read_fx.py をそのまま呼ぶ（[I]＝在庫 0 で不足が残る国×四半期＝この線の効く場の上界）。
#   [J] (1785) f2_s の右端の列 z0*（在庫 0 の州×月＝2 回目の籠の全ての財の在庫が 0）：縛られる POP の行の数・
#       記した需要の金額の和÷2 回目の初めの予算の分布（計器が自分で数えた旧の形・新の形と、エンジンが実際に記した値）。
import sys, os, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
ZC = ["z0RegN", "z0PopN", "z0BudMoney", "z0OldMoney", "z0NewMoney", "z0EngMoney",
      "z0OldOver1N", "z0NewOver1N", "z0EngOver1N", "z0OldOver2N", "z0EngOver2N", "z0OldMax", "z0EngMax",
      "ebBindN", "ebBindMoney"]   # 追記 2：全ての月の空の棚の財で縛りが効いた POP×財の行の数と金額


def table(raw, seed):
    path = os.path.join(raw, f"f2_s{seed}.tsv")
    if not os.path.exists(path):
        return None
    with open(path, "rb") as f:
        lines = [l.rstrip("\r") for l in f.read().decode("utf-8").split("\n") if l.strip()]
    return lines[0].split("\t"), [l.split("\t") for l in lines[1:]]


def z0(raw, seed):
    t = table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    if any(c not in ix for c in ZC):
        return "nocol"
    s = [0.0] * len(ZC)
    for r in rows:
        try:
            v = [float(r[ix[c]]) for c in ZC]
        except (ValueError, IndexError):
            continue
        for k in range(len(ZC)):
            if v[k] != v[k]:
                continue
            if ZC[k].endswith("Max"):
                s[k] = max(s[k], v[k])
            else:
                s[k] += v[k]
    return s


def part_j(base, arm, sb, n):
    print("[J] (1785) 在庫 0 の州×月の記した需要の金額÷予算（記録・計器 f2_s の z0*）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [z0(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, list)]
        if not have:
            print(f"  {side}: 列なし（f2_s が無いか (1785) の前の表）")
            continue
        s = [sum(g[k] for g in have) if not ZC[k].endswith("Max") else max(g[k] for g in have) for k in range(len(ZC))]
        d = dict(zip(ZC, s))
        bud = d["z0BudMoney"]
        r = lambda x: f"{x / bud:.4f}" if bud > 0 else "nan"
        print(f"  {side}: 種 {len(have)}・州×月 {d['z0RegN']:.0f}・POP の行 {d['z0PopN']:.0f}・予算の和 {bud:.6g}")
        print(f"    金額の和÷予算の和：旧の形 {r(d['z0OldMoney'])}・新の形 {r(d['z0NewMoney'])}・エンジン {r(d['z0EngMoney'])}")
        print(f"    1 を超える POP の行：旧 {d['z0OldOver1N']:.0f}・新 {d['z0NewOver1N']:.0f}・エンジン {d['z0EngOver1N']:.0f}／2 を超える：旧 {d['z0OldOver2N']:.0f}・エンジン {d['z0EngOver2N']:.0f}")
        print(f"    POP の比の最大：旧 {d['z0OldMax']:.4f}・エンジン {d['z0EngMax']:.4f}")
        print(f"    空の棚の財で縛りが効いた POP×財の行（全ての月・追記 2）：{d['ebBindN']:.0f}・金額 {d['ebBindMoney']:.6g}")


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_sb 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
    p = subprocess.run([sys.executable, "-X", "utf8", "-I", os.path.join(HERE, "..", "c232fx", "read_fx.py"), base, arm, str(sb), str(n)], capture_output=True)
    sys.stdout.write(p.stdout.decode("utf-8", "replace").replace("\r\n", "\n"))
    if p.returncode != 0:
        sys.stdout.write(f"  （read_fx.py rc={p.returncode}）{p.stderr.decode('utf-8', 'replace')[-400:]}\n")
    part_j(base, arm, sb, n)


if __name__ == "__main__":
    main()
