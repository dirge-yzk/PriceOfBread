# (1650) c195vc 紙の台本（記録だけ・門ではない）：基線の生と腕の生を同じ台本で数えて並べる。合流が M と S11 にそのまま掛ける。
#   python -I -X utf8 paper_vc.py <基線の生 ins> <腕の生 ins> [種の起点=1] [種の数=10]
#   [R1] equipden_s（腕だけ・(1650) の計器）：戦時の国×四半期の行・同じ盤面の新÷旧（装備の充足・即応度）の中央値と 2 倍以上の割合
#   [R2] 列強を属国にした講和（peaceva_s が在る時：path=peace・vassalMade=1・loseGreat=1）
#   [R3] dep_s：属国のリンクを作った件（kindCode 1）・うち宗主の交代（priorSuzerainOfDependent が空でない）・外した件（kindCode 3）を 10 年ごと
#   [R4] 清の兵K の最大と兵の人口比の最大（nation_s）・全ての国の兵の人口比の最大
#   [R5] 内戦の件数（wars_s の civilWarFlag=1）
import os, sys
sys.stdout.reconfigure(newline='\n')   # 出力を LF に（Windows の文字モードの CRLF を避ける）
a = sys.argv[1:] + [None] * 4
B, A = a[0], a[1]; s0 = int(a[2] or 1); ns = int(a[3] or 10)
def rd(p):
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
def fl(x):
    try: return float(x)
    except: return float('nan')
def med(v):
    v = sorted(x for x in v if x == x)
    return v[len(v) // 2] if v else float('nan')
print('[0] 基線 %s・腕 %s・種 %d〜%d' % (B, A, s0, s0 + ns - 1))
def war_med(d):
    # [W] 狙いの観測量：戦時（stock_s の atWarFlag=1・open と warm を除く）の国×行の装備の充足と即応度の中央値
    R, E = [], []
    for s in range(s0, s0 + ns):
        for r in rd(os.path.join(d, 'stock_s%d.tsv' % s)) or []:
            if r['time'] in ('open', 'warm') or r['atWarFlag'] != '1': continue
            x, y = fl(r['militaryReadinessShare']), fl(r['capitalEquipFillShare'])
            if x == x: R.append(x)
            if y == y: E.append(y)
    return len(E), med(E), med(R)
wb, wa = war_med(B), war_med(A)
print('[W] 戦時の行 基線 %d・腕 %d／装備の充足の中央値 基線 %.4g・腕 %.4g・腕÷基線 %.3g／即応度の中央値 基線 %.4g・腕 %.4g・腕÷基線 %.3g' % (
    wb[0], wa[0], wb[1], wa[1], wa[1] / wb[1] if wb[1] > 0 else float('nan'), wb[2], wa[2], wa[2] / wb[2] if wb[2] > 0 else float('nan')))
print('[W 判定] 狙いどおり働いた＝装備の充足の中央値 腕÷基線 ≥ 1.5（事前登録 [8]）：%s' % ('通る' if wb[1] > 0 and wa[1] / wb[1] >= 1.5 else '通らない'))
for nm, d in (('基線', B), ('腕', A)):
    rf, rr, big, nrow, miss = [], [], 0, 0, 0
    G = 0; gmiss = 0; dec = {}; qmax = (0.0, 0.0); allshare = 0.0; civ = 0; seeds = 0
    for s in range(s0, s0 + ns):
        nat = rd(os.path.join(d, 'nation_s%d.tsv' % s))
        if nat is None: continue
        seeds += 1
        for r in nat:
            sk, tp = fl(r['soldierK']), fl(r['totalPopulationK'])
            sh = sk / tp if tp > 0 else float('nan')
            if sh == sh and tp >= 10: allshare = max(allshare, sh)
            if r['nation'] == '清': qmax = (max(qmax[0], sk if sk == sk else 0), max(qmax[1], sh if sh == sh else 0))
        ed = rd(os.path.join(d, 'equipden_s%d.tsv' % s))
        if ed is None: miss += 1
        else:
            for r in ed:
                fo, fp, ro, rp = fl(r['equipFillOldShare']), fl(r['equipFillPeaceShare']), fl(r['readinessOldShare']), fl(r['readinessPeaceShare'])
                nrow += 1
                if fo > 0: rf.append(fp / fo); big += fp / fo >= 2
                if ro > 0: rr.append(rp / ro)
        pv = rd(os.path.join(d, 'peaceva_s%d.tsv' % s))
        if pv is None: gmiss += 1
        else: G += sum(1 for r in pv if r['path'] == 'peace' and r['vassalMade'] == '1' and r['loseGreat'] == '1')
        dp = rd(os.path.join(d, 'dep_s%d.tsv' % s)) or []
        for r in dp:
            y = int(fl(r['year'])) // 10 * 10; k = r['kindCode']
            c = dec.setdefault(y, [0, 0, 0])
            if k == '1': c[0] += 1; c[1] += r['priorSuzerainOfDependent'] not in ('', '-', 'nan')
            elif k == '3': c[2] += 1
        wr = rd(os.path.join(d, 'wars_s%d.tsv' % s)) or []
        civ += sum(1 for r in wr if r.get('civilWarFlag') == '1')
    print('[%s] 種 %d 本' % (nm, seeds))
    if miss == seeds: print('  [R1] equipden_s が無い')
    else: print('  [R1] 戦時の行 %d・装備の充足 新÷旧の中央値 %.3g・2 倍以上 %d（%.3g）・即応度 新÷旧の中央値 %.3g' % (nrow, med(rf), big, big / max(1, len(rf)), med(rr)))
    print('  [R2] 列強を属国にした講和 %s' % ('peaceva_s が無い' if gmiss == seeds else '%d（表のある種 %d）' % (G, seeds - gmiss)))
    print('  [R3] 10 年ごと（作った・うち宗主の交代・外した）：' + '・'.join('%d %d/%d/%d' % (y, *dec[y]) for y in sorted(dec)))
    print('  [R3] 計 作った %d・宗主の交代 %d・外した %d' % tuple(sum(dec[y][i] for y in dec) for i in range(3)))
    print('  [R4] 清の兵K の最大 %.4g・清の兵の人口比の最大 %.3g・全ての国（人口 1 万以上）の兵の人口比の最大 %.3g' % (qmax[0], qmax[1], allshare))
    print('  [R5] 内戦 %d 件' % civ)
