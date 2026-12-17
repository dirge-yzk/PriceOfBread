# (2002) c288cq：trx の試験ごとの結果を 1 行ずつ出す（名前の順）。使い方: python -I -X utf8 trx_sum.py <trx>
import sys, xml.etree.ElementTree as ET
ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
root = ET.parse(sys.argv[1]).getroot()
rs = sorted((r.get("testName"), r.get("outcome")) for r in root.iterfind(".//t:UnitTestResult", ns))
c = {}
for n, o in rs:
    print(f"{'赤' if o == 'Failed' else '緑' if o == 'Passed' else o}\t{n}")
    c[o] = c.get(o, 0) + 1
print("計 " + " ".join(f"{k}={v}" for k, v in sorted(c.items())))
