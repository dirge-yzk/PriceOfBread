# (1776) c230ow 突然変異の表：<出力>/<μ>.trx から門ごとの赤と緑を並べる。
# 使い方：python -I -X utf8 mut_table.py <出力フォルダ>
import sys, glob, os, re
import xml.etree.ElementTree as ET
O = sys.argv[1]
SHORT = {'親の産業を全ての国で一律に': 'T1', '一国の親の産業を増やすと': 'T2', '自国の項の端は': 'T3', '世界の和は巡回の順に': 'T4', '技術力は70かけるSかけるCで': 'T5'}
def short(name):
    for k, v in SHORT.items():
        if k in name: return v
    return name
EXPECT = {'mu1': 'T1', 'mu2': 'T2', 'mu3': 'T5', 'mu4': 'T5', 'mu5': 'T3', 'mu6': 'T4'}
print('μ\t' + '\t'.join(['T1', 'T2', 'T3', 'T4', 'T5']) + '\t予言の門\t判定')
for mu in ['mu1', 'mu2', 'mu3', 'mu4', 'mu5', 'mu6']:
    p = os.path.join(O, f'{mu}.trx')
    if not os.path.exists(p): print(f'{mu}\t（trx なし）'); continue
    root = ET.parse(p).getroot()
    res = {}
    for e in root.iter():
        if e.tag.endswith('UnitTestResult'): res[short(e.get('testName', ''))] = e.get('outcome')
    row = ['赤' if res.get(t) == 'Failed' else '緑' if res.get(t) == 'Passed' else '-' for t in ['T1', 'T2', 'T3', 'T4', 'T5']]
    ok = res.get(EXPECT[mu]) == 'Failed'
    print(f'{mu}\t' + '\t'.join(row) + f'\t{EXPECT[mu]}\t{"予言どおり赤" if ok else "予言の門が緑＝穴"}')
