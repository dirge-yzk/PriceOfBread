# (1646) c194va 後半：反証の高 (1)＝紙の反転（旧で屈服・兵の頭数の新で屈服しない／旧で属国・新で属国にしない）を
#   〈総動員の窓＝その件の 4 四半期前より兵が k 倍以上〉とそれ以外に分ける（読むだけ）。
#   python -I -X utf8 flip_window.py <peaceva_s の生> <nation_s の生> [種の起点=1] [種の数=5] [k=2] [SPM=69.25] [比=3] [床=0.05]
import os, sys, statistics as st
pv, nd = sys.argv[1], sys.argv[2]
a = sys.argv[3:] + [None] * 8
s0 = int(a[0] or 1); ns = int(a[1] or 5); K = float(a[2] or 2); spm = float(a[3] or 69.25); R = float(a[4] or 3); FL = float(a[5] or 0.05)
def rd(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
def fl(x):
    try: return float(x)
    except: return float('nan')
out = {}
rows = []
for s in range(s0, s0 + ns):
    p = os.path.join(pv, 'peaceva_s%d.tsv' % s)
    if not os.path.exists(p): continue
    N = {}
    for r in rd(os.path.join(nd, 'nation_s%d.tsv' % s)):
        N[(r['nation'], int(r['quarter']))] = fl(r['soldierK'])   # quarter＝1783 年 1 月からの通し番号
    for r in rd(p):
        sk = fl(r['loseSoldK'])
        if sk != sk: continue   # 抽象標的
        newline = R * max(FL, sk / spm); force = fl(r['force'])
        if r['path'] == 'subjugate':
            old = r['submit'] == '1'
        elif r['path'] == 'peace' and r['vEntered'] == '1':
            old = r['vAcc'] == '1'
        else: continue
        new = force >= newline
        if not (old and not new): continue
        y = int(r['year']); q = (y - 1783) * 4 + (int(r['month']) - 1) // 3
        now = N.get((r['loser'], q)); prev = N.get((r['loser'], q - 4))
        if now is None or prev is None: kind = '表に無い'
        elif prev > 0 and now >= K * prev: kind = '窓'
        else: kind = '窓の外'
        rows.append((s, r['path'], y, r['loser'], r['loseGreat'], sk, fl(r['loseReady']), kind, (now / prev) if (now and prev) else float('nan')))
print('[0] 反転の件 %d（k=%.3g・SPM %.4g・比 %.3g・床 %.3g）' % (len(rows), K, spm, R, FL))
for path in ('subjugate', 'peace'):
    for kind in ('窓', '窓の外', '表に無い'):
        R_ = [x for x in rows if x[1] == path and x[7] == kind]
        if not R_: print('%s\t%s\t0' % (path, kind)); continue
        ys = sorted(x[2] for x in R_); rd_ = sorted(x[6] for x in R_); sk_ = sorted(x[5] for x in R_)
        print('%s\t%s\t%d\t年の中央値 %d（%d〜%d）\t兵K の中央値 %.4g\t即応度の中央値 %.3g\t列強 %d' % (path, kind, len(R_), st.median(ys), ys[0], ys[-1], st.median(sk_), st.median(rd_), sum(1 for x in R_ if x[4] == '1')))
print('---- 件ごと（種・道・年・敗者・列強・兵K・即応度・区分・兵の 4 四半期の比）')
for x in rows: print('%d\t%s\t%d\t%s\t%s\t%.4g\t%.3g\t%s\t%.3g' % x)
