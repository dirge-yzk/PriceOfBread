# (2100) c313ds 突然変異の表：trx から TE1〜TE6・StateProcureLedger・TransferDustRoot・D1〜D5 の赤と緑を形ごとに並べ、D の赤の文を 1 行ずつ添える。(2086) c309ds の写しに TDR と赤の文を足した。
#   呼び方：python -I -X utf8 mut_table.py <作業フォルダ> <名 …>（名＝pre post mut_new mut_mu131 …）
import sys, re, os, html
sys.stdout.reconfigure(newline="\n")   # LF で書く（Windows の文字モードの CRLF を避ける・measurements/ は LF）
W = sys.argv[1]; tags = sys.argv[2:]
keys = ['TE1_', 'TE2_', 'TE3_', 'TE5_', 'TE6_', 'SPL', 'TDR', 'D1_', 'D2_', 'D3_', 'D4_', 'D5_', 'D6_']
print('形\t' + '\t'.join(k.rstrip('_') for k in keys) + '\t他の赤\t数')
msgs = []
for t in tags:
    p = os.path.join(W, t + '.trx')
    if not os.path.exists(p): print(t + '\t欠け'); continue
    s = open(p, encoding='utf-8-sig').read()
    res = {}
    for seg in s.split('<UnitTestResult ')[1:]:
        m = re.match(r'[^>]*testName="([^"]*)"[^>]*outcome="(\w+)"', seg)
        if not m: continue
        full, out = m.group(1), m.group(2); n = full.split('.')[-1]
        if '.StateProcureLedgerTests.' in full: n = 'SPL' + n
        if '.TransferDustRootTests.' in full: n = 'TDR' + n
        res[n] = out
        if out != 'Passed' and n.startswith('D'):
            mm = re.search(r'<Message>(.*?)</Message>', seg, re.S)
            msgs.append(f'{t}\t{n[:3]}\t' + (html.unescape(mm.group(1)).replace('\r', ' ').replace('\n', ' ')[:160] if mm else ''))
    row, other = [], []
    for k in keys:
        v = [o for n, o in res.items() if n.startswith(k)]
        row.append('—' if not v else ('緑' if all(o == 'Passed' for o in v) else '赤'))
    for n, o in res.items():
        if o != 'Passed' and not any(n.startswith(k) for k in keys): other.append(n[:40])
    print(t + '\t' + '\t'.join(row) + '\t' + (','.join(other) or '0') + '\t' + str(len(res)))
print('-- D の赤の文')
for x in msgs: print(x)
