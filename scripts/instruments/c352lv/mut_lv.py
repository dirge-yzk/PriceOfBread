"""(2267) c352lv 突然変異の台本（事前登録 [4]）。c351lc/mut_lc.py と同じ作り。
使い方：python -I -X utf8 mut_lv.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭> [並べる数]
使い捨ての木（git archive の写し）の SimCore を 1 か所ずつ壊してビルドし、赤にするはずのクラスだけを回して、赤の件数を予言と照らす。終わったら写しを消す。"""
import os, re, shutil, subprocess, sys, queue, threading
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 2
P, L, I = 'PriceOfBread.SimCore/PolicyPreferences.cs', 'PriceOfBread.SimCore/Parliament.cs', 'PriceOfBread.SimCore/Instruments/Instruments.cs'
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
VO, LA, KE, IN = 'LawVoiceStreetWeightTests', 'LaborConcessionTests', 'RevoltIgnitionTests.法の経路', 'InstrumentsTests.軍事費の施行の一歩'
CONC = 'e.MassMilitancy(w) * w.Coef.LaborMilitancyConcession;'; OLDC = '4.0 * System.Math.Max(0, e.MassMilitancy(w) - w.Coef.RiotMilitancyThreshold);'
G = 'if (w.PendingFactionCrisis is not { CrisisDemands: { } demands }) return;'
RE = 'FactionSnapshot.ComputeDemands(w, {0}.Bloc, lawsOnly: true).ConvertAll(d => d.Increase ? (int)d.Axis + 1 : -((int)d.Axis + 1)).ToArray()'
MU = [   # 名・回すクラス・赤の件数（下と上）・置き換え（ファイル・元・先・元が在る数）
 ('mu0 対照（字を変えない）', [VO, LA, KE, IN], (0, 0), []),
 ('mu1 反対の力の街頭の重みを 1 へ', [VO], (3, 3), [(P, 'double sum = 0, street = StreetWeight(w);\n        for (int b = 0; b < BlocCount; b++)\n        {', 'double sum = 0, street = 1.0;\n        for (int b = 0; b < BlocCount; b++)\n        {', 1)]),
 ('mu2 譲歩を旧の 4×max(0,闘争度−0.5) へ', [LA], (5, 5), [(P, CONC, OLDC, 2)]),
 ('mu3 危機への答えを今の盤からの計算し直しへ', [KE], (1, 2), [(L, G, 'if (w.PendingFactionCrisis is not { } f0) return;\n        var demands = ' + RE.replace('{0}', 'f0') + ';', 1)]),
 ('mu4 計器の内訳の街頭の重みを外す', [IN], (1, 1), [(I, 'double street = PolicyPreferences.StreetWeight(w); st.MmOppTrad', 'double street = 1.0; st.MmOppTrad', 1)]),
 ('mu5 街頭の重みから政体の条件を外す', [VO], (2, 2), [(P, '=> w.ParliamentEnabled && HasLegislature(w.Polity) ? 1.0 - Pol', '=> w.ParliamentEnabled ? 1.0 - Pol', 1)]),
 ('mu6 記録が空の時だけ計算し直す', [KE], (1, 1), [(L, G, 'if (w.PendingFactionCrisis is not { } f0) return;\n        var demands = f0.CrisisDemands ?? ' + RE.replace('{0}', 'f0') + ';', 1)]),
]
OLDW = ([VO, LA, KE], (9, 10))
def rd(t, f): return open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def make(t, rev, dirs=DIRS, clean=True):
    if clean and os.path.isdir(t): shutil.rmtree(t)
    os.makedirs(t, exist_ok=True); subprocess.run(['git', '-C', TREE, 'archive', '-o', t + '.tar', rev, *dirs], check=True); shutil.unpack_archive(t + '.tar', t); os.remove(t + '.tar')
def run(t, cls):
    p = subprocess.run(['dotnet', 'test', f'{t}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', '|'.join('FullyQualifiedName~' + c for c in cls)], capture_output=True, cwd=t)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, cls, want, red, tail):
    m = re.search(r'-失敗:\s*(\d+)', tail); ok = m is not None and want[0] <= int(m[1]) <= want[1] and len(red) == int(m[1])
    RES[name] = (f"{name}\t{' '.join(cls)}\t{want[0]}〜{want[1]}\t{len(red)}\t{'はい' if ok else '★いいえ'}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU: q.put(m)
def work(k):
    t = f'{HEAD}{k}'; make(t, 'HEAD')
    while True:
        try: name, cls, want, subs = q.get_nowait()
        except queue.Empty: break
        keep = {f: rd(t, f) for f in (P, L, I)}
        try:
            for f, a, b, n in subs:
                s = rd(t, f).decode('utf-8'); assert s.count(a) == n and a != b, (name, s.count(a)); wr(t, f, s.replace(a, b).encode('utf-8'))
            note(name, cls, want, *run(t, cls))
        except AssertionError as e: note(name, cls, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for f in keep: wr(t, f, keep[f])
    shutil.rmtree(t, ignore_errors=True)
def old():
    t = f'{HEAD}_old'; make(t, 'HEAD'); shutil.rmtree(f'{t}/PriceOfBread.SimCore'); shutil.rmtree(f'{t}/PriceOfBread.Display'); make(t, OLD, ['PriceOfBread.SimCore', 'PriceOfBread.Display'], False)
    note('muold 着手前の SimCore と画面（何もしない実装）', *OLDW, *run(t, OLDW[0])); shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write(f"木 {subprocess.run(['git', '-C', TREE, 'rev-parse', '--short', 'HEAD'], capture_output=True, text=True).stdout.strip()}・着手前 {OLD}\n")
    f.write('突然変異\t回した試験\t予言の件数\t見た件数\t予言どおりか\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
