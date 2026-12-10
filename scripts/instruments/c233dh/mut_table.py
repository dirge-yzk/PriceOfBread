# (1783) c233dh 突然変異の表：<出力>/<μ>.trx から門ごとの赤と緑を並べる。
# 使い方：python -I -X utf8 mut_table.py <出力フォルダ>
import sys, os
import xml.etree.ElementTree as ET
O = sys.argv[1]
SHORT = {'国の数と同じ数の国が': 'G1', '自国の項は規模で動かず': 'G2', '自国の項の端は': 'G3', '国の数が変わると': 'G4', '多国の判定は全ての国へ国の数': 'G4配線',
         '親の産業を全ての国で一律に': 'T1', '一国の親の産業を増やすと': 'T2', '世界の和は巡回の順に': 'T4', '技術力は70かけるSかけるCで': 'T5'}
COLS = ['G1', 'G2', 'G3', 'G4', 'G4配線', 'T1', 'T2', 'T4', 'T5']
def short(name):
    for k, v in SHORT.items():
        if k in name: return v
    return name
EXPECT = {'mu1': 'G1', 'mu2': 'G4', 'mu3': 'G2', 'mu4': 'T1', 'mu5': 'G1', 'mu6': 'G4配線'}
print('μ\t' + '\t'.join(COLS) + '\t予言の門\t判定')
for mu in EXPECT:
    p = os.path.join(O, f'{mu}.trx')
    if not os.path.exists(p): print(f'{mu}\t（trx なし）'); continue
    res = {}
    for e in ET.parse(p).getroot().iter():
        if e.tag.endswith('UnitTestResult'): res[short(e.get('testName', ''))] = e.get('outcome')
    row = ['赤' if res.get(t) == 'Failed' else '緑' if res.get(t) == 'Passed' else '-' for t in COLS]
    ok = res.get(EXPECT[mu]) == 'Failed'
    print(f'{mu}\t' + '\t'.join(row) + f'\t{EXPECT[mu]}\t{"予言どおり赤" if ok else "予言の門が緑＝穴"}')
