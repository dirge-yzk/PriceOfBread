"""(2258) c350bb 突然変異の台本（事前登録 [5]）。c349na/mut_na.py と同じ作り。
使い方：python -I -X utf8 mut_bb.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭（例 D:/PoB_work/wt_c350bb_mut）> [並べる数]
使い捨ての木（git archive の写し）の SimCore を 1 か所ずつ壊してビルドし、HouseholdBuyBaseTests と InstrumentsPriceelasTests の盤 1 を回して、赤になった門を予言と照らす。
着手前の木（SimCore は着手前のまま）には試験だけを置く＝何もしない実装。終わったら写しを消す。"""
import os, re, shutil, subprocess, sys, queue, threading
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 3
E, I = 'PriceOfBread.SimCore/EconomyStep.cs', 'PriceOfBread.SimCore/Instruments/InstrumentsPriceelas.cs'
TESTS = ['PriceOfBread.Tests/HouseholdBuyBaseTests.cs', 'PriceOfBread.Tests/InstrumentsPriceelasTests.cs']
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
EDU = 'Math.Min(f, g.Id == Catalog.EducationId ? 1.0 : '
MU = [
 ('m0 対照（字を変えない）', [], None),
 ('m1 層ごとに必要まで数えるのをやめる', ['G3'], (E, 'soapMet += Math.Min(p.GoodNeed, p.GoodDemand * ration[gi]);', 'soapMet += p.GoodDemand * ration[gi];')),
 ('m2 必要の無い月の守りを外す', ['G5'], (E, 'if (!needless) foreach (var p in region.Pops) { soapNeed', 'foreach (var p in region.Pops) { soapNeed')),
 ('m3 棚の足りなさを読まない', ['G4'], (E, 'Math.Min(p.GoodNeed, p.GoodDemand * ration[gi]); }', 'Math.Min(p.GoodNeed, p.GoodDemand); }')),
 ('m4 注文に対する率へ戻す', ['G1', 'G2', 'G3', 'G5'], (E, 'region.SoapFill = soapNeed > 0 ? soapMet / soapNeed : 0;', 'region.SoapFill = coreDemand > 1e-12 ? ration[gi] : 0;')),
 ('m5 教育の留めを 1.4 へ戻す（エンジン）', ['G6', 'G7'], (E, EDU, 'Math.Min(f, ')),
 ('m6 取り置きだけ旧の留め', ['G7'], (E, 'pf = NonFoodPriceFactor(g, bp, LuxuryResidual.IsResidualGood(g, isService[h]), coef);', 'pf = Math.Min(DetMath.Pow(g.RefPrice / bp, g.Elasticity), coef.PriceFactorMax);')),
 ('m7 教育は値段を読まない', ['G6'], (E, 'return residual ? f : ' + EDU, 'if (g.Id == Catalog.EducationId) f = 1.0;\n        return residual ? f : ' + EDU)),
 ('m8 計器の教育の留めを 1.4 へ戻す', ['G9'], (I, 'elasMax = g == Catalog.EducationId ? 1.0 : ', 'elasMax = ')),
 ('m9 教育の 1 を全ての財へ広げる', ['G3', 'G8'], (E, EDU, 'Math.Min(f, g.Id >= 0 ? 1.0 : ')),
]
WOLD = ['G1', 'G2', 'G3', 'G5', 'G6', 'G7', 'G9']
GATE = [('予算で必要の1割', 'G1'), ('値段が高くて', 'G2'), ('富む層', 'G3'), ('棚が足りない', 'G4'), ('家計の必要が0', 'G5'), ('授業の注文', 'G6'), ('授業の取り置き', 'G7'), ('ほかの財の因子', 'G8'), ('盤1_', 'G9')]
def rd(t, f): return open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def make(t, rev):
    if os.path.isdir(t): shutil.rmtree(t)
    os.makedirs(t); subprocess.run(['git', '-C', TREE, 'archive', '-o', t + '.tar', rev, *DIRS], check=True); shutil.unpack_archive(t + '.tar', t); os.remove(t + '.tar')
def run(tree):
    p = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter',
                        'FullyQualifiedName~HouseholdBuyBaseTests|FullyQualifiedName~InstrumentsPriceelasTests.盤1_'], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.\w+\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*(?:\n[^\n]*){0,2})', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, want, red, tail):
    got = sorted({next((g for h, g in GATE if k.startswith(h)), k) for k in red}); ok = got == sorted(want) and '件数の行が無い' not in tail and 'ビルド' not in tail
    RES[name] = (f"{name}\t{' '.join(want) or '無し'}\t{' '.join(got) or '無し'}\t{'はい' if ok else '★いいえ'}\t{len(red)}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU: q.put(m)
def work(k):
    t = f'{HEAD}{k}'; make(t, 'HEAD')
    while True:
        try: name, want, sub = q.get_nowait()
        except queue.Empty: break
        keep = rd(t, sub[0]) if sub else None
        try:
            if sub:
                s = keep.decode('utf-8'); assert s.count(sub[1]) == 1, (name, s.count(sub[1])); wr(t, sub[0], s.replace(sub[1], sub[2]).encode('utf-8'))
            note(name, want, *run(t))
        except AssertionError as e: note(name, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            if keep: wr(t, sub[0], keep)
    shutil.rmtree(t, ignore_errors=True)
def old():
    t = f'{HEAD}_old'; make(t, OLD)
    for f in TESTS: wr(t, f, rd(TREE, f))
    note('mold 着手前の SimCore（何もしない実装）', WOLD, *run(t)); shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('mold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t見た赤の門\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
