# trx から試験ごとの結果を 1 行ずつ（クラス.名 結果）出す。
import sys, xml.etree.ElementTree as ET
ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
r = ET.parse(sys.argv[1]).getroot(); cnt = {}
for u in r.iter('{%s}UnitTestResult' % ns['t']):
    o = u.get('outcome'); n = u.get('testName'); cnt[o] = cnt.get(o, 0) + 1
    if o != 'Passed' or (len(sys.argv) > 2 and sys.argv[2] == 'all'): print(o, n)
print('件数', cnt)
