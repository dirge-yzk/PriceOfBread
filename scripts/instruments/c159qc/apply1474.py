# (1474) world.json の清の州で、上海と北京の州の塊（"    {" から "    }," まで）を入れ替える。バイトで読み書き・CR の数を保つ。
# 使い方: python apply1474.py <world.json> [--revert]（--revert は北京と上海を逆に入れ替える＝突然変異 M1）
import sys
p = sys.argv[1]; b = open(p, 'rb').read(); cr = b.count(b'\r')
L = b.split(b'\n')
qi = next(i for i, l in enumerate(L) if l.strip() == '"name": "清",'.encode('utf-8'))
pi = next(i for i in range(qi, len(L)) if L[i].strip() == b'"provinces": [')
end = next(i for i in range(pi, len(L)) if L[i] == b'   ],')
def block(city):
    c = next(i for i in range(pi, end) if L[i].strip() == ('"city": "%s",' % city).encode('utf-8'))
    s = c - 1; assert L[s] == b'    {', L[s]
    e = next(i for i in range(c, end) if L[i] in (b'    },', b'    }'))
    assert L[e] == b'    },', 'last block'
    return s, e
a = block('上海'); bj = block('北京')
first, second = sorted([a, bj])
A = L[first[0]:first[1] + 1]; B = L[second[0]:second[1] + 1]
new = L[:first[0]] + B + L[first[1] + 1:second[0]] + A + L[second[1] + 1:]
out = b'\n'.join(new); assert out.count(b'\r') == cr and len(out) == len(b)
open(p, 'wb').write(out)
print('swapped', first, second)
