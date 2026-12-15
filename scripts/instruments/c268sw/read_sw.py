# (1913) c268sw 紙の台本：食の 2 段の 2 回目の縛り（2 の 53 の 2 回目）。c267sw/read_sw.py の [J] [K] をそのまま出し、狙いの観測量 (i)(ii) と配りの旧と新の列 [L] を足す。
# 使い方: python -X utf8 -I read_sw.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 狙いの観測量（事前登録 measurements/m1913_20261215_prereg_sw.txt §2・合流は〈0 でなければ採らない〉）：
#   (i)  swPartEngOver1N（配り率 0〜1 の財が最後でない州×月で、エンジンの記した金額が予算を超える POP の行）の種の和＝0
#   (ii) z0EngOver1N（在庫 0 の州×月で、エンジンの記した金額が予算を超える POP の行）の種の和＝0
# 予言（記録）：エンジンの金額の和と計器の新の形の金額の和の相対の差（swEngMoney と swNewMoney・z0EngMoney と z0NewMoney）。
# [L]（(1913) の列・記録）：計器が自分で数えた 2 回目の配りの旧の形（w×配り率）と新の形（届く見込みの分 d' を先に配る）の差。
import sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "c267sw"))
sys.path.insert(0, os.path.join(HERE, "..", "c234sb"))
import read_sb  # noqa: E402
import read_sw as rsw  # noqa: E402

LC = ["swTakeN", "swTakeMoveQty", "swTakeGainN"]


def colsum(raw, seed, cols):
    t = read_sb.table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    if any(c not in ix for c in cols):
        return "nocol"
    s = [0.0] * len(cols)
    for r in rows:
        try:
            v = [float(r[ix[c]]) for c in cols]
        except (ValueError, IndexError):
            continue
        for k in range(len(cols)):
            if v[k] == v[k]:
                s[k] += v[k]
    return s


def gate(arm, sb, n):
    print("[門] 狙いの観測量（腕・種の和・0 でなければ採らない）")
    a = [colsum(arm, s, ["swPartEngOver1N", "swEngMoney", "swNewMoney", "swBudMoney"]) for s in range(sb, sb + n)]
    z = [colsum(arm, s, ["z0EngOver1N", "z0EngMoney", "z0NewMoney", "z0BudMoney"]) for s in range(sb, sb + n)]
    ha = [g for g in a if isinstance(g, list)]
    hz = [g for g in z if isinstance(g, list)]
    if len(ha) < n or len(hz) < n:
        print(f"  種がそろわない：sw の列 {len(ha)}・z0 の列 {len(hz)}／{n} ＝判定できない")
        return
    pi = sum(g[0] for g in ha)
    pii = sum(g[0] for g in hz)
    print(f"  (i)  swPartEngOver1N＝{pi:.0f}  → {'通る' if pi == 0 else '外れ'}")
    print(f"  (ii) z0EngOver1N＝{pii:.0f}  → {'通る' if pii == 0 else '外れ'}")
    for name, h in (("sw", ha), ("z0", hz)):
        e, w, b = sum(g[1] for g in h), sum(g[2] for g in h), sum(g[3] for g in h)
        rel = abs(e - w) / b if b > 0 else float("nan")
        print(f"  予言（記録）{name}：|エンジンの和−計器の新の形の和|÷予算の和＝{rel:.3e}")


def part_l(base, arm, sb, n):
    print("[L] (1913) 2 回目の配りの旧の形と新の形（記録・計器 f2_s の swTake*）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [colsum(raw, s, LC) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, list)]
        if not have:
            print(f"  {side}: 列なし（(1913) の前の表）")
            continue
        d = [sum(g[k] for g in have) for k in range(len(LC))]
        print(f"  {side}: 種 {len(have)}・新の配りの枝に入った財×州×月 {d[0]:.0f}・旧と新で動いた量の和 {d[1]:.6g}・新で増えた POP×財の行 {d[2]:.0f}")


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_sw(1913) 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
    gate(arm, sb, n)
    read_sb.part_j(base, arm, sb, n)
    rsw.part_k(base, arm, sb, n)
    part_l(base, arm, sb, n)


if __name__ == "__main__":
    main()
