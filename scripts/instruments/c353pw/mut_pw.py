"""(2273) c353pw 突然変異の台本（事前登録 [5]）。c352lv/mut_lv.py と同じ作り。
使い方：python -I -X utf8 mut_pw.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭> [並べる数]
使い捨ての木（git archive の写し）の SimCore を壊してビルドし、赤にするはずのクラスだけを回して、赤の件数を予言と照らす。終わったら写しを消す。"""
import os, re, shutil, subprocess, sys, queue, threading
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 2
M, W, S = 'PriceOfBread.SimCore/MultiNationSim.cs', 'PriceOfBread.SimCore/World.cs', 'PriceOfBread.SimCore/SelfPlay.cs'
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
PW, RA, OP = 'PrewarmSkyOrdersTests', 'WriterRatchetTests.計算量の見た件数は宣言した表を超えない', 'OpeningFiscalAlignTests.着工を拒まれた意志の出費も上限に数える'
SKY = (M, 'if (_calendarFrozen || year == _lastWeatherYear) return;', 'if (year == _lastWeatherYear) return;', 1)
ORD = (W, 'if (WarmupFrozen || regionIndex < 0 || regionIndex >= Regions.Count) return false;   // 助走は意志も', 'if (regionIndex < 0 || regionIndex >= Regions.Count) return false;   // 助走は意志も', 1)
SEL = (S, 'if (w.SelfPower is null || w.WarmupFrozen) return;', 'if (w.SelfPower is null) return;', 1)
MU = [   # 名・回すクラス・赤の件数（下と上）・置き換え（ファイル・元・先・元が在る数）
 ('mu0 対照（字を変えない）', [PW, RA, OP], (0, 0), []),
 ('mu1 帯の天候の助走の条件を外す', [PW], (2, 2), [SKY]),
 ('mu2 年を控えてから帰る', [PW], (1, 1), [SKY, (M, '        _lastWeatherYear = year;\n', '        _lastWeatherYear = year; if (_calendarFrozen) return;\n', 1)]),
 ('mu3 注文の動詞の助走の条件を外す', [PW], (2, 2), [ORD]),
 ('mu3b 注文の動詞と AI の選びの条件を外す', [PW], (3, 3), [ORD, SEL]),
 ('mu4 AI の選びの助走の条件を外す', [PW, RA], (2, 2), [SEL]),
 ('mu6 拒まれた +1 棟の見込みを足す行を外す', [OP], (1, 1), [(S, 'else monthlyBuild += est > 0 ? est : 0;', 'else monthlyBuild += 0;', 1)]),
]
OLDW = ([PW], (5, 5))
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
        keep = {f: rd(t, f) for f in (M, W, S)}
        try:
            for f, a, b, n in subs:
                s = rd(t, f).decode('utf-8'); assert s.count(a) == n and a != b, (name, s.count(a)); wr(t, f, s.replace(a, b).encode('utf-8'))
            note(name, cls, want, *run(t, cls))
        except AssertionError as e: note(name, cls, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for f in keep: wr(t, f, keep[f])
    shutil.rmtree(t, ignore_errors=True)
def old():
    t = f'{HEAD}_old'; make(t, 'HEAD'); shutil.rmtree(f'{t}/PriceOfBread.SimCore'); make(t, OLD, ['PriceOfBread.SimCore'], False)
    note('mu5 着手前の SimCore（何もしない実装）', *OLDW, *run(t, OLDW[0])); shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = sorted(RES)
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write(f"木 {subprocess.run(['git', '-C', TREE, 'rev-parse', '--short', 'HEAD'], capture_output=True, text=True).stdout.strip()}・着手前 {OLD}\n")
    f.write('突然変異\t回した試験\t予言の件数\t見た件数\t予言どおりか\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
