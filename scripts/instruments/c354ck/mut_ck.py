"""(2278) c354ck 突然変異の台本（事前登録 [5]）。c353pw/mut_pw.py と同じ作り。
使い方：python -I -X utf8 mut_ck.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭> [並べる数]
使い捨ての木（git archive の写し）の SimCore を壊してビルドし、赤にするはずのクラスだけを回して、赤の件数と顔ぶれを予言と照らす。終わったら写しを消す。"""
import os, queue, re, shutil, subprocess, sys, threading
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 3
D, T, M, L = ('PriceOfBread.SimCore/' + x for x in ('Diplomacy.cs', 'Territory.cs', 'MultiNationSim.cs', 'Instruments/InstrumentsLabelTier.cs'))
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
CE, CL, ML = 'CoreEthnicLabelTests', 'ColonyLabelsFromDataTests', 'MajorityLabelTierOrderTests'
C7 = ['C7'] * 3; FLIP = 'if (!sameCore) foreach (var p in r.Pops) p.CoreEthnicShare = new Share(1.0) - p.CoreEthnicShare;\n                '
SEC, RET = FLIP + 'r.TierInParent = r.Tier;', FLIP + 'if (r.TierInParent is { } tp) r.Tier = tp;'
MU = [   # 名・回すクラス・赤の顔ぶれ（頭の字）・在っても無くてもよい赤・置き換え（ファイル・元・先・元が在る数）
 ('mu0 対照（字を変えない）', [CE, CL, ML], [], [], []),
 ('mu1 文化の札の重みを人口へ戻す', [CE], ['L1', 'L4', 'C5'] + C7, ['C4'], [(D, 'kt.GetValueOrDefault(r.Culture) + CoreHeads(r)', 'kt.GetValueOrDefault(r.Culture) + pop', 2)]),
 ('mu2 中核 0 の逃がしを消す', [CE, CL, ML], ['L3'], [], [(D, 'core.Length > 0 ? core : Best(ct)', 'core', 1)]),
 ('mu3 建国の飛ばしを消す', [CE], ['C1', 'C4', 'C5'] + C7, [], [(T, SEC, SEC.replace('if (!sameCore) ', ''), 1)]),
 ('mu4 植民地だけの独立の条件を外す', [CE], ['C3'], [], [(T, 'leaving.Any(r => r.Tier != RegionTier.Colonial)', 'leaving.Count > 0', 1)]),
 ('mu5 MainlyCore を外す', [CE], ['C6'], [], [(T, ' && MainlyCore(leaving, c)', '', 1)]),
 ('mu6 再併合の比べを親に残った州だけにする', [CE], ['C5'] + C7, [], [(T, '[.. parent.Regions, .. returning]', 'parent.Regions', 1)]),
 ('mu7 再併合の飛ばしを消す', [CE], ['C1', 'C4', 'C5', 'C6'] + C7, [], [(T, RET, RET.replace('if (!sameCore) ', ''), 1)]),
 ('mu8 計器の列を本国格の州だけで数える', [CE], ['I1'], [], [(L, 'allPop += pop; allCore += core;', 'if (!col) { allPop += pop; allCore += core; }', 1)]),
 ('mu9 着手前の 3 ファイル（何もしない実装）', [CE], ['L1', 'L4', 'C1', 'C4', 'C5', 'C6'] + C7, [], None),
]
def rd(t, f): return open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def run(t, cls):
    p = subprocess.run(['dotnet', 'test', f'{t}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter', '|'.join('FullyQualifiedName~' + c for c in cls)], capture_output=True, cwd=t)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*)', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}; q = queue.Queue()
for m in MU: q.put(m)
def note(name, cls, want, may, red, tail):
    m = re.search(r'-失敗:\s*(\d+)', tail); got = sorted(re.split(r'[_(]', n.split('.')[-1] if '(' not in n else n.split('(')[0].split('.')[-1])[0] for n in red)
    must = [g for g in got if g not in may]; ok = m is not None and len(red) == int(m[1]) and must == sorted(want)
    RES[name] = (f"{name}\t{' '.join(cls)}\t{' '.join(sorted(want)) or '無し'}{'（' + ' '.join(may) + ' は在りうる）' if may else ''}\t{len(red)}：{' '.join(got) or '無し'}\t{'はい' if ok else '★いいえ'}\t{tail}", red); print(RES[name][0], flush=True)
def work(k):
    t = f'{HEAD}{k}'
    if os.path.isdir(t): shutil.rmtree(t)
    os.makedirs(t); subprocess.run(['git', '-C', TREE, 'archive', '-o', t + '.tar', 'HEAD', *DIRS], check=True); shutil.unpack_archive(t + '.tar', t); os.remove(t + '.tar')
    while True:
        try: name, cls, want, may, subs = q.get_nowait()
        except queue.Empty: break
        keep = {f: rd(t, f) for f in (D, T, M, L)}
        try:
            if subs is None:
                for f in (D, T, M): wr(t, f, subprocess.run(['git', '-C', TREE, 'show', f'{OLD}:{f}'], capture_output=True, check=True).stdout)
                s = rd(t, L).decode('utf-8'); x = 'core = Diplomacy.CoreHeads(r);'; assert s.count(x) == 1   # 着手前の Diplomacy に無い関数＝計器の中で数える
                wr(t, L, s.replace(x, 'core = 0; foreach (var p in r.Pops) core += p.Size * p.CoreEthnicShare.Value;').encode('utf-8'))
            for f, a, b, n in subs or []:
                s = rd(t, f).decode('utf-8'); s, nl = s.replace('\r\n', '\n'), '\r\n' in s
                if s.count(a) != n or a == b: raise ValueError(f'{name}：元の字が {s.count(a)} 箇所')
                s = s.replace(a, b); wr(t, f, (s.replace('\n', '\r\n') if nl else s).encode('utf-8'))
            note(name, cls, want, may, *run(t, cls))
        except ValueError as e: note(name, cls, want, may, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for f in keep: wr(t, f, keep[f])
    shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)]
for t in TH: t.start()
for t in TH: t.join()
order = sorted(RES)
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write(f"木 {subprocess.run(['git', '-C', TREE, 'rev-parse', '--short', 'HEAD'], capture_output=True, text=True).stdout.strip()}・着手前 {OLD}\n")
    f.write('突然変異\t回した試験\t予言の赤\t見た赤\t予言どおりか\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
