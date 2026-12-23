"""(2226) 腕 Z の検算の台本（ident.sh の --rewritten-tables 表@この台本）：c343rc〔(2225)〕の名の付け替えだけを通す。
使い方：python -I -X utf8 rename_rc.py <基準の生のファイル> <腕の生のファイル>。0＝基準の名を替えるとバイトまで一致・1＝ほかの違いがある・2＝表の名が違うか、替える字が無い。
fiscal_s は見出しの 1 列の名だけ、treasledger_s は item 列の値だけを替え、ほかのバイトは替えない。"""
import sys, os
a, b = sys.argv[1:3]
t = os.path.basename(a).split('_s')[0]
A = open(a, 'rb').read(); B = open(b, 'rb').read()
L = A.split(b'\n')
if t == 'fiscal':
    c = L[0].count(b'ledgerModernizationPerMonth')
    L[0] = L[0].replace(b'ledgerModernizationPerMonth', b'ledgerEngineerInvitePerMonth')
    if c != 1: print('見出しに替える列が', c, '個'); sys.exit(2)
elif t == 'treasledger':
    i = L[0].rstrip(b'\r').split(b'\t').index(b'item'); c = 0
    for n in range(1, len(L)):
        v = L[n].split(b'\t')
        if len(v) > i and v[i] == b'Modernization': v[i] = b'EngineerInvite'; L[n] = b'\t'.join(v); c += 1
    if c == 0: print('替える行が無い'); sys.exit(2)
else: print('この台本の表でない', t); sys.exit(2)
if b'\n'.join(L) == B: print('名の付け替え', c, '個のほかはバイトまで一致'); sys.exit(0)
print('名の付け替えのほかに違いがある'); sys.exit(1)
