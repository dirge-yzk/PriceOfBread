# (1454) 合流：c156mp/mp_gate.py の写し（種の起点 SB だけ足した・門は同じ）＝元の注：(1449) c156mp 腕 B の門と記録の集計（エンジンを呼ばない・生の表だけ）。
# 使い方：python mp_gate.py <腕の ins> <基線の ins> [種の数]
# 門（事前登録）：越境の移民の和が基線の 1/10 以上（種ごと）。
# 史実の桁の線（記録の段も兼ねて並べる）：米の越境の受け入れ 1850〜1913 年（史実 約 30,000 千人・桁の線 3,000〜300,000）。0 の種の数。
# 記録：移民の法の段の分布・国ごとに Selective・Closed へ初めて進んだ年・lawstep の移民の法の段の件数（書き手ごと）・国ごとの締めの件数・種ごとに monlaw と nation が基線とバイト一致か。
import sys, collections, os
A, B = sys.argv[1], sys.argv[2]; NS = int(sys.argv[3]) if len(sys.argv) > 3 else 10
SB = int(os.environ.get('SB', '1'))   # (1454) S11 は 11
US = 'アメリカ'

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            yield ix, ln.rstrip('\n').split('\t')

def read(D, s):
    year = {}; law = {}
    for ix, r in rows(f'{D}/monlaw_s{s}.tsv'):
        q = int(r[ix['quarter']]); year[q] = int(r[ix['year']]); law[(q, r[ix['nation']])] = int(r[ix['ImmigrationRestriction']])
    xs = 0.0; us = 0.0
    for ix, r in rows(f'{D}/xmig_s{s}.tsv'):
        v = float(r[ix['movedKPerQuarter']]); xs += v
        if r[ix['toNation']] == US and 1850 <= year.get(int(r[ix['quarter']]), 0) <= 1913: us += v
    steps = collections.Counter()
    for ix, r in rows(f'{D}/lawstep_s{s}.tsv'):
        if r[ix['axis']] != 'ImmigrationRestriction': continue
        fr, to = int(r[ix['fromStage']]), int(r[ix['toStage']])
        steps[('up' if to > fr else 'down', r[ix['writerCode']])] += 1
        if to > fr: steps[('upNation', r[ix['nation']])] += 1
    return year, law, xs, us, steps

def same(p, q):
    if not (os.path.exists(p) and os.path.exists(q)): return None
    if os.path.getsize(p) != os.path.getsize(q): return False
    with open(p, 'rb') as f, open(q, 'rb') as g:
        while True:
            a = f.read(1 << 20); b = g.read(1 << 20)
            if a != b: return False
            if not a: return True

out = []
fail = 0
dist = {'A': collections.Counter(), 'B': collections.Counter()}
firsts = {'A': {}, 'B': {}}
stepsTot = {'A': collections.Counter(), 'B': collections.Counter()}
usz = {'A': 0, 'B': 0}
for s in range(SB, SB + NS):
    ya, la, xa, ua, sa = read(A, s)
    yb, lb, xb, ub, sb = read(B, s)
    ok = xa >= xb / 10
    fail += not ok
    sm = same(f'{A}/monlaw_s{s}.tsv', f'{B}/monlaw_s{s}.tsv'); sn = same(f'{A}/nation_s{s}.tsv', f'{B}/nation_s{s}.tsv')
    out.append(f's{s} 越境の和 腕 {xa:.0f} 基線 {xb:.0f} 比 {xa / xb if xb > 0 else float("nan"):.3f} 門(≥1/10) {"通" if ok else "落"}'
               f'・米 1850-1913 腕 {ua:.0f} 基線 {ub:.0f}・monlaw 一致 {sm}・nation 一致 {sn}')
    for tag, law, year, st, u in (('A', la, ya, sa, ua), ('B', lb, yb, sb, ub)):
        usz[tag] += (u <= 0)
        stepsTot[tag].update(st)
        for (q, n), v in law.items():
            dist[tag][v] += 1
            for lv in (1, 2):
                if v >= lv and (s, n, lv) not in firsts[tag]: firsts[tag][(s, n, lv)] = year[q]
print('\n'.join(out))
print(f'# 門：越境の移民の和が基線の 1/10 以上＝落ちた種 {fail}/{NS}')
print(f'# 米の受け入れ 1850-1913 が 0 の種：腕 {usz["A"]}/{NS}・基線 {usz["B"]}/{NS}（史実の桁の線 3,000〜300,000 千人）')
nm = {0: 'Open', 1: 'Selective', 2: 'Closed'}
for tag, name in (('A', '腕'), ('B', '基線')):
    tot = sum(dist[tag].values())
    print(f'# 移民の法の国×四半期（{name}）：' + '・'.join(f'{nm[k]} {dist[tag][k]}（{dist[tag][k] / tot:.4f}）' for k in sorted(dist[tag])))
    print(f'# lawstep の移民の法の段（{name}）：' + '・'.join(f'{k[0]}:w{k[1]} {v}' for k, v in sorted(stepsTot[tag].items()) if k[0] in ('up', 'down')))
nations = sorted({k[1] for t in ('A', 'B') for k in firsts[t]})
print('# 国ごとに Selective（1）と Closed（2）へ初めて進んだ年（種 1〜10・- は進まない）：腕／基線。差のある国だけ')
for n in nations:
    for lv in (1, 2):
        ra = [str(firsts['A'].get((s, n, lv), '-')) for s in range(SB, SB + NS)]
        rb = [str(firsts['B'].get((s, n, lv), '-')) for s in range(SB, SB + NS)]
        if ra != rb: print(f'{n} {lv} 腕 {" ".join(ra)}／基線 {" ".join(rb)}')
print('# 締めた段の数（lawstep の up）国ごと：腕／基線（差のある国）')
for n in sorted({k[1] for t in ('A', 'B') for k in stepsTot[t] if k[0] == 'upNation'}):
    a = stepsTot['A'][('upNation', n)]; b = stepsTot['B'][('upNation', n)]
    if a != b: print(f'{n} {a}／{b}')
