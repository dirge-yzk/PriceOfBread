# (1709) c209fo：c208mr/p4_cmp.py（p4z.py への薄い口）の自己確かめ。基準の生から小さな表を写して 3 本の腕を作り、p4_cmp.py の判定を見る。
#   A＝基準の写しそのまま（当たり）／B＝既知の揺れだけ違う（burscan_s の seconds・clock_s の kind=C 行の worldTotalPerMonth・dep_s の callerLine）＝当たり／
#   C＝本物の違い 1 つ（cederule_s1 の 1 行 1 セル）＝外れ。期待どおりなら 0 を返す。
# 使い方：python -I -X utf8 p4_cmp_selfcheck.py <基準の生> <作業フォルダ>
import os, shutil, subprocess, sys

base_src, work = sys.argv[1], sys.argv[2]
here = os.path.dirname(os.path.abspath(__file__))
p4 = os.path.join(here, '..', 'c208mr', 'p4_cmp.py')
names = ['burscan_s1.tsv', 'clock_s1.tsv', 'dep_s1.tsv', 'cederule_s1.tsv']


def mk(d):
    shutil.rmtree(d, ignore_errors=True); os.makedirs(d)


def rd(p):
    return open(p, 'rb').read()


def wr(p, b):
    open(p, 'wb').write(b)


def cells(b, fn):
    nl = b.split(b'\n'); out = []
    for i, ln in enumerate(nl):
        out.append(fn(i, ln))
    return b'\n'.join(out)


dirs = {k: os.path.join(work, k) for k in 'baseA armA armB armC'.split()}
for d in dirs.values():
    mk(d)
for nm in names:
    for d in dirs.values():
        shutil.copy(os.path.join(base_src, nm), os.path.join(d, nm))
# B：既知の揺れ
p = os.path.join(dirs['armB'], 'burscan_s1.tsv')
wr(p, cells(rd(p), lambda i, l: (b'\t'.join(l.split(b'\t')[:1] + [b'9.99'] + l.split(b'\t')[2:]) if i == 1 else l)))
p = os.path.join(dirs['armB'], 'clock_s1.tsv')
def clk(i, l):
    f = l.split(b'\t')
    if i > 0 and f[0] == b'C' and len(f) > 5:
        f[5] = b'123456.789'; return b'\t'.join(f)
    return l
wr(p, cells(rd(p), clk))
p = os.path.join(dirs['armB'], 'dep_s1.tsv')
def dep(i, l):
    f = l.split(b'\t')
    if i > 0 and len(f) > 4:
        f[4] = b'99999'; return b'\t'.join(f)
    return l
wr(p, cells(rd(p), dep))
# C：本物の違い（cederule_s1 の 2 行目の 5 番目のセルへ文字を足す）
p = os.path.join(dirs['armC'], 'cederule_s1.tsv')
def real(i, l):
    if i == 1:
        f = l.split(b'\t'); f[4] = f[4] + b'7'; return b'\t'.join(f)
    return l
wr(p, cells(rd(p), real))


def run(arm):
    r = subprocess.run([sys.executable, '-X', 'utf8', '-I', p4, dirs['baseA'], dirs[arm]], capture_output=True, text=True, encoding='utf8')
    o = r.stdout.strip().splitlines()
    print(f'[{arm}] rc={r.returncode} ' + ' / '.join(x.strip() for x in o if ('まとめ' in x or x.strip().startswith('P4 ') or '不一致:' in x))[:400])
    return o


res = {}
for a in ('armA', 'armB', 'armC'):
    o = run(a); res[a] = any(x.startswith('P4 当たり') for x in o)
ok = res['armA'] and res['armB'] and not res['armC']
print('自己確かめ ' + ('通った（A 当たり・B 当たり・C 外れ）' if ok else f'外れ {res}'))
sys.exit(0 if ok else 1)
