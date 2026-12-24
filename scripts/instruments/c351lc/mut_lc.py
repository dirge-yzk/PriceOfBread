"""(2263) c351lc 突然変異の台本（事前登録 [4] と追記 1）。c350bb/mut_bb.py と同じ作り。
使い方：python -I -X utf8 mut_lc.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭> [並べる数]
使い捨ての木（git archive の写し）の SimCore を 1 か所ずつ壊してビルドし、PromotionPolityFreeTests だけを回して、赤の門と件数を予言と照らす。終わったら写しを消す。"""
import os, re, shutil, subprocess, sys, queue, threading
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 3
M, P = 'PriceOfBread.SimCore/Meritocracy.cs', 'PriceOfBread.SimCore/Coefficients.p03_debt_money.cs'
TEST = 'PriceOfBread.Tests/PromotionPolityFreeTests.cs'
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
F = 'double flow = c.PromotionSpeedPerQuarter.Value * from.Literacy * gateEdu * gate * from.Size * Math.Min(attract - 1.0, 1.0);'
POL = '(w.Polity switch { Polity.ConstitutionalMonarchy => 0.5, Polity.Republic => 0.6, Polity.ProletarianDictatorship => 0.7, Polity.BourgeoisDictatorship => 0.5, Polity.Despotic => 0.3, Polity.MilitaryDictatorship => 0.35, _ => 0.1 })'
B = 'src.Literacy * eliteEducationFill)'; T = 'src.Literacy * gateEdu * (target == r.TeacherPopIndex ? 1.0 : secular))'
MIN = ' * (1.0 - 0.5 * (1.0 - src.CoreEthnicShare.Value)))'
MU = [   # 名・赤の門・赤の件数・置き換え
 ('mu0 対照（字を変えない）', [], 0, []),
 ('mu1 昇格の式へ政体の表を戻す', ['G1', 'G4'], 9, [(M, F, F[:-1] + ' * ' + POL + ';')]),
 ('mu2 昇格へ少数派の割引を戻す', ['G2'], 1, [(M, F, F[:-1] + ' * (1.0 - 0.5 * (1.0 - from.CoreEthnicShare.Value));')]),
 ('mu3 職探しの門だけ少数派の割引を戻す', ['G3'], 2, [(M, B, B[:-1] + MIN), (M, T, T[:-1] + MIN)]),
 ('mu4 昇格の式から識字を落とす', ['G4'], 7, [(M, F, F.replace(' * from.Literacy', ''))]),
 ('mu5 職探しの教師の門から識字を落とす', ['G3'], 1, [(M, T, T.replace('src.Literacy * ', ''))]),
 ('mu6 速さ 0.04 を 0.012 へ置き直す', ['G4'], 9, [(P, 'PromotionSpeedPerQuarter = new(0.04)', 'PromotionSpeedPerQuarter = new(0.012)')]),
 ('mu7 頭打ち min(比−1, 1) を外す', ['G4'], 1, [(M, F, F.replace('Math.Min(attract - 1.0, 1.0)', '(attract - 1.0)'))]),
]
OLDW = (['G1', 'G2', 'G3', 'G4'], 12)
def rd(t, f): return open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def make(t, rev):
    if os.path.isdir(t): shutil.rmtree(t)
    os.makedirs(t); subprocess.run(['git', '-C', TREE, 'archive', '-o', t + '.tar', rev, *DIRS], check=True); shutil.unpack_archive(t + '.tar', t); os.remove(t + '.tar')
def run(t):
    p = subprocess.run(['dotnet', 'test', f'{t}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', 'FullyQualifiedName~PromotionPolityFreeTests'], capture_output=True, cwd=t)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.\w+\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, want, n, red, tail):
    got = sorted({k[:2] for k in red}); m = re.search(r'-失敗:\s*(\d+)', tail)
    ok = got == sorted(want) and len(red) == n and m is not None and int(m[1]) == n
    RES[name] = (f"{name}\t{' '.join(want) or '無し'}\t{n}\t{' '.join(got) or '無し'}\t{len(red)}\t{'はい' if ok else '★いいえ'}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU: q.put(m)
def work(k):
    t = f'{HEAD}{k}'; make(t, 'HEAD')
    while True:
        try: name, want, n, subs = q.get_nowait()
        except queue.Empty: break
        keep = {f: rd(t, f) for f in (M, P)}
        try:
            for f, a, b in subs:
                s = rd(t, f).decode('utf-8'); assert s.count(a) == 1 and a != b, (name, s.count(a)); wr(t, f, s.replace(a, b).encode('utf-8'))
            note(name, want, n, *run(t))
        except AssertionError as e: note(name, want, n, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for f in keep: wr(t, f, keep[f])
    shutil.rmtree(t, ignore_errors=True)
def old():
    t = f'{HEAD}_old'; make(t, OLD); wr(t, TEST, rd(TREE, TEST))
    note('muold 着手前の SimCore（何もしない実装）', *OLDW, *run(t)); shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t予言の件数\t見た赤の門\t見た件数\t予言どおりか\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
