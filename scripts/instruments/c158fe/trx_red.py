# (1463) c158fe trx から 合格・失敗の数と赤の試験の名を 1 行に書く。
import sys, re
s = open(sys.argv[1], encoding='utf-8-sig').read()
res = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', s)
red = sorted(n.split('.')[-1] for n, o in res if o != 'Passed')
print(f"{sys.argv[2]}\t合格 {sum(1 for _, o in res if o == 'Passed')}\t赤 {len(red)}\t" + ' | '.join(red))
