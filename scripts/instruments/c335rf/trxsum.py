# (2183) c335rf（(2144) c324rs の写し）trx を試験のクラスごとの合格と不合格の数へ。使い方: python -I -X utf8 trxsum.py <突然変異> <trx>  → 突然変異\tクラス\t合格\t不合格\t赤か緑
import re, sys
sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
from collections import defaultdict
mu, path = sys.argv[1], sys.argv[2]
t = open(path, encoding='utf-8-sig').read()
cnt = defaultdict(lambda: [0, 0]); fails = defaultdict(list)
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
    name, out = m.group(1), m.group(2)
    cls = name.split('(')[0].rsplit('.', 1)[0].rsplit('.', 1)[-1]
    meth = name.split('(')[0].rsplit('.', 1)[-1]
    cnt[cls][0 if out == 'Passed' else 1] += 1
    if out != 'Passed': fails[cls].append(meth[:24])
for cls in sorted(cnt):
    p, f = cnt[cls]
    print(f"{mu}\t{cls}\t{p}\t{f}\t{'赤' if f else '緑'}\t{'・'.join(fails[cls])}")
