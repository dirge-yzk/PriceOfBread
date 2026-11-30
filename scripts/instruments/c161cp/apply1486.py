# (1486) world.json の露・ビルマ・西山朝の州で、0 番目と 1 番目の州の塊（"    {" から "    }," か "    }" まで）を入れ替える。
# バイトで読み書き・CR の数と長さを保つ。入れ替えは対称＝もう一度当てると元へ戻る（突然変異 M1・M3 に使う）。
# 使い方: python apply1486.py <world.json> [国 ...]（国を省くと 3 国）
import sys
PAIRS = {"ロシア": ("モスクワ", "サンクトペテルブルク"), "ビルマ": ("ラングーン", "アマラプラ"), "西山朝": ("ハノイ", "フエ")}
p = sys.argv[1]; names = sys.argv[2:] or list(PAIRS)
b = open(p, 'rb').read(); cr = b.count(b'\r'); n0 = len(b)
L = b.split(b'\n')
for nat in names:
    qi = next(i for i, l in enumerate(L) if l.strip() == ('"name": "%s",' % nat).encode('utf-8'))
    pi = next(i for i in range(qi, len(L)) if L[i].strip() == b'"provinces": [')
    end = next(i for i in range(pi, len(L)) if L[i] == b'   ],')
    def block(city):
        c = next(i for i in range(pi, end) if L[i].strip() == ('"city": "%s",' % city).encode('utf-8'))
        s = c - 1; assert L[s] == b'    {', L[s]
        e = next(i for i in range(c, end) if L[i] in (b'    },', b'    }'))
        return s, e
    a = block(PAIRS[nat][0]); z = block(PAIRS[nat][1])
    first, second = sorted([a, z])
    assert first[0] == pi + 1 and second[0] == first[1] + 1, (nat, first, second)   # 0 番目と 1 番目が隣り合う塊
    A = L[first[0]:first[1] + 1]; B = L[second[0]:second[1] + 1]
    # 2 州だけの国（ビルマ・西山朝）は 1 番目が最後の塊（閉じに読点が無い）＝閉じの行は位置に付ける（読点が 1 つ動くだけ・長さは同じ）
    ca, cb = A[-1], B[-1]; A = A[:-1] + [cb]; B = B[:-1] + [ca]
    L = L[:first[0]] + B + A + L[second[1] + 1:]
    print('swapped', nat, first, second)
out = b'\n'.join(L); assert out.count(b'\r') == cr and len(out) == n0
open(p, 'wb').write(out)
