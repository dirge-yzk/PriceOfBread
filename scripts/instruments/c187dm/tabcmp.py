#!/usr/bin/env python3
"""(1618) c187dm の紙の台本 2：計器の表（<表>_s<種>.tsv）のファイルごとのバイト比べ（記録だけ・門ではない）。

使い方：python -I -X utf8 scripts/instruments/c187dm/tabcmp.py <基線の ins> <腕の ins> <種の起点> <種の終わり> [表の名,表の名,...]
  例（合流の M）：D:/PoB_work/keep_1617/base_ins  <合流の M の ins>  1 10
  例（S11）    ：E:/PoB_work/keep_1617/a11       <合流の S11 の ins> 11 20
- 表の名を渡さなければ、基線のフォルダにある全ての <表>_s<種>.tsv を比べる（32GB 級＝数分かかる）。
- 行末の \\r\\n は \\n にそろえて比べる（OS の改行の違いを数えない）。
- 出力：表ごとに 種の数・一致・違い・片側だけ。最後に合計。
  "R"→"G17"（(1618)）で文字が変わる表は、同じ値でも〈違い〉に数える＝この台本は〈ビットが動いた表〉と〈書式が変わった表〉を分けない。
"""
import hashlib
import os
import re
import sys


def h(p):
    s = hashlib.sha256()
    with open(p, 'rb') as f:
        while True:
            b = f.read(1 << 22)
            if not b:
                break
            s.update(b.replace(b'\r\n', b'\n'))
    return s.hexdigest()


def main(a):
    if len(a) < 4:
        print(__doc__)
        return 2
    base, arm, s0, s1 = a[0], a[1], int(a[2]), int(a[3])
    only = set(a[4].split(',')) if len(a) > 4 else None
    rx = re.compile(r'^(.+)_s(\d+)\.tsv$')
    tabs = {}
    for fn in sorted(os.listdir(base)):
        m = rx.match(fn)
        if not m:
            continue
        t, s = m.group(1), int(m.group(2))
        if s < s0 or s > s1 or (only is not None and t not in only):
            continue
        tabs.setdefault(t, []).append(fn)
    tot = [0, 0, 0]
    for t in sorted(tabs):
        c = [0, 0, 0]
        for fn in tabs[t]:
            pa = os.path.join(arm, fn)
            if not os.path.exists(pa):
                c[2] += 1
            elif h(os.path.join(base, fn)) == h(pa):
                c[0] += 1
            else:
                c[1] += 1
        for i in range(3):
            tot[i] += c[i]
        print(f"{t}\t種\t{len(tabs[t])}\t一致\t{c[0]}\t違い\t{c[1]}\t片側だけ\t{c[2]}")
    print(f"合計\t表\t{len(tabs)}\t一致\t{tot[0]}\t違い\t{tot[1]}\t片側だけ\t{tot[2]}")
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
