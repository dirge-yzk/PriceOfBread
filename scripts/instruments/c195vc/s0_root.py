# (1650) c195vc §0：列強を属国にした講和 G と屈服の反転（兵の頭数で読むと屈服しない件）の敗者について、
#   即応度の落ちを (r1) 装備した兵の絶対数の落ち・(r2) 兵の暮らしの充足の落ち・(r3) 兵の人口比 に分けて数える（読むだけ・エンジンを呼ばない）。
#   python -I -X utf8 s0_root.py <基線の生 base_ins> <peaceva_s の生> [種の起点=1] [種の数=5] [SPM=69.25] [比=3] [床=0.05] [窓 k=2]
#   q＝month//3（通しの月）・参照＝q−4。窓＝兵K(q) ≥ k×兵K(q−4)（va の flip_window.py と同じ定義・月の読みだけ直した）。
#   装備の新の読み（分母を平時の必要へ）は armsfill_s の 9 国だけ計算できる：warMult＝ammoWant÷ammoTarget（弾薬は摩耗 1＝目標＝平時の必要）。
#   耐久品の寄与は want×held÷target＝新は ÷warMult・消耗品は got のまま。other の財は耐久か消耗かが表に無い＝両端を出す。
#   ★ (2347) より前の生だけに使う（rifleAffordShare を基本段の 1 つの割りとして読む。(2347) から財ごとに違う数）。
import os, sys, math
sys.stdout.reconfigure(newline='\n')   # 出力を LF に（Windows の文字モードの CRLF を避ける）
a = sys.argv[1:] + [None] * 8
bi, pv = a[0], a[1]; s0 = int(a[2] or 1); ns = int(a[3] or 5); spm = float(a[4] or 69.25); R = float(a[5] or 3); FL = float(a[6] or 0.05); K = float(a[7] or 2)
def rd(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
def fl(x):
    try: return float(x)
    except: return float('nan')
def ln(x): return math.log(x) if x > 0 else float('nan')
def med(v):
    v = sorted(x for x in v if x == x)
    return v[len(v) // 2] if v else float('nan')
def near(ST, L, q):
    for k in range(q, q - 4, -1):
        if (L, 'q%d' % k) in ST: return ST[(L, 'q%d' % k)]
    return None
ev = []
for s in range(s0, s0 + ns):
    p = os.path.join(pv, 'peaceva_s%d.tsv' % s)
    if not os.path.exists(p): print('種 %d：peaceva が無い' % s); continue
    ST = {(r['nation'], r['time']): r for r in rd(os.path.join(bi, 'stock_s%d.tsv' % s))}
    NA = {(r['nation'], int(r['quarter'])): r for r in rd(os.path.join(bi, 'nation_s%d.tsv' % s))}
    AF = {(r['nation'], r['quarter']): r for r in rd(os.path.join(bi, 'armsfill_s%d.tsv' % s))}
    for r in rd(p):
        sk = fl(r['loseSoldK'])
        if sk != sk: continue
        newok = fl(r['force']) >= R * max(FL, sk / spm)
        if r['path'] == 'subjugate' and r['submit'] == '1' and not newok: kind = 'F'
        elif r['path'] == 'peace' and r['vassalMade'] == '1' and r['loseGreat'] == '1': kind = 'G'
        else: continue
        L = r['loser']; q = int(r['month']) // 3
        a_, b_ = near(ST, L, q), near(ST, L, q - 4)   # stock_s は年に 1 行の国がある＝q 以前で 3 四半期以内の最後の行
        e = dict(s=s, kind=kind, year=r['year'], L=L, q=q)
        if a_ is None or b_ is None: e['miss'] = 1; ev.append(e); continue
        nq, npv = NA.get((L, q)), NA.get((L, q - 4))
        Sq, Sp = (fl(nq['soldierK']), fl(npv['soldierK'])) if nq and npv else (fl(a_['soldierK']), fl(b_['soldierK']))   # 兵K は nation_s（四半期ごと）
        Rq, Rp = fl(a_['militaryReadinessShare']), fl(b_['militaryReadinessShare'])
        Eq, Ep = fl(a_['capitalEquipFillShare']), fl(b_['capitalEquipFillShare'])
        Wq = Rq / Eq if Eq > 0 else float('nan'); Wp = Rp / Ep if Ep > 0 else float('nan')
        na = NA.get((L, q), {})
        e.update(Sq=Sq, Sp=Sp, Rq=Rq, Eq=Eq, Wq=Wq, share=fl(a_['soldierToPopulationShare']), war='1' if fl(na.get('atWarMonths', 'nan')) > 0 or fl(NA.get((L, q - 1), {}).get('atWarMonths', 'nan')) > 0 else '0', mob=na.get('mobilizedFlag', '?'), readyPv=fl(r['loseReady']),
                 win=Sq >= K * Sp, x1=-ln(Sq * Eq / (Sp * Ep)) if Sp * Ep > 0 else float('nan'), x2=-ln(Wq / Wp) if Wp > 0 and Wq > 0 else float('nan'))
        f = AF.get((L, 'q%d' % q))
        if f:
            wm = fl(f['ammoWantQty']) / fl(f['ammoArmoryTargetQty']) if fl(f['ammoArmoryTargetQty']) > 0 else float('nan')
            dur = sum(fl(f[g + 'FillContribShare']) * fl(f[g + 'WantQty']) for g in ('rifle', 'artillery'))
            con = sum(fl(f[g + 'GotQty']) for g in ('ammo', 'horse'))
            ow, oc = fl(f['otherWantQty']), fl(f['otherFillContribQty']); wt = fl(f['wantQtyTotal'])
            if wm == wm and wm > 0 and wt > 0:
                lo = min(1.0, ((dur + oc) / wm + con) / (wt / wm)); hi = min(1.0, (dur / wm + con + oc) / (wt / wm))
                e.update(wm=wm, Enew_lo=lo, Enew_hi=hi, afford=fl(f['rifleAffordShare']),
                         heldRatio=fl(f['rifleArmoryHeldQty']) / fl(f['rifleArmoryTargetQty']) if fl(f['rifleArmoryTargetQty']) > 0 else float('nan'))
        ev.append(e)
def root(e):
    x1, x2 = e.get('x1', float('nan')), e.get('x2', float('nan'))
    x1 = x1 if x1 == x1 else -9; x2 = x2 if x2 == x2 else -9
    if max(x1, x2) < math.log(2): return '無'
    return 'r1' if x1 >= x2 else 'r2'
print('[0] 基線の生 %s・peaceva %s・種 %d〜%d・SPM %.4g・比 %.3g・床 %.3g・窓 k %.3g' % (bi, pv, s0, s0 + ns - 1, spm, R, FL, K))
print('[定義] x1＝−ln(兵K×装備の充足 の q÷q−4)＝装備した兵の絶対数の落ち・x2＝−ln(兵の暮らしの充足 の q÷q−4)・主＝大きい方（どちらも ln2 未満なら〈無〉）')
print('[行] 種 種類 年 敗者 q 窓 戦時 総動員 兵K(q−4→q) 兵の人口比 装備の充足 暮らし 即応度 x1 x2 主 | warMult 新の装備(下〜上) afford 耐久の持ち分')
for e in ev:
    if e.get('miss'): print('  %d %s %s %s q%d 表に無い' % (e['s'], e['kind'], e['year'], e['L'], e['q'])); continue
    if e['kind'] != 'G' and e['win']: pass
    tail = ' | %.3g %.3g〜%.3g %.3g %.3g' % (e['wm'], e['Enew_lo'], e['Enew_hi'], e['afford'], e['heldRatio']) if 'wm' in e else ''
    if e['kind'] == 'G' or not e['win']:
        print('  %d %s %s %s q%d %s %s %s %.4g→%.4g %.3g %.3g %.3g %.3g %.2f %.2f %s%s' % (e['s'], e['kind'], e['year'], e['L'], e['q'], '窓' if e['win'] else '外', e['war'], e['mob'], e['Sp'], e['Sq'], e['share'], e['Eq'], e['Wq'], e['Rq'], e['x1'], e['x2'], root(e), tail))
for kind, sel, nm in (('G', lambda e: True, 'G 全件'), ('G', lambda e: e['win'], 'G 窓'), ('G', lambda e: not e['win'], 'G 窓の外'), ('F', lambda e: e['win'], '反転 窓'), ('F', lambda e: not e['win'], '反転 窓の外')):
    E = [e for e in ev if e['kind'] == kind and not e.get('miss') and sel(e)]
    c = {}
    for e in E: c[root(e)] = c.get(root(e), 0) + 1
    war = sum(1 for e in E if e['war'] == '1'); lowE = sum(1 for e in E if e['Eq'] == e['Eq'] and e['Wq'] == e['Wq'] and e['Eq'] < e['Wq'])
    print('[%s] %d 件・主 r1 %d・r2 %d・無 %d・戦時 %d・平時 %d・水準で装備の充足＜暮らしの充足 %d・兵の人口比の中央値 %.3g・>0.05 %d・即応度の中央値 %.3g・装備の充足の中央値 %.3g・暮らしの中央値 %.3g・armsfill の国 %d' % (
        nm, len(E), c.get('r1', 0), c.get('r2', 0), c.get('無', 0), war, len(E) - war, lowE, med([e['share'] for e in E]), sum(1 for e in E if e['share'] > 0.05),
        med([e['Rq'] for e in E]), med([e['Eq'] for e in E]), med([e['Wq'] for e in E]), sum(1 for e in E if 'wm' in e)))
print('[表に無い] %d 件' % sum(1 for e in ev if e.get('miss')))
