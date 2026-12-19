# (2088) c309ce 紙の台本：class_check.py を次の盤で回し、予言と合わせる。使い方：python -I -X utf8 paper.py <基準の生のフォルダ> <作業フォルダ> <armz1_class_rows.txt>
#   P1 基準の生を両方の腕として渡す（種 6〜10・3 表）→ 0
#   P2 armz1_class_rows.txt の形（印字の桁より小さい変わり・実際の行の差し替え）→ 0（1 回目の基準は m2075 で今の基準の生と軌道が違う＝同じ行を 1 回目の基準・腕の値へ差し替えた 2 本を比べる・(d) は飛ばす）
#   P3 合成〈所得の印字が同じで比の最後の桁だけ動く〉と〈所得も比も印字の 1 桁分だけ動く〉→ 0
#   P4 合成〈宣言の外の列が動く〉→ 1
#   P5 合成〈所得が動くのに比が動かない〉・〈比だけが桁を超えて動く〉→ 1
#   P6 合成〈所得の差が請求の和÷月数の 2 倍〉→ 1・〈ちょうど請求の和÷月数〉→ 0・〈請求の和（月数で割らない）〉→ 1（3 倍ゆるい件の直し）
import os, re, shutil, subprocess, sys
base, work, rows = sys.argv[1], sys.argv[2], sys.argv[3]
here = os.path.dirname(os.path.abspath(__file__))
CK = os.environ.get('POB_CK') or os.path.join(here, 'class_check.py')   # 台本の突然変異は POB_CK で差し替える
os.makedirs(work, exist_ok=True)


def run(a, b):
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', CK, a, b], capture_output=True, text=True, encoding='utf-8')
    return r.returncode, r.stdout.strip()


def rd(p):
    global EOL
    t = open(p, 'rb').read().decode('utf-8')
    EOL = '\r\n' if '\r\n' in t else '\n'
    return t.replace('\r\n', '\n').split('\n')


def wr(p, ls):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, 'wb').write(EOL.join(ls).encode('utf-8'))


res = []
EOL = '\n'


def put(name, want, got):
    ok = (got[0] == 0) == (want == 0) and (want != 1 or got[0] == 1)
    res.append(ok)
    print(('通った ' if ok else '外れた ') + name, '予言', want, '実際', got[0], got[1][:120])


# P1
for s in range(6, 11):
    for t in ('class', 'nation', 'spend'):
        p = '%s/%s_s%d.tsv' % (base, t, s)
        put('P1 %s_s%d 基準どうし' % (t, s), 0, run(p, p))

# P2 armz1 の行の差し替え
want = {}
for l in open(rows, 'rb').read().decode('utf-8').split('\n'):
    m = re.match(r'(\d+)\t(\d+)\t(q\d+)・([^・]+)・\d+・\d+\t(.*)$', l)
    if not m:
        continue
    cols = dict(re.findall(r'(earnedPerMonth|savingsToEarnedMonths)=([^/ ]+)/([^ ]+)', ' '.join([m.group(5)])) and [(k, (a, b)) for k, a, b in re.findall(r'(earnedPerMonth|savingsToEarnedMonths)=([^/ ]+)/([^ ]+)', m.group(5))])
    want.setdefault(int(m.group(1)), []).append((m.group(3), m.group(4), cols))
nrows = 0
for s, lst in want.items():
    L = rd('%s/class_s%d.tsv' % (base, s))
    h = L[0].split('\t')
    ie, ir = h.index('earnedPerMonth'), h.index('savingsToEarnedMonths')
    LA, LB = list(L), list(L)
    for q, nat, cols in lst:
        hit = [i for i in range(1, len(L)) if L[i].split('\t')[0] == q and L[i].split('\t')[1] == nat and L[i].split('\t')[3] == '3']
        if not hit:
            print('行が見つからない', s, q, nat)
            sys.exit(3)
        i = hit[0]
        ca, cb = L[i].split('\t'), L[i].split('\t')
        for k, v in cols.items():
            j = {'earnedPerMonth': ie, 'savingsToEarnedMonths': ir}[k]
            cb[j], ca[j] = v[0], v[1]
        LA[i], LB[i] = '\t'.join(ca), '\t'.join(cb); nrows += 1
    # 基準の生（m2085）は 1 回目の腕の基準（m2075）と軌道が違うので、その行を 1 回目の基準の値へ差し替えた写しを基準側にする（absrent_s は置かない＝(d) は飛ばす）
    wr('%s/p2/s%d/a/class_s%d.tsv' % (work, s, s), LA)
    wr('%s/p2/s%d/b/class_s%d.tsv' % (work, s, s), LB)
    put('P2 armz1 の行（種 %d・%d 行）' % (s, len(lst)), 0, run('%s/p2/s%d/a/class_s%d.tsv' % (work, s, s), '%s/p2/s%d/b/class_s%d.tsv' % (work, s, s)))
print('P2 差し替えた行', nrows)

# 合成の盤の素：種 8 の class_s から有限な行を選ぶ
S = 8
L0 = rd('%s/class_s%d.tsv' % (base, S))
h = L0[0].split('\t'); ie, ir, isv = h.index('earnedPerMonth'), h.index('savingsToEarnedMonths'), h.index('savingsStock')
pick = None
for i in range(2000, len(L0)):
    c = L0[i].split('\t')
    if len(c) > ir and c[3] == '3' and c[ie] not in ('nan', '0') and c[ir] not in ('nan', '0'):
        pick = i; break
c0 = L0[pick].split('\t')


def arm(name, mut):
    L = list(L0); c = list(c0); mut(c); L[pick] = '\t'.join(c)
    p = '%s/%s/class_s%d.tsv' % (work, name, S)
    wr(p, L)
    return p


def tweak(c, e=None, r=None, col=None, val=None):
    if e is not None: c[ie] = e
    if r is not None: c[ir] = r
    if col is not None: c[col] = val


def unit(s):
    d = s.split('.')[1] if '.' in s else ''
    return 10.0 ** -len(d)


def inc(s, k):  # 印字の最後の桁を k 動かす
    from decimal import Decimal
    return str(Decimal(s) + Decimal(k) * Decimal(10) ** -(len(s.split('.')[1]) if '.' in s else 0))


A = '%s/class_s%d.tsv' % (base, S)
e0, r0 = c0[ie], c0[ir]
put('P3a 所得そのまま・比の最後の桁 +1', 0, run(A, arm('p3a', lambda c: tweak(c, r=inc(r0, 1)))))
put('P3b 所得の最後の桁 +1・比は積が同じになる側へ（印字の丸めの内）', 0, run(A, arm('p3b', lambda c: tweak(c, e=inc(e0, 1), r=inc(r0, 0)))))
put('P4 savingsStock が動く', 1, run(A, arm('p4', lambda c: tweak(c, col=isv, val=inc(c0[isv], 1)))))
put('P4b sizeK が動く', 1, run(A, arm('p4b', lambda c: tweak(c, col=5, val=inc(c0[5], 1)))))
e1 = repr(float(e0) * (1 + 1e-6))
put('P5a 所得が 1e-6 動いて比が動かない', 1, run(A, arm('p5a', lambda c: tweak(c, e=e1))))
put('P5b 比だけが 1e-6 動く', 1, run(A, arm('p5b', lambda c: tweak(c, r=repr(float(r0) * (1 + 1e-6))))))

# P6 請求の和と合わせる
best = None
for s in range(6, 11):
    Lc = rd('%s/class_s%d.tsv' % (base, s))
    keys = set((x.split('\t')[0], x.split('\t')[1]) for x in Lc[1:] if len(x.split('\t')) > 3 and x.split('\t')[3] == '3' and x.split('\t')[8] not in ('nan', '0'))
    for l in rd('%s/absrent_s%d.tsv' % (base, s))[1:]:
        c = l.split('\t')
        if len(c) > 5 and float(c[5]) > 0 and c[4] == '3' and ('q' + c[1], c[2]) in keys and (best is None or float(c[5]) > float(best[1][5])):
            best = (s, c)
if best is None:
    print('正の請求の行が無い'); sys.exit(3)
sd, ac = best
q, nat, bill = ac[1], ac[2], float(ac[5])
Lb = rd('%s/class_s%d.tsv' % (base, sd))
pi_ = [i for i in range(1, len(Lb)) if Lb[i].split('\t')[0] == 'q' + q and Lb[i].split('\t')[1] == nat and Lb[i].split('\t')[3] == '3']
if not pi_:
    print('class_s に行が無い', q, nat); sys.exit(3)
i = pi_[0]; cb = Lb[i].split('\t'); ea, ra = float(cb[ie]), float(cb[ir])
absrows = [l.split('\t') for l in rd('%s/absrent_s%d.tsv' % (base, sd))[1:] if len(l.split('\t')) > 5 and l.split('\t')[1] == q and l.split('\t')[2] == nat]
tot = sum(float(x[5]) for x in absrows)
mo = max(int(x[4]) for x in absrows)
print('P6 盤', sd, 'q' + q, nat, '請求の和', tot, '月数', mo, '所得', ea)


def p6(name, d):
    L = list(Lb); c = list(cb); en = ea + d
    c[ie] = '%.10g' % en; c[ir] = '%.10g' % (ra * ea / en)
    L[i] = '\t'.join(c)
    wr('%s/%s/class_s%d.tsv' % (work, name, sd), L)
    shutil.copy('%s/absrent_s%d.tsv' % (base, sd), '%s/%s/absrent_s%d.tsv' % (work, name, sd))
    return run('%s/class_s%d.tsv' % (base, sd), '%s/%s/class_s%d.tsv' % (work, name, sd))


put('P6a 差＝請求の和÷月数（正）', 0, p6('p6a', tot / mo))
put('P6b 差＝請求の和÷月数の 2 倍', 1, p6('p6b', 2 * tot / mo))
put('P6c 差＝請求の和（月数で割らない＝旧の 3 倍ゆるい形なら通ってしまう）', 1, p6('p6c', tot))
put('P6d 差＝請求の和÷月数の半分（所得の足しが足りない）', 0, p6('p6d', tot / mo / 2))
print('全て予言どおり' if all(res) else '予言の外れあり', sum(res), '/', len(res))
