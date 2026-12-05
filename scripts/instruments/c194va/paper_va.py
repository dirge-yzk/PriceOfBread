# (1646) c194va 紙の台本：peaceva_s（旗 VassalAcceptByForce 1・新しい旗 0 の盤面の生）の各行に、屈服線が読む敗者の力を
#   〈兵の頭数の量＝兵K÷SoldiersPerMilitary〉に替えた時の受け入れを当て、旧（Military）と並べて数える（読むだけ・エンジンを呼ばない）。
#   python -I -X utf8 paper_va.py <生のフォルダ> [種の起点=1] [種の数=5] [SoldiersPerMilitary=69.25] [ColonizeSubmitRatio=3] [床=0.05]
#   勝者の届く力（force 列）は旧と同じ＝変えるのは屈服線だけ。宗主の交代は取られた国の兵の列が無い＝予言しない（記録）。
#   抽象標的（兵K が NaN）は旧のまま（Military を読む）。
import os, sys, math
d = sys.argv[1]; s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1; ns = int(sys.argv[3]) if len(sys.argv) > 3 else 5
spm = float(sys.argv[4]) if len(sys.argv) > 4 else 69.25; ratio = float(sys.argv[5]) if len(sys.argv) > 5 else 3.0; floor = float(sys.argv[6]) if len(sys.argv) > 6 else 0.05
def rd(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
def fl(x):
    try: return float(x)
    except: return float('nan')
def new_line(r):
    k = fl(r['loseSoldK'])
    strength = fl(r['loseMil']) if math.isnan(k) else k / spm
    return ratio * max(floor, strength)
cnt = {}
def add(key, v=1): cnt[key] = cnt.get(key, 0) + v
flips = []
for s in range(s0, s0 + ns):
    p = os.path.join(d, 'peaceva_s%d.tsv' % s)
    if not os.path.exists(p): print('種 %d：表が無い' % s); continue
    for r in rd(p):
        force = fl(r['force']); old_ok = force >= fl(r['line']); new_ok = force >= new_line(r)
        great = r['loseGreat'] == '1'
        if r['path'] == 'subjugate':
            add('屈服の行'); add('屈服 旧で屈服', old_ok and r['submit'] == '1'); add('屈服 新で屈服', new_ok)
            add('屈服 旧の計器の列と式の一致', (r['submit'] == '1') == old_ok)
            if r['submit'] == '1' and not new_ok: flips.append((s, r['year'], 'subjugate', r['winner'], r['loser']))
            continue
        if r['vEntered'] != '1': continue
        add('講和 属国化の席'); add('講和 席 旧の受け入れ', r['vAcc'] == '1'); add('講和 席 新の受け入れ', new_ok)
        add('講和 席 旧の計器の式とエンジンの vAcc の一致', (r['vAcc'] == '1') == old_ok)
        if great: add('講和 席 列強の敗者'); add('講和 席 列強 旧で属国', r['vassalMade'] == '1'); add('講和 席 列強 新で受け入れ', new_ok)
        if r['vassalMade'] == '1' and not new_ok: flips.append((s, r['year'], 'peace', r['winner'], r['loser']))
print('[0] 生 %s・種 %d〜%d・SoldiersPerMilitary %.4g・比 %.3g・床 %.3g' % (d, s0, s0 + ns - 1, spm, ratio, floor))
for k in sorted(cnt): print('%s\t%d' % (k, int(cnt[k])))
print('[旧で属国・新で受け入れない] %d 件' % len(flips))
for f in flips[:40]: print('  %d\t%s\t%s\t%s→%s' % f)
