#!/usr/bin/env python3
"""(1618) c187dm の紙の台本 1：成績表（selfplay-batch の帯の報告）の行ごとの比べ（記録だけ・門ではない）。

使い方：python -I -X utf8 scripts/instruments/c187dm/rowdiff.py <基線の報告> <腕の報告> [出力.tsv]
  例（合流の M）：measurements/b10_20261204_m1617_ins  measurements/b10_<日付>_m1620_ins
- 名乗り行（SOURCE-HASH を含む行）は比べない。
- 行の数が違えば、短い方の長さまで行の番号で比べ、余りを〈片側だけ〉に数える。
- 出力：1 行目に 総行・一致・違い・片側だけ。続けて違う行を 行番号 TAB 基線 TAB 腕（各 200 字まで）。
"""
import sys


def read(p):
    with open(p, 'rb') as f:
        b = f.read()
    return [ln.rstrip(b'\r').decode('utf-8', 'replace') for ln in b.split(b'\n')]


def main(a):
    if len(a) < 2:
        print(__doc__)
        return 2
    base, arm = read(a[0]), read(a[1])
    n = min(len(base), len(arm))
    same = diff = 0
    rows = []
    for i in range(n):
        x, y = base[i], arm[i]
        if 'SOURCE-HASH' in x or 'SOURCE-HASH' in y:
            continue
        if x == y:
            same += 1
        else:
            diff += 1
            rows.append(f"{i + 1}\t{x[:200]}\t{y[:200]}")
    only = abs(len(base) - len(arm))
    head = f"総行\t{max(len(base), len(arm))}\t一致\t{same}\t違い\t{diff}\t片側だけ\t{only}"
    out = '\n'.join([head] + rows) + '\n'
    if len(a) > 2:
        with open(a[2], 'wb') as f:
            f.write(out.encode('utf-8'))
    print(head)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
