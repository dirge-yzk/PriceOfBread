# (1887) c261lc：台帳 docs/機能の台帳.md を直す（バイトで読み書き＝改行を保つ）。
#  ① S22-H039 を 政策金利の側（S22-H039・画面に残る）と貸出金利の側（S22-H039b・消した）に割る。
#  ② 13 列目で、世界の行の印〈4 段で打ち切り〉付きの区分の字を 世界（先を追っていない） へ替える（字だけ）。
# 使い方：python -I -X utf8 apply_ledger.py <台帳（入力）> <台帳（出力）>
import re, sys
src, dst = sys.argv[1:3]
t = open(src, 'rb').read().decode('utf-8')
out = []; n_cut = 0; n_split = 0
for l in t.split('\n'):
    if re.match(r'^\| S\d\d-', l):
        c = [x.strip() for x in l.strip().strip('|').split('|')]
        if len(c) == 13:
            if c[0] == 'S22-H039':
                n_split += 1
                lend = list(c); lend[0] = 'S22-H039b'; lend[2] = '貸出金利の表示'
                lend[3] = '画面の貸出金利の行（S22-H039 の貸出金利の側・文書 L4427）'
                lend[9] = '(1887) c261lc：S22-H039 の貸出金利の側を割った行。貸出金利の器は休眠＝常に 0.0%（H033）で、行は (1854) c253lr で消した（38d0e473d）'
                c[2] = '政策金利の表示'
                c[3] = '政策金利の行（段の列＋目標と実効）＝文書 L4427（粒＝見出し・未分割）の政策金利の側'
                c[4] = 'FiscalTables.cs:301:RateStageNames'
                c[6] = '表示'
                c[8] = '一部だけ働く（(1887) c261lc：政策金利の段の行は Display/FiscalTables.cs:301〜304 に残る＝目標の段は兌換維持の錠の外だけ選べ、錠の間は現在の値だけ見せる・貸出金利の側は S22-H039b へ割った）'
                c[9] = '(1887) c261lc：S22-H039 を政策金利の側と貸出金利の側に割った（S01-H006d の割り方の前例）。表示の行（画面の点検の線・App は読むだけ）'
                c[10] = '—'; c[11] = '—'
                c[12] = '画面：Display/FiscalTables.cs:301'
                out.append('| ' + ' | '.join(c) + ' |')
                out.append('| ' + ' | '.join(lend) + ' |')
                continue
            u = c[12]
            if c[0] == 'S12-H006c':
                c[12] = u + '［手で・錨が式の行で classify は名で引けない＝Meritocracy.cs は世界のコード］'
                l = '| ' + ' | '.join(c) + ' |'
            if u.startswith('世界：') and '［4 段で打ち切り］' in u:
                c[12] = '世界（先を追っていない）：' + u[len('世界：'):]; n_cut += 1
                l = '| ' + ' | '.join(c) + ' |'
    out.append(l)
assert n_split == 1
open(dst, 'wb').write('\n'.join(out).encode('utf-8'))
print('割った', n_split, '・先を追っていない 区分の字を替えた', n_cut)
