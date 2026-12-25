"""(2268) c352rb 突然変異の台本（事前登録 [5]）。c351lc/mut_lc.py と同じ作り。
使い方：python -I -X utf8 mut_rb.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭> [並べる数]
使い捨ての木（git archive の写し）の Transport.cs を 1 か所ずつ壊してビルドし、RailBuyShareTests と RailPairedBuyTests だけを回して、赤の試験と件数を予言と照らす。終わったら写しを消す。"""
import os, re, shutil, subprocess, sys, queue, threading
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 3
M = 'PriceOfBread.SimCore/Transport.cs'
TEST = 'PriceOfBread.Tests/RailBuyShareTests.cs'
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
# 門の字＝試験の名の頭（RailBuyShareTests の 門1〜門7・計器＝見張り・RailPairedBuyTests の G と D）
KEY = {'州の並びを逆': '門1', '足りない在庫は': '門2', '自州の在庫は': '門3', '最も安い州の': '門4', 'お金が足りる': '門5', '貯蓄がばらば': '門6', '売り上げの受': '門7', '計器の州ごと': '計器'}
def key(n): return next((v for k, v in KEY.items() if n.startswith(k)), n.split('_')[0])
MU = [   # 名・赤の試験・置き換え
 ('mu0 対照（字を変えない）', [], []),
 ('mu1 自州が先を消す', ['門3'], [(M, '            b.X = x > 0 ? System.Math.Min(x, b.Bud / unit) : 0.0;\n            Take(b);\n', '            b.X = 0;\n')]),
 ('mu2 足りなければ買わない', ['門2', '門4', '門5', 'G4n', 'G4n2', 'D4'], [(M, '                b.X *= f;\n', '                b.X = f < 1 ? 0 : b.X; if (f < 1) b.Rem = 0;\n')]),
 ('mu3 最安の 1 州だけ', ['門4', '門5'], [(M, 'left[k][l[b.At[k]].Src!] > 1e-9)) b.At[k]++;', 'left[k][l[b.At[k]].Src!] > 1e-9)) b.At[k] = l.Count;')]),
 ('mu4 並びの前の州だけが買う', ['門1', '門2', '門5', '門6'], [(M, '            foreach (var b in buyers) if (b.X > 0) Take(b);\n        }', '            foreach (var b in buyers) if (b.X > 0) { Take(b); break; }\n        }')]),
 ('mu5 需要の二重', ['門4', 'D1', 'D3', 'D4'], [(M, 'noted - b.Got[k])', 'noted)')]),
 ('mu6 計器が他州の分を落とす', ['計器'], [(M, 'rm?.Post(b.R, b.Got[0], b.Got[1]);', 'rm?.Post(b.R, b.Got[0] - b.NatGot[0], b.Got[1] - b.NatGot[1]);')]),
 ('mu7 貯蓄をその場の額で読む', ['門7'], [(M, 'System.Math.Min(b.Rem, b.Bud / unit) : 0.0;', 'System.Math.Min(b.Rem, Budget(b.Investor) / unit) : 0.0;'), (M, 'System.Math.Min(x, b.Bud / unit) : 0.0;', 'System.Math.Min(x, Budget(b.Investor) / unit) : 0.0;')]),
 ('mu8 注文の後に入った貯蓄をその回の内に足す', ['門6'], [(M, '            foreach (var b in buyers) if (b.X > 0) Take(b);\n        }', '            foreach (var b in buyers) if (b.X > 0) { if (Budget(b.Investor) > b.Bud * 1.001 && b.Bud > 0) b.X = System.Math.Min(b.Rem, b.X * (Budget(b.Investor) / b.Bud)); Take(b); }\n        }')]),
]
OLDW = ['門1', '門2', '門3', '門4', '門5', '門6', '門7']
def rd(t, f): return open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def make(t, rev):
    if os.path.isdir(t): shutil.rmtree(t)
    os.makedirs(t); subprocess.run(['git', '-C', TREE, 'archive', '-o', t + '.tar', rev, *DIRS], check=True); shutil.unpack_archive(t + '.tar', t); os.remove(t + '.tar')
def run(t):
    p = subprocess.run(['dotnet', 'test', f'{t}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', 'FullyQualifiedName~RailBuyShareTests|FullyQualifiedName~RailPairedBuyTests'], capture_output=True, cwd=t)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.[\w+]+\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, want, red, tail):
    n = len(want); got = sorted(key(k) for k in red); m = re.search(r'-失敗:\s*(\d+)', tail)
    ok = got == sorted(want) and len(red) == n and m is not None and int(m[1]) == n
    RES[name] = (f"{name}\t{' '.join(want) or '無し'}\t{n}\t{' '.join(got) or '無し'}\t{len(red)}\t{'はい' if ok else '★いいえ'}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU: q.put(m)
def work(k):
    t = f'{HEAD}{k}'; make(t, 'HEAD')
    while True:
        try: name, want, subs = q.get_nowait()
        except queue.Empty: break
        keep = {f: rd(t, f) for f in (M,)}
        try:
            for f, a, b in subs:
                s = rd(t, f).decode('utf-8'); assert s.count(a) == 1 and a != b, (name, s.count(a)); wr(t, f, s.replace(a, b).encode('utf-8'))
            note(name, want, *run(t))
        except AssertionError as e: note(name, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for f in keep: wr(t, f, keep[f])
    shutil.rmtree(t, ignore_errors=True)
def old():
    t = f'{HEAD}_old'; make(t, OLD); wr(t, TEST, rd(TREE, TEST))
    note('muold 着手前の SimCore（何もしない実装）', OLDW, *run(t)); shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t予言の件数\t見た赤の門\t見た件数\t予言どおりか\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
