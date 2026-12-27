# (1650) c195vc 紙の台本（記録だけ・門ではない）：基線の生と腕の生を同じ台本で数えて並べる。合流が M と S11 にそのまま掛ける。
#   python -I -X utf8 paper_vc.py <基線の生 ins> <腕の生 ins> [種の起点=1] [種の数=10]
#   [R1] equipden_s（腕だけ・(1650) の計器）：戦時の国×四半期の行・同じ盤面の新÷旧（装備の充足・即応度）の中央値と 2 倍以上の割合
#        （追記 [19]：fillClampedFlag=1 の行の割合を出し、張り付いた行は新÷旧の中央値から外して別の数として出す）
#   [R2] 列強を属国にした講和＝m1645 と同じ数え方（scripts/instruments/c193vs/dep_decade.py の [E]＝講和の 3 か所で従属国がその四半期に列強）（追記 [19]）
#   [R3] dep_s：属国のリンクを作った件（kindCode 1）・うち宗主の交代（priorSuzerainOfDependent が空でない）・外した件（kindCode 3）を 10 年ごと
#   [R4] 清の兵K の最大と兵の人口比の最大（nation_s）・全ての国の兵の人口比の最大
#   [R5] 内戦の件数（wars_s の civilWarFlag=1）
# (2328) 印：m2326 から後の生（木 5fdb28119 以後）では使えない。equipden_s の列 consumedGotQty・equipFillOldShare・readinessOldShare の意味が〈寄与（必要の量まで）〉へ変わった（(2323) c363af）＝[R1] の旧÷新の比は m2321 までの生と直に比べられない。
import os, sys, collections, importlib.util
print('paper_vc.py：m2326 から後の生では使えない＝equipden_s の列の意味が変わった（(2323)・寄与は必要の量まで）。m2321 までの生だけに掛ける', file=sys.stderr)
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
_sp = importlib.util.spec_from_file_location('dep_decade', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c193vs', 'dep_decade.py'))
dd = importlib.util.module_from_spec(_sp); _sp.loader.exec_module(dd)
def peace_gp(d):
    # dep_decade.py の summary の [E] と同じ和（Vassalized・Protectorate・Taken の〈従属国が列強〉）・表の無い種は数えない
    res = dd.run(d, s0, ns); pg = collections.Counter()
    for r in res: pg.update(r[2])
    return sum(pg[x] for x in ('Vassalized', 'Protectorate', 'Taken')), len(res)
def war_med(d):
    # [W] 狙いの観測量：戦時（stock_s の atWarFlag=1・open と warm を除く）の国×行の装備の充足と即応度の中央値
    R, E, C = [], [], 0
    for s in range(s0, s0 + ns):
        for r in rd(os.path.join(d, 'stock_s%d.tsv' % s)) or []:
            if r['time'] in ('open', 'warm') or r['atWarFlag'] != '1': continue
            x, y = fl(r['militaryReadinessShare']), fl(r['capitalEquipFillShare'])
            if x == x: R.append(x)
            if y == y: E.append(y); C += y >= 0.999
    return len(E), med(E), med(R), C / max(1, len(E))
wb, wa = war_med(B), war_med(A)
print('[W] 戦時の行 基線 %d・腕 %d／装備の充足の中央値 基線 %.4g・腕 %.4g・腕÷基線 %.3g／即応度の中央値 基線 %.4g・腕 %.4g・腕÷基線 %.3g' % (
    wb[0], wa[0], wb[1], wa[1], wa[1] / wb[1] if wb[1] > 0 else float('nan'), wb[2], wa[2], wa[2] / wb[2] if wb[2] > 0 else float('nan')))
print('[W] 戦時の行で装備の充足が 0.999 以上の割合（記録）基線 %.4g・腕 %.4g' % (wb[3], wa[3]))
print('[W 判定] 狙いどおり働いた＝装備の充足の中央値 腕÷基線 ≥ 1.5（事前登録 [8]）：%s' % ('通る' if wb[1] > 0 and wa[1] / wb[1] >= 1.5 else '通らない'))
for nm, d in (('基線', B), ('腕', A)):
    rf, rr, big, nrow, miss = [], [], 0, 0, 0
    clamp, rfc = 0, []
    dec = {}; qmax = (0.0, 0.0); allshare = 0.0; civ = 0; seeds = 0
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
                if r['fillClampedFlag'] == '1':
                    clamp += 1
                    if fo > 0: rfc.append(fp / fo)
                    continue
                if fo > 0: rf.append(fp / fo); big += fp / fo >= 2
                if ro > 0: rr.append(rp / ro)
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
    else:
        print('  [R1] 戦時の行 %d・張り付き（fillClampedFlag=1）%d（%.3g）・張り付きの行の新÷旧の中央値 %.3g' % (nrow, clamp, clamp / max(1, nrow), med(rfc)))
        print('  [R1] 張り付きを除いた行：装備の充足 新÷旧の中央値 %.3g・2 倍以上 %d（%.3g）・即応度 新÷旧の中央値 %.3g' % (med(rf), big, big / max(1, len(rf)), med(rr)))
    G, gs = peace_gp(d)
    print('  [R2] 列強を属国にした講和（dep_decade.py の [E]）%d（表のある種 %d）' % (G, gs))
    print('  [R3] 10 年ごと（作った・うち宗主の交代・外した）：' + '・'.join('%d %d/%d/%d' % (y, *dec[y]) for y in sorted(dec)))
    print('  [R3] 計 作った %d・宗主の交代 %d・外した %d' % tuple(sum(dec[y][i] for y in dec) for i in range(3)))
    print('  [R4] 清の兵K の最大 %.4g・清の兵の人口比の最大 %.3g・全ての国（人口 1 万以上）の兵の人口比の最大 %.3g' % (qmax[0], qmax[1], allshare))
    print('  [R5] 内戦 %d 件' % civ)
