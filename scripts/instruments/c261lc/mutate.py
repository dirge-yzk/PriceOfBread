# (1887) c261lc：門 10 の突然変異（使い捨ての台帳を作る）。使い方：python -I -X utf8 mutate.py <台帳> M1|M2 <出力>
#  M1＝［手］の無い S16-02 の 13 列目を classify と違う区分（画面）にする。
#  M2＝印〈4 段で打ち切り〉の付いた世界（先を追っていない）の最初の働く行を、印を外して〈世界〉に戻す。
import re, sys
src, mode, dst = sys.argv[1:4]
out = []; done = None
for l in open(src, 'rb').read().decode('utf-8').split('\n'):
    if done is None and re.match(r'^\| S\d\d-', l):
        c = [x.strip() for x in l.strip().strip('|').split('|')]
        if len(c) == 13:
            if mode == 'M1' and c[0] == 'S16-02':
                assert c[12].startswith('世界：'); c[12] = '画面：' + c[12][3:]; done = c[0]; l = '| ' + ' | '.join(c) + ' |'
            if mode == 'M2' and c[12].startswith('世界（先を追っていない）：') and c[12].endswith('［4 段で打ち切り］') and c[8].startswith('働く'):
                c[12] = '世界：' + c[12][len('世界（先を追っていない）：'):-len('［4 段で打ち切り］')]; done = c[0]; l = '| ' + ' | '.join(c) + ' |'
    out.append(l)
assert done
open(dst, 'wb').write('\n'.join(out).encode('utf-8'))
print(mode, '変えた行', done)
