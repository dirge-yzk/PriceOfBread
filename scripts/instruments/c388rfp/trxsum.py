# (2431) c388rfp trx を試験のクラスごとの合格と不合格へ。使い方: python -I -X utf8 trxsum.py <突然変異> <trx>
import collections, sys, xml.etree.ElementTree as ET
sys.stdout.reconfigure(newline='\n')
cnt = collections.defaultdict(lambda: [0, []])
for r in ET.parse(sys.argv[2]).getroot().iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult'):
    full, _, arg = r.get('testName').partition('('); cls, meth = full.split('.')[-2:]
    if r.get('outcome') == 'Passed': cnt[cls][0] += 1
    else: cnt[cls][1].append(meth[:22] + ('(' + arg.split('"')[1] + ')' if '"' in arg else ''))
for c in sorted(cnt): print(sys.argv[1], c, cnt[c][0], len(cnt[c][1]), '赤' if cnt[c][1] else '緑', '・'.join(sorted(cnt[c][1])), sep='\t')
