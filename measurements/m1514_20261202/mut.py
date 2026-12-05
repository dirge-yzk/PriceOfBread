# (1514) c167zl 突然変異：台帳の写しを作って c167zl/ledger_check.py を回し、引けない錨の理由ごとの数を並べる（使い捨て・main の台帳は触らない）
# 使い方: python -X utf8 mut.py <repo> <commit> <台帳 md> <作業フォルダ> <出力 txt>
import sys, re, subprocess, collections, os
repo, commit, md, wk, out = sys.argv[1:6]
chk = os.path.join(repo, 'scripts/instruments/c167zl/ledger_check.py')
base = open(md, 'rb').read()
STAMP = '—（RuptureWindowQuartersOnCrush は消した＝(1387) c147rk・28ea73082）'.encode('utf-8')
assert base.count(STAMP) == 1
def run(name, b):
    p = os.path.join(wk, 'ledger_' + name + '.md'); open(p, 'wb').write(b)
    r = subprocess.run([sys.executable, '-X', 'utf8', chk, repo, commit, p], capture_output=True)
    t = r.stdout.decode('utf-8').replace('\r', '')
    open(os.path.join(wk, 'lc_' + name + '.txt'), 'wb').write(t.encode('utf-8'))
    ls = t.split('\n')
    why = collections.Counter(l.rsplit(' ', 1)[-1] for l in ls if l.startswith('  引けない:'))
    g1 = re.search(r'門1 (\S+?)・', [l for l in ls if l.startswith('門ごと')][0]).group(1)
    stamp = re.search(r'消した印 (\d+)', ls[0]).group(1)
    return dict(name=name, rc=r.returncode, g1=g1, fails=sum(why.values()), stamp=int(stamp), why=dict(sorted(why.items())), lines=[l for l in ls if l.startswith('  引けない:')])
def sub1(b, old, new):
    assert b.count(old) == 1, old
    return b.replace(old, new)
# 普通の錨 1 本（μ3）：台帳の最初の行の最初の file:line:名 の錨
m3 = re.search(rb'(?m)^\| S\d\d-[^\n]*?\| ([A-Za-z_.]+\.cs):(\d+):([^;|\n]+?) *[;|]', base)
a3 = m3.group(1) + b':' + m3.group(2) + b':' + m3.group(3)
MUT = {
 'mu1': lambda b: sub1(b, STAMP, STAMP.replace(b'28ea73082', b'0000000a1')),
 'mu2': lambda b: sub1(b, STAMP, STAMP[len('—'.encode('utf-8')):]),
 'mu3': lambda b: b[:m3.start(1)] + m3.group(1) + b':' + str(int(m3.group(2)) + 1).encode() + b':' + m3.group(3) + b[m3.end(3):],
 'mu4': lambda b: sub1(b, STAMP, STAMP.replace('・28ea73082'.encode('utf-8'), b'')),
}
# 27 本に仮の SHA を足した写し（門 1 が通る形）：SHA の無い〈—（…）〉の錨の末尾へ〈・<commit の短い SHA>〉、字の型の違う 11 本は〈X は消した＝…〉へ直す代わりに丸ごと 1 つの仮の印へ
short = subprocess.run(['git', '-C', repo, 'rev-parse', '--short=9', commit], capture_output=True, text=True).stdout.strip()
def fix27(b):
    t = b.decode('utf-8'); n = 0; outl = []
    for l in t.split('\n'):
        if re.match(r'^\| S\d\d-', l):
            cells = l.split('|')
            parts = cells[5].split(';')
            for i, a in enumerate(parts):
                s = a.strip()
                if s.startswith('—（') and not re.search(r'・[0-9a-f]{7,40}）$', s):
                    if 'は消した＝' in s or 'は消えた＝' in s: s2 = s[:-1] + '・' + short + '）'
                    else: s2 = '—（仮の名 は消した＝仮・' + short + '）'
                    parts[i] = a.replace(s, s2); n += 1
            cells[5] = ';'.join(parts); l = '|'.join(cells)
        outl.append(l)
    assert n == 27, n
    return '\n'.join(outl).encode('utf-8')
res = []
b0 = run('base', base); res.append(('基（d71f08e97 の台帳）', b0))
for k, f in MUT.items(): res.append((k + '（基に当てた）', run(k, f(base))))
fx = fix27(base)
f0 = run('fix27', fx); res.append(('27 本に仮の SHA を足した写し', f0))
for k, f in MUT.items(): res.append((k + '（27 本を足した写しに当てた）', run('fix27_' + k, f(fx))))
with open(out, 'wb') as fo:
    w = lambda s: fo.write((s + '\n').encode('utf-8'))
    w(f'# 木 {commit}・台本 scripts/instruments/c167zl/ledger_check.py・μ3 の錨 {a3.decode()}・μ1/μ2/μ4 の印 {STAMP.decode("utf-8")}')
    w('名\t終了コード\t門1\t引けない錨\t消した印\t理由ごと\t基との差の行')
    for label, r in res:
        ref = f0 if '27 本を足した写しに' in label else b0
        new = [l for l in r['lines'] if l not in ref['lines']]
        w(f"{label}\t{r['rc']}\t{r['g1']}\t{r['fails']}\t{r['stamp']}\t{r['why']}\t{' / '.join(x.strip() for x in new) or '—'}")
