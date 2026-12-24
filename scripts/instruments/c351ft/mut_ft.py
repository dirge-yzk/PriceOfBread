"""(2262) c351ft 突然変異の台本（事前登録 [5]）。c350bb/mut_bb.py と c350fm/mut_fm.py と同じ作り。
使い方：python -I -X utf8 mut_ft.py <この枝の木> <着手前のコミット> <出力の表> <使い捨ての木を置く頭（例 D:/PoB_work/wt_c351ft_mut）> [並べる数]
使い捨ての木（git archive の写し）の SimCore を 1 か所ずつ壊してビルドし、その突然変異が赤にするはずのクラスだけを回して、赤になった門を予言と照らす。
着手前の木（SimCore は着手前のまま＝何もしない実装）には試験 4 クラスを置き、無い口は〈何も言わない〉写しで埋める（敵の組＝無し・応え＝着手前の偏りの欄）。計器の口だけは写せないので 1 件外す。終わったら写しを消す。"""
import os, re, shutil, subprocess, sys, queue, threading, collections
TREE, OLD, OUT, HEAD = sys.argv[1:5]; JOBS = int(sys.argv[5]) if len(sys.argv) > 5 else 3
S, T = 'PriceOfBread.SimCore/', 'PriceOfBread.Tests/'
B, D, M, G, P = 'BilateralMarket.cs', 'Diplomacy.cs', 'MultiNationSim.cs', 'Government.cs', 'SelfPlay.cs'
E4 = ['EnemyTradeTests', 'TradeRateRemovedTests', 'TariffTargetFromBoardTests', 'EpidemicTransmissionOrderTests']
DIRS = ['PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'goods.json', 'PriceOfBread.slnx']
SKIP = '{ prevS = s2; s2 = nextS![s2]; continue; }'; LINE = 'if (enemy is not null && enemy[ni * nn + trL[sn].nation]) ' + SKIP
GATE = [('敵の組では成約が0', 'G1'), ('交戦の相手から買わず', 'G2'), ('飛ばした敵の売り手', 'G2'), ('講和の次', 'G3'), ('四半期の途中の開戦', 'G3'), ('参戦していない宗主', 'G4'), ('宗主と戦う従属国', 'G4'), ('味方の側は', 'G4'), ('内戦の両側', 'G1'),
        ('国の並び順を替えても', 'G5'), ('清算の前後で', 'G5'), ('敵の組の表は', 'G5'), ('計器の敵の組', 'G6'), ('敵でない組', 'G7'), ('交戦国の国内', 'G7'), ('第三国との戦争', 'G7'),
        ('相手の関税が上がる', 'G8'), ('AIは取扱高で', 'G8'), ('同盟の相手の関税', 'G8'), ('プレイヤーの置いた', 'G9'), ('採算割れの', 'G9'), ('財政の姿勢は', 'G9'), ('応えは先の国', 'G10'), ('取扱高の平滑', 'G11'), ('応えと平滑は', 'G11')]
ET, TT, EP = ['EnemyTradeTests', 'TradeRateRemovedTests'], ['TariffTargetFromBoardTests'], ['EpidemicTransmissionOrderTests']
MU = [  # 名・クラス・予言の赤の門・直し
 ('mu0 対照（字を変えない）', E4, '', []),
 ('mu1 走査で敵の組を飛ばす行を消す', ET, 'G1 G2 G3 G4 G6', [(B, LINE, '')]),
 ('mu2 宗主を 1 段だけ見る', ET, 'G1 G5', [(D, '!side.Contains(u); u = Suzerain(u))', '!side.Contains(u); u = null)')]),
 ('mu3 敵の組の表を片方の向きだけ', ET, 'G1 G5', [(D, 'tab[i * nn + j] = tab[j * nn + i] = true;', 'tab[i * nn + j] = true;')]),
 ('mu4 四半期末の清算の平滑を外す', TT, 'G11', [(M, 'firstClearingOfQuarter: false); SmoothTradeValues();', 'firstClearingOfQuarter: false);')]),
 ('mu5 応えを四半期の途中の関税で読む', TT, 'G10', [(D, 'qt = _tariffsAtHead is { } head && i < head.Length ? head[i] : qw.Tariff;', 'qt = qw.Tariff;')]),
 ('mu6 飛ばす時に売り手を一覧から外す', ET, 'G2', [(B, LINE, LINE.replace(SKIP, '{ int nxE = nextS![s2]; if (prevS < 0) headS = nxE; else nextS[prevS] = nxE; s2 = nxE; continue; }'))]),
 ('mu7 止まり方を自分と交戦中の宗主だけにする', ET, 'G4', [(D, 'foreach (var q in side) if (AtWar(u, q)) return side;', 'if (AtWar(u, p)) return side;')]),
 ('mu8 疫病の海路に交戦の弱まりを戻す', EP, 'G7', [(M, 'double trade = _coef.EpidemicTradeTransmit;', 'double trade = _coef.EpidemicTradeTransmit * (w.SelfPower is { } s9 && Diplomacy.AtWarAny(s9) ? 0.9 : 1.0);')]),
 ('mu9 応えの引き下げの符号を逆にする', TT, 'G8', [(D, 'c.TariffRetaliation * (retaliate - reciprocal)', 'c.TariffRetaliation * (retaliate + reciprocal)')]),
 ('mu10 応えをプレイヤーの目標にも足す', TT, 'G9', [(G, 'ClampOr(Q5(p.TariffTarget), co.TariffFloor', 'ClampOr(Q5(p.TariffTarget) + (w.SelfPower is { } s9 && w.Diplomacy is { } d9 ? d9.TariffResponse(s9, w, co) : 0), co.TariffFloor')]),
 ('mu11 月末の清算の平滑を外す', TT, 'G11', [(M, 'firstClearingOfQuarter: monthIdx == 0); SmoothTradeValues();', 'firstClearingOfQuarter: monthIdx == 0);')]),
 ('mu12 姿勢の基準を 0 へ戻さない（前の目標が残る）〔追記で足した〕', TT, 'G9', [(P, 'p.TariffTarget = 0;   // 関税を置かない姿勢の基準', '')]),
 ('mu13 相手の平均に取扱高の重みを付けない〔追記で足した〕', TT, 'G8', [(D, 'double tw = qw.TradeValueSmoothed, qt', 'double tw = 1.0, qt')]),
]
WOLD = 'G1 G2 G3 G4 G7 G8 G9 G11'
SHIM = '''namespace PriceOfBread.Tests;
using System.Collections.Generic; using PriceOfBread.SimCore;
internal static class OldShim   // 着手前に無い口の写し：敵の組は無い・応えは着手前の偏りの欄
{
    internal static bool FillEnemyPairs(this Diplomacy d, IReadOnlyList<Simulation> n, bool[] tab) => false;
    internal static double TariffResponse(this Diplomacy d, Power p, World w, Coefficients c) => w.TariffRetaliationBias;
}
'''
def rd(p): return open(p, 'rb').read()
def wr(p, b): open(p, 'wb').write(b)
def make(t, rev):
    if os.path.isdir(t): shutil.rmtree(t)
    os.makedirs(t); subprocess.run(['git', '-C', TREE, 'archive', '-o', t + '.tar', rev, *DIRS], check=True); shutil.unpack_archive(t + '.tar', t); os.remove(t + '.tar')
def run(tree, cls):
    p = subprocess.run(['dotnet', 'test', f'{tree}/{T}PriceOfBread.Tests.csproj', '-c', 'Release', '-p:NuGetAudit=false', '-nodeReuse:false', '--filter', '|'.join(f'FullyQualifiedName~.{c}.' for c in cls)], capture_output=True, cwd=tree)
    o = p.stdout.decode('utf-8', 'replace') + p.stderr.decode('utf-8', 'replace'); err = sorted(set(l.strip() for l in o.splitlines() if 'error ' in l and ('CS' in l or 'MSB' in l)))
    if err: return {'ビルドの失敗': err[0][:300]}, 'ビルドの失敗'
    red = {f'{m[2]}': m[3].strip() for m in re.finditer(r'失敗 PriceOfBread\.Tests\.(\w+)\.(.+?) \[[^\n\]]*\]\s*\n\s*エラー メッセージ:\s*\n\s*([^\n]*(?:\n[^\n]*){0,3})', o)}
    return red, next((l.strip() for l in o.splitlines() if re.search(r'(成功|失敗)!\s+-失敗', l)), '件数の行が無い')
RES = {}
def note(name, want, red, tail):
    c = collections.Counter(next((g for h, g in GATE if k.startswith(h)), k) for k in red); got = sorted(c); m = re.search(r'失敗:\s*(\d+)', tail)
    ok = bool(m) and int(m[1]) == len(red) and got == sorted(want.split())
    RES[name] = (f"{name}\t{want or '無し'}\t{' '.join(f'{k}×{c[k]}' for k in got) or '無し'}\t{'はい' if ok else '★いいえ'}\t{len(red)}\t{tail}", red); print(RES[name][0], flush=True)
q = queue.Queue()
for m in MU: q.put(m)
def work(k):
    t = f'{HEAD}{k}'; make(t, 'HEAD')
    while True:
        try: name, cls, want, sub = q.get_nowait()
        except queue.Empty: break
        keep = {}
        try:
            for f, a, b in sub:
                p = f'{t}/{S}{f}'; keep.setdefault(p, rd(p)); s = rd(p).decode('utf-8'); assert s.count(a) == 1, (name, f, s.count(a)); wr(p, s.replace(a, b).encode('utf-8'))
            note(name, want, *run(t, cls))
        except AssertionError as e: note(name, want, {'字が合わない': str(e)}, '字が合わない')
        finally:
            for p, b in keep.items(): wr(p, b)
    shutil.rmtree(t, ignore_errors=True)
def old():
    t = f'{HEAD}_old'; make(t, OLD)
    for c in E4:
        s = rd(f'{TREE}/{T}{c}.cs').decode('utf-8')
        if c == 'EnemyTradeTests': i = s.index('    /// <summary>計器は敵の組を自分で組む'); s = s[:i] + '}\n'   # 最後の 1 件（計器の口）を外す
        if c == 'TariffTargetFromBoardTests': a = ' UtilityAgent.DecideTariff(world);'; assert s.count(a) == 1; s = s.replace(a, '')
        wr(f'{t}/{T}{c}.cs', s.encode('utf-8'))
    wr(f'{t}/{T}OldShim.cs', SHIM.encode('utf-8'))
    note('muold 着手前の SimCore（何もしない実装）', WOLD, *run(t, E4)); shutil.rmtree(t, ignore_errors=True)
TH = [threading.Thread(target=work, args=(k,)) for k in range(1, JOBS + 1)] + [threading.Thread(target=old)]
for t in TH: t.start()
for t in TH: t.join()
order = [m[0] for m in MU] + [k for k in RES if k.startswith('muold')]
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('突然変異\t予言の赤の門\t見た赤の門（件数）\t予言どおりか\t赤の件数\t件数の行\n' + '\n'.join(RES[k][0] for k in order) + '\n\n赤の文\n')
    for k in order: f.write('## ' + k + '\n' + ''.join(f"{n}｜{' '.join(x.split())[:240]}\n" for n, x in sorted(RES[k][1].items())) + '\n')
print('終わり', sum('\tはい\t' in RES[k][0] for k in order), '/', len(order))
