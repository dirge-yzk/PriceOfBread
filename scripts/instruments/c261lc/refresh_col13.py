# (1887) c261lc：台帳の 13 列目を、classify の流し直し（uses）の区分へ寄せる（印の無い食い違いの行だけ・読み手を手で読み直さない）。
# 錨の取り直しの後で門 10 の突き合わせが落ちた時に回す（行番号が動くと classify の区分も動く）。手の印（［…手で…］）の行と〈消した〉の行は触らない。
# 使い方：python -I -X utf8 refresh_col13.py <台帳（入力）> <uses.tsv（取り直した台帳で流した物）> <台帳（出力）>
import csv, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import crosscheck
src, uses, dst = sys.argv[1:4]
U = {r[0]: r for r in list(csv.reader(open(uses, encoding='utf-8'), delimiter='\t'))[1:]}
out = []; ch = []
for l in open(src, 'rb').read().decode('utf-8').split('\n'):
    if re.match(r'^\| S\d\d-', l):
        c = [x.strip() for x in l.strip().strip('|').split('|')]
        if len(c) == 13 and c[0] in U:
            d = crosscheck.derive(U[c[0]]); use = c[12]
            if d != use.split('：')[0] and not crosscheck.HAND.search(use) and not (c[8].startswith('消した') and use.startswith(crosscheck.GONE_USE)) and d not in ('無し', '未判定（錨なし）'):
                path = U[c[0]][4].strip() or '—'
                mark = '［4 段で打ち切り］' if ('打ち切り' in U[c[0]][7] or '先を追わず' in U[c[0]][7]) else ''
                c[12] = f'{d}：{path}{mark}'; ch.append(c[0])
                l = '| ' + ' | '.join(c) + ' |'
    out.append(l)
open(dst, 'wb').write('\n'.join(out).encode('utf-8'))
print('寄せた行', len(ch), ch)
