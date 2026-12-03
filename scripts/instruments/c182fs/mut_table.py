# (1598) c182fs 突然変異の trx を門ごとの赤と緑の表にする。呼び方：mut_table.py <作業フォルダ>
import sys, os, re
import xml.etree.ElementTree as ET
W = sys.argv[1]
COLS = [('既定', 'FactorySlotTests.旗は既定'), ('T1', 'FactorySlotTests.T1_'), ('T4(α)', 'FactorySlotTests.T4_'), ('T7', 'FactorySlotTests.T7_'),
        ('T9(β)', 'FactorySlotTests.T9_'), ('γ', 'FactorySlotLinkTests.γ_'), ('Link i', 'FactorySlotLinkTests.i_'), ('Link ii', 'FactorySlotLinkTests.ii_'),
        ('Link iii', 'FactorySlotLinkTests.iii_工場'), ('iii 対照', 'FactorySlotLinkTests.iii_対照'), ('Fslot T6', 'InstrumentsFslotTests.T6_')]
NAMES = {'m0': 'μ0 なし（旗 1 のコミットの木）', 'm1': 'μ1 減価の関数と呼びを戻す', 'm2': 'μ2 頭数 0 の 0 の代入を外す', 'm3': 'μ3 置き済みを Eligible の数で（指示文の形）',
         'm4': 'μ4 :824 の工場の prodW＝0 を外す', 'm5': 'μ5 既定を 0 へ戻す', 'm6': 'μ6 (β) の盤面だけ旗 0'}
print('# (1598) c182fs 突然変異（scripts/instruments/c182fs/mut.sh）・赤＝Failed・緑＝Passed・-＝走っていない')
print('変異\t' + '\t'.join(c for c, _ in COLS) + '\t合計\tその他の赤')
for m in ['m0', 'm1', 'm2', 'm3', 'm4', 'm5', 'm6']:
    p = os.path.join(W, m + '.trx')
    if not os.path.exists(p):
        print(NAMES[m] + '\t(trx なし＝ビルドの失敗か当たらない・' + m + '.log を見る)'); continue
    root = ET.parse(p).getroot()
    res = {}
    for e in root.iter():
        if e.tag.endswith('UnitTestResult'):
            res[e.get('testName')] = e.get('outcome')
    row = []
    used = set()
    for c, key in COLS:
        hit = [n for n in res if key in n]
        used.update(hit)
        if not hit: row.append('-'); continue
        row.append('赤' if any(res[n] != 'Passed' for n in hit) else '緑')
    other = [re.sub(r'^.*\.', '', n)[:40] for n in res if n not in used and res[n] != 'Passed']
    npass = sum(1 for v in res.values() if v == 'Passed')
    print(NAMES[m] + '\t' + '\t'.join(row) + '\t%d/%d\t%s' % (npass, len(res), '・'.join(other) if other else '-'))
