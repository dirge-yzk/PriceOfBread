#!/usr/bin/env python3
"""(1618) c187dm の置き換えの台本：SimCore の System.Math の 8 関数の呼びを DetMath へ（機械の置き換え・手で直さない）。

使い方：python -I -X utf8 scripts/instruments/c187dm/swap.py <SimCore のフォルダ> body|ins [--dry]
  body＝Instruments/ の外の .cs・ins＝Instruments/ の中の .cs。DetMath.cs と obj・bin は除く。
- 正規表現 \\b(System\\.)?Math\\.(Pow|Exp|Log10|Log|Sin|Cos|Atan2|Acos)\\( → DetMath.\\2(
- バイトで読み書きする（CR の数と BOM を保つ）。行の数は変わらない（1 行の中の置き換えだけ）。
- 出力：ファイルごとの件数と合計。
"""
import os
import re
import sys

RX = re.compile(rb'\b(System\.)?Math\.(Pow|Exp|Log10|Log|Sin|Cos|Atan2|Acos)\(')


def main(a):
    if len(a) < 2 or a[1] not in ('body', 'ins'):
        print(__doc__)
        return 2
    root, part, dry = a[0], a[1], '--dry' in a
    tot = 0
    for d, ds, fs in os.walk(root):
        ds[:] = sorted(x for x in ds if x not in ('obj', 'bin'))
        rel = os.path.relpath(d, root).replace('\\', '/')
        is_ins = rel == 'Instruments' or rel.startswith('Instruments/')
        if is_ins != (part == 'ins'):
            continue
        for fn in sorted(fs):
            if not fn.endswith('.cs') or fn == 'DetMath.cs':
                continue
            p = os.path.join(d, fn)
            with open(p, 'rb') as f:
                b = f.read()
            nb, n = RX.subn(rb'DetMath.\2(', b)
            if n == 0:
                continue
            assert nb.count(b'\n') == b.count(b'\n') and nb.count(b'\r') == b.count(b'\r')
            tot += n
            print(f"{os.path.relpath(p, root).replace(chr(92), '/')}\t{n}")
            if not dry:
                with open(p, 'wb') as f:
                    f.write(nb)
    print(f"合計\t{tot}")
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
