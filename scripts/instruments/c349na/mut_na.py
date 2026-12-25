"""(2253) c349na 突然変異の台本（事前登録 [5]）。c348sc/mut_sc.py と同じ作り。
使い方：python -I -X utf8 mut_na.py <出力の表> <着手前のコミットの木> <使い捨ての木（この枝の写し）>...
使い捨ての木の SimCore を 1 か所ずつ壊してビルドし、WeaponNeedRatioTests と DiscoveryScoreTests を回して、赤になった門を予言と照らす。
着手前の木（SimCore は着手前のまま）には試験だけを置く＝何もしない実装。木は毎回元へ戻す。"""
import os, re, subprocess, sys, queue, threading
OUT, OLD, *TREES = sys.argv[1:]
D = 'PriceOfBread.SimCore/Discovery.cs'
TESTS = ['PriceOfBread.Tests/WeaponNeedRatioTests.cs', 'PriceOfBread.Tests/DiscoveryScoreTests.cs']
RATIO = '(own > 0 ? need / own : double.PositiveInfinity) : 0;'
NEED = 'double need = double.IsPositiveInfinity(s) ? TermMax : Saturate(s, half);'
MU = [
 ('mu0 対照（字を変えない）', [], None),
 ('mu1 比を割合の式へ戻す', ['G1', 'G2', 'G3', 'G5', 'G6'], (RATIO, 'need / (need + (own > 0 ? own : 0)) : 0;')),
 ('mu2 時計の段を技術の項から外す', ['G4'], ('TermMax * ClockStageStock(row, kClock, c) * OwnWorldShare(', 'TermMax * OwnWorldShare(')),
 ('mu3 無限大の守りを外す', ['G2', 'G3'], (NEED, 'double need = Saturate(s, half);')),
 ('mu4 港の門を外す', ['G3'], ('seaPress = port ? ThreatRatio(', 'seaPress = port || !port ? ThreatRatio(')),
 ('mu5 自国の力 0 を脅威 0 と読む', ['G2', 'G3'], (RATIO, '(own > 0 ? need / own : 0) : 0;')),
 ('mu6 海の行が陸の脅威を読む', ['G3'], ('(d.Domain == WarDomain.Sea ? seaPress : landPress)', '(d.Domain == WarDomain.Sea ? landPress : landPress)')),
 ('mu7 損耗を足さない', ['G7'], ('seaPress : landPress) + lossI;', 'seaPress : landPress) + 0 * lossI;')),
]
GATE = {'必要性は必要量と自国の力の比で決まる': 'G1', '自国の力が無ければ必要性は飽和の端で非数にならない': 'G2', '港の無い国は海の兵器の必要性が立たない': 'G3',
        '時計の段が無い年代は比がどれだけ大きくても開かない': 'G4', '技術が高く脅威が中くらいの大国は自力で機関銃を開く': 'G5',
        '陸の新兵器の必要性は自国の陸軍の大きさと比べ即応度を読まない': 'G6', '新兵器の必要性は交戦中のその分野の損耗で上がり他の分野では動かない': 'G7'}
WOLD = ['G1', 'G2', 'G3', 'G5', 'G6']
def rd(t, f): return open(f'{t}/{f}', 'rb').read()
def wr(t, f, b): open(f'{t}/{f}', 'wb').write(b)
def run(tree):
    p = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '--filter',
                        'FullyQualifiedName~WeaponNeedRatioTests|FullyQualifiedName~DiscoveryScoreTests'], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error CS' in l))
    if err: return {'ビルドの失敗': err[0][:200]}, 'ビルドの失敗'
    red = {m[1]: m[2].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.\w+\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*(?:\n[^\n]*){0,3})', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, want, red, tail):
    got = sorted({GATE.get(k.split('(')[0], k) for k in red}); ok = got == sorted(want) and '件数の行が無い' not in tail and 'ビルド' not in tail
    RES[name] = (f"{name}\t{' '.join(want) or '無し'}\t{' '.join(got) or '無し'}\t{'はい' if ok else '★いいえ'}\t{len(red)}\t{tail}", red); print(RES[name][0], flush=True)
SRC = {f: rd(TREES[0], f) for f in TESTS}
q = queue.Queue()
for m in MU: q.put(m)
def work(tree):
    keep = rd(tree, D)
    while True:
        try: name, want, sub = q.get_nowait()
        except queue.Empty: return
        try:
            if sub:
                s = keep.decode('utf-8'); assert s.count(sub[0]) == 1, (name, s.count(sub[0])); wr(tree, D, s.replace(*sub).encode('utf-8'))
            note(name, want, *run(tree))
        except AssertionError as e: note(name, want, {'字が合わない': str(e)}, '字が合わない')
        finally: wr(tree, D, keep)
def old():
    keep = {f: rd(OLD, f) if os.path.exists(f'{OLD}/{f}') else None for f in TESTS}
    try:
        for f in TESTS: wr(OLD, f, SRC[f])
        note('muold 着手前の SimCore（何もしない実装）', WOLD, *run(OLD))
    finally:
        for f, b in keep.items():
            if b is None: os.remove(f'{OLD}/{f}')
            else: wr(OLD, f, b)
TH = [threading.Thread(target=work, args=(t,)) for t in TREES] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t見た赤の門\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
