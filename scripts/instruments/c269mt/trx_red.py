# (1917) c269mt：trx から合計・通過・赤の数と赤の試験の名を 1 行ずつ出す。使い方: python -I -X utf8 trx_red.py <trx> <ラベル>
import sys, xml.etree.ElementTree as ET
p, lab = sys.argv[1], sys.argv[2]
try:
    root = ET.parse(p).getroot()
except Exception as e:
    print(f'{lab}\ttrx が読めない\t{e}'); sys.exit(0)
ns = {'t': root.tag.split('}')[0].strip('{')}
res = root.findall('.//t:UnitTestResult', ns)
red = sorted(r.get('testName') for r in res if r.get('outcome') != 'Passed')
print(f'{lab}\t合計 {len(res)}\t通過 {len(res) - len(red)}\t赤 {len(red)}')
for n in red:
    print(f'{lab}\t赤\t{n}')
