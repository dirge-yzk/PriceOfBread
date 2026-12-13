# (1842) c250rs（c249hl の写し） trx の試験ごとの結果を 1 行ずつ出す（OUTCOME <結果> <試験の名>）。呼び方: python -I -X utf8 trx_outcome.py <trx>
import sys, xml.etree.ElementTree as ET
ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
root = ET.parse(sys.argv[1]).getroot()
for r in root.iter('{%s}UnitTestResult' % ns['t']):
    print(f"OUTCOME {r.get('outcome')} {r.get('testName')}")
