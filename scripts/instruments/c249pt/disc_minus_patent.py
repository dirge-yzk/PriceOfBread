# (1840) c249pt 検算の台本（--rewritten-tables disc_s@scripts/instruments/c249pt/disc_minus_patent.py）。
# 呼び方：python -X utf8 -I disc_minus_patent.py <基準の disc_s の生> <腕の disc_s の生>
# 0＝腕の表は、基準の表から〈行の名の列が 特許 の行〉だけを除いた物とバイト一致（行の順序も同じ）。それ以外は 1 を返し最初の食い違いを出す。
import sys
def rows(p):
    return open(p, 'rb').read().decode('utf-8').replace('\r\n', '\n').split('\n')
base = rows(sys.argv[1]); arm = rows(sys.argv[2])
kept = [l for l in base if '特許' not in l.split('\t')]
dropped = len(base) - len(kept)
if kept == arm:
    print(f'OK 特許の行 {dropped} 行だけが基準から消えた（他は全行一致・{len(arm)} 行）'); sys.exit(0)
for i, (a, b) in enumerate(zip(kept, arm)):
    if a != b:
        print(f'DIFF 行 {i + 1}：基準〔{a[:80]}〕 腕〔{b[:80]}〕'); sys.exit(1)
print(f'DIFF 行数 基準（特許を除く）{len(kept)} 腕 {len(arm)}'); sys.exit(1)
