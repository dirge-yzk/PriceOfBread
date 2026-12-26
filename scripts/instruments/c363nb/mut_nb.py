# (2322) c363nb の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、NewMapCarryOverTests と社会保障の譲歩の 2 本を回す（事前登録 [4] の表・追記 1）
# python -I -X utf8 mut_nb.py <使い捨ての写し> <線の木（頭を名乗る用）> <出力> [番号…]
import subprocess, sys, re
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]; S = T + '/PriceOfBread.SimCore/'
W, N, P = 'World.cs', 'MultiNationSim.cs', 'Politics.cs'
PR = 'PriceLevel = parent.PriceLevel; '; CO = 'CostPriceLevel = parent.CostPriceLevel;'
CALL = '        nw.InheritPrices(pw, moneyCycle);\n'; LOOP = 'FoundNation(Nations[i], [r], null, moneyCycle);'
TR = '_moTrend = ratio / cyclePosition; '; OR = '_moTrend = ratio / cyclePosition; _prevTradeFlow = CumulativeTradeFlow;'
SS = 'StepEnumAxis((int)w.SocialSecurityLaw, Government.SocialSecurityMaxLevel, v => { w.SocialSecurityLaw = (SocialSecurityLaw)v; p.SocialSecurityLaw = w.SocialSecurityLaw; w.SocialSecurity = p.SocialSecurityTarget = v / (double)Government.SocialSecurityMaxLevel; })'
SET = 'w.SocialSecurityLaw = (SocialSecurityLaw)v; p.SocialSecurityLaw = w.SocialSecurityLaw; w.SocialSecurity = p.SocialSecurityTarget = v / (double)Government.SocialSecurityMaxLevel;'
M = [('m0 対照（字を変えない）', '無し', []),
('m1 物価を写さない', 'G1・G2・G2b・G2c・G3b・T4', [(W, '        ' + PR + CO, '        ' + CO)]),
('m2 自己費用の物価を写さない', 'G1・G2', [(W, PR + CO, PR.strip())]),
('m3 趨勢を置かない', 'G2・G2b・G2c', [(W, OR, '_prevTradeFlow = CumulativeTradeFlow;')]),
('m4 親の趨勢をそのまま写す（形 A）', 'G2・G2b・G2c', [(W, TR, '_moTrend = parent._moTrend; ')]),
('m5 貿易の起点を置かない', 'G2b', [(W, OR, '_moTrend = ratio / cyclePosition;')]),
('m6 移った州の物価を 1 に戻す', 'G1・T4', [(N, 'rr.Discovered = nw.Discovered; rr.PriceLevel = nw.PriceLevel;', 'rr.Discovered = nw.Discovered; rr.PriceLevel = 1.0;')]),
('m7 循環の位置を州が離れた後の親から取る', 'G2・G2b・G2c', [(N, CALL, '        nw.InheritPrices(pw, pw.MoneyCyclePosition());\n')]),
('m8 産出 0 の守りを外す', 'G3b', [(W, 'if (!(cyclePosition > 0) || !(gdp > new RealGdpPerMonth(1e-9)) || !(ratio > 0)) return;', 'if (!(cyclePosition > 0) || !(ratio > 0)) return;')]),
('m9 関数を呼ばない（①の着手前）', 'G1・G2・G2b・G2c・G3b・T4', [(N, CALL, '')]),
('m10 社会保障を 0.15 刻みへ戻す（②の着手前）', 'G5/6・G7', [(P, SS, 'Slide(w.SocialSecurity, v => { w.SocialSecurity = v; p.SocialSecurityTarget = v; })')]),
('m11 目標だけ動かす', 'G5/6・G7', [(P, SET, 'p.SocialSecurityTarget = v / (double)Government.SocialSecurityMaxLevel;')]),
('m12 法の段だけ動かす', 'G5/6・G7', [(P, SET, 'w.SocialSecurityLaw = (SocialSecurityLaw)v; p.SocialSecurityLaw = w.SocialSecurityLaw;')]),
('m13 前提の門を読まない', 'G5/6・G7', [(P, 'if (inc) while (v > cur && !Government.LawPrereq(w, a, v, c).Ok) v--;', '')]),
('m14 循環の位置を国ごとに取り直す（前半の形）', 'G2c', [(N, LOOP, 'FoundNation(Nations[i], [r], null, pw.MoneyCyclePosition());')]),
('m15 移った州の物価を書かない', 'T4', [(N, 'rr.Discovered = nw.Discovered; rr.PriceLevel = nw.PriceLevel;', 'rr.Discovered = nw.Discovered;')])]
GATE = {'G1_': 'G1', 'G2_': 'G2', 'G2b_': 'G2b', 'G2c_': 'G2c', 'G3_': 'G3', 'G3b_': 'G3b', 'G4_': 'G4', '勢力への譲歩は': 'G5/6', 'G7_': 'G7', 'T4_': 'T4'}
FILT = 'FullyQualifiedName~NewMapCarryOverTests|FullyQualifiedName~T4_分離の建国で移った州の物価は新しい国の物価|FullyQualifiedName~勢力への譲歩は社会保障を段で動かし|FullyQualifiedName~G7_前提の足りない社会保障の譲歩'
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・試験 NewMapCarryOverTests と社会保障の譲歩の 2 本（G5/6・G7）と州の物価の写しの T4'); w('突然変異\t予言の門\t見た門\t判定\t赤の数\t赤の試験\t件数の行')
for n, exp, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(S + f, 'rb').read() for f, _, _ in ed}
    try:
        for f, o, r in ed:
            x = open(S + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, x.count(o)); open(S + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', FILT], capture_output=True)
        L = r.stdout.decode('utf-8', 'replace').splitlines()
        red = [re.sub(r' \[[^\]]*\]$', '', l.strip()[len('失敗 '):]).replace('PriceOfBread.Tests.', '') for l in L if re.match(r'\s+失敗 ', l)]
        err = [l for l in L if ' error ' in l][:2]; tot = [l.strip() for l in L if re.search(r'^(テストの合計数|\s+(合格|失敗|成功|スキップ):)', l)]
        seen = '・'.join(sorted({next((g for k, g in GATE.items() if x.split('.', 1)[-1].startswith(k)), '表に無い') for x in red})) or '無し'
        ok = 'ビルドか走りの誤り' if err or not tot else ('対照は緑' if not red else '★対照が赤') if not ed else '★緑' if not red else '赤・予言どおり' if seen == '・'.join(sorted(exp.split('・'))) else '赤・★門が予言と違う'
        w(f'{n}\t{exp}\t{seen}\t{ok}\t{len(red)}\t{"｜".join(red) or "無し"}{" " + err[0] if err else ""}\t' + ' '.join(tot))
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i + 1:i + 4])[:200])
    finally:
        for f, b in keep.items(): open(S + f, 'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
