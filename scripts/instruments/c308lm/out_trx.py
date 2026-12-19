# (2080) c308lm trx の結果（成否・試験の名・盤 2 の読みの行・失敗の文）を短く出す。呼び方：python -I -X utf8 scripts/instruments/c308lm/out_trx.py <trx>
import re, sys
t = open(sys.argv[1], encoding='utf-8').read()
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]*)"[^>]*outcome="(\w+)"', t): print(m.group(2), m.group(1)[-70:])
for m in re.findall(r'<StdOut>(.*?)</StdOut>', t, re.S):
    for l in m.splitlines():
        if l.startswith(('q', '門', '家内')): print(l.replace('&#xD;', '')[:300])
for m in re.findall(r'<Message>(.*?)</Message>', t, re.S): print('MSG', m.replace('&#xD;', '')[:250])
