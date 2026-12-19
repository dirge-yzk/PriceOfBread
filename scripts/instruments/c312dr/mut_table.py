# (2098) c312dr 突然変異の表：mut_<形>.trx から盤ごとの赤と緑を読み、事前登録 6. の予言の表と並べる。
#   呼び方：python -I -X utf8 mut_table.py <作業フォルダ> > measurements/m2098_20261220/mut_table.txt
import sys, os, re
sys.stdout.reconfigure(newline='\n')
W = sys.argv[1]
COLS = ['M1', 'M1s', 'M2', 'M2s', 'M3', 'M4', 'M4s', 'M5', 'M6', 'G1', 'G2', 'T8', 'T8s', 'T9', 'TD', 'HD', 'C1', 'C2']
def col(name):
    small = 'E-289' in name or 'e-289' in name
    for pre, c in (('M1_', 'M1'), ('M2_', 'M2'), ('M4_', 'M4')):
        if '.' + pre in name: return c + ('s' if small else '')
    for pre, c in (('M3_', 'M3'), ('M5_', 'M5'), ('M6_', 'M6'), ('G1_', 'G1'), ('G2_', 'G2'), ('T8s_', 'T8s'), ('T8_', 'T8'), ('T9_', 'T9')):
        if '.' + pre in name: return c
    if 'TakeDustFloorTests.保有が塵でも返す' in name: return 'TD'
    if 'HeirDebtSettledMovedTests.' in name: return 'HD'
    if '按分の本体は符号つきで微小な額も配り切る' in name: return 'C1'
    if '移し方の1本は動いた額を両側に書き受け手不在なら動かさない' in name: return 'C2'
    return None
# 事前登録 6. の予言（赤の升だけ・それ以外は緑）
PRED = {
 'new': set(),
 'noop': set(COLS) - {'C1', 'C2'},
 'm549_9': {'M1', 'M1s', 'M4s'}, 'm549_12': {'M1s', 'M4s'},
 'm203_9': {'M1s', 'M2', 'M2s', 'M4s', 'T8', 'T8s', 'T9', 'TD', 'HD'}, 'm203_12': {'M1s', 'M2s', 'M4s', 'T8s'},
 'm174_9': {'M1', 'M1s', 'M3', 'M4s', 'M5'}, 'm174_12': {'M1s', 'M4s', 'M5'},
 'm63_9': {'M4', 'M4s', 'M6'}, 'm63_12': {'M4s', 'M6'},
 'm2319_12': {'M6'}, 'm2319_9': {'M6'},
 'm294_9': {'T8', 'T8s', 'T9'}, 'm294_12': {'T8s'},
 'mgot': {'G1', 'G2'}, 'mret': set(),
}
print('形\t' + '\t'.join(COLS) + '\t予言との違い\tその他の赤')
for form in PRED:
    p = os.path.join(W, f'mut_{form}.trx')
    if not os.path.exists(p):
        print(f'{form}\t(trx なし・{open(os.path.join(W, "mut_" + form + ".done"), encoding="utf-8").read().strip() if os.path.exists(os.path.join(W, "mut_" + form + ".done")) else "未"})'); continue
    s = open(p, encoding='utf-8-sig').read()
    res = {}; other = []
    for m in re.finditer(r'<UnitTestResult [^>]*?testName="([^"]*)"[^>]*?outcome="([^"]*)"', s):
        name, out = m.group(1).replace('&quot;', '"'), m.group(2)
        c = col(name)
        if c is None:
            if out != 'Passed': other.append(name.split('.')[-1][:40])
            continue
        res[c] = '赤' if out != 'Passed' else '緑'
    row = [res.get(c, '無') for c in COLS]
    diff = [c for c in COLS if (res.get(c) == '赤') != (c in PRED[form])]
    print(f'{form}\t' + '\t'.join(row) + '\t' + ('一致' if not diff else '違い:' + ','.join(diff)) + '\t' + (','.join(other) if other else '-'))
