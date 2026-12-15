# (1909) c267sw 紙の台本：食の 2 段の 2 回目の縛りの段差と二重（2 の 53）の読み（c234sb/read_sb.py の [J] を写し、[K] を足す）。
# 使い方: python -X utf8 -I read_sw.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（⑰）。予言は事前登録 measurements/m1909_20261215_prereg_sw.txt。
#   [J] (1785) f2_s の z0*（在庫 0 の州×月）＝(i) 在庫 0 の州×月の記した需要の金額÷予算。
#   [K] (1909) f2_s の右端の sw*（計器が自分で在庫を読み、同じ盤面で旧の形〔(1785) の空の棚の判定と積み〕と新の形〔配り率の見込みと届かない分の縛り〕を数える）：
#       (ii) 籠のどれかの財の在庫が 0＜S≦1e-9×上限の和 の州×月・(iii) 配り率が 0〜1 の財が最後でない州×月と、その中で記した需要の金額の和÷予算＞1 の POP×月。
import sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "c234sb"))
import read_sb  # noqa: E402

KC = ["swRegN", "swPopN", "swBudMoney", "swOldMoney", "swNewMoney", "swEngMoney",
      "swOldOver1N", "swNewOver1N", "swEngOver1N", "swPartRegN", "swPartOldOver1N", "swPartEngOver1N", "swTinyRegN", "swEngMax"]


def sums(raw, seed):
    t = read_sb.table(raw, seed)
    if t is None:
        return None
    head, rows = t
    ix = {c: k for k, c in enumerate(head)}
    if any(c not in ix for c in KC):
        return "nocol"
    s = [0.0] * len(KC)
    for r in rows:
        try:
            v = [float(r[ix[c]]) for c in KC]
        except (ValueError, IndexError):
            continue
        for k in range(len(KC)):
            if v[k] != v[k]:
                continue
            s[k] = max(s[k], v[k]) if KC[k].endswith("Max") else s[k] + v[k]
    return s


def part_k(base, arm, sb, n):
    print("[K] (1909) 2 回目の縛りの段差と二重（記録・計器 f2_s の sw*）")
    for side, raw in (("基準", base), ("腕", arm)):
        got = [sums(raw, s) for s in range(sb, sb + n)]
        have = [g for g in got if isinstance(g, list)]
        if not have:
            print(f"  {side}: 列なし（f2_s が無いか (1909) の前の表）")
            continue
        d = {KC[k]: (max(g[k] for g in have) if KC[k].endswith("Max") else sum(g[k] for g in have)) for k in range(len(KC))}
        bud = d["swBudMoney"]
        r = lambda x: f"{x / bud:.4f}" if bud > 0 else "nan"
        print(f"  {side}: 種 {len(have)}・州×月 {d['swRegN']:.0f}・POP の行 {d['swPopN']:.0f}・予算の和 {bud:.6g}")
        print(f"    金額の和÷予算の和：旧の形 {r(d['swOldMoney'])}・新の形 {r(d['swNewMoney'])}・エンジン {r(d['swEngMoney'])}・POP の比の最大（エンジン）{d['swEngMax']:.4f}")
        print(f"    1 を超える POP の行（全て）：旧 {d['swOldOver1N']:.0f}・新 {d['swNewOver1N']:.0f}・エンジン {d['swEngOver1N']:.0f}")
        print(f"    (iii) 配り率 0〜1 の財が最後でない州×月 {d['swPartRegN']:.0f}・その中の 1 を超える POP の行：旧 {d['swPartOldOver1N']:.0f}・エンジン {d['swPartEngOver1N']:.0f}")
        print(f"    (ii) 在庫が 0＜S≦1e-9×上限の和 の財がある州×月 {d['swTinyRegN']:.0f}")


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    print(f"read_sw 基準={base} 腕={arm} 種={sb}〜{sb + n - 1}")
    read_sb.part_j(base, arm, sb, n)
    part_k(base, arm, sb, n)


if __name__ == "__main__":
    main()
