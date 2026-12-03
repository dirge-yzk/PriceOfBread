# (1576) c178im 2 の⑨ の紙：値の式（MarketFlow.StepDay）で、出た輸出を〈需要の側＝demandRaw の +LastExport〉と〈供給の側＝Stock から引かれた量〉の 2 度数える行の数。
#   使い方: python -X utf8 -I paper_ex.py <ins（sellr_s<種>.tsv がある所）> [--seeds 1-10] [--show 3]
#   読む表: sellr（州×財×年末・lastDemand・prevExportAll・prevImportAll・lastProduced・stock）。エンジンの関数は呼ばない。
#   近似（名乗る）: sellr は年末の四半期の 1 時点。X には prevExportAll（前の清算の輸出）・I には prevImportAll を使う＝値の式が読む LastExport・LastImport と月が 1 つずれうる。
#   供給の式（旗 1 の im の形）: 今＝max(P+I, min(P+S, D))／輸出を 1 度に＝max(P+I, min(P+S+X, D))。旗 0 の im の形（P+I+S）も並べる。
#   2 度数える窓＝今の供給が輸出の分だけ下がる行（今≠直した形）。需要の側は両方とも D+X。
import sys, os, csv
sys.stdout.reconfigure(newline='\n')


def f(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except (TypeError, ValueError):
        return 0.0


def main():
    av = sys.argv[1:]
    opt = {'--seeds': '1-10', '--show': '3'}
    pos = []
    i = 0
    while i < len(av):
        if av[i] in opt:
            opt[av[i]] = av[i + 1]; i += 2
        else:
            pos.append(av[i]); i += 1
    d = pos[0]
    a0, a1 = (int(x) for x in opt['--seeds'].split('-'))
    show = int(opt['--show'])
    tot = dict(rows=0, xrows=0, xsum=0.0)
    form = {'im1': dict(win=0, xwin=0.0, dsum=0.0, gapnow=0.0, gapfix=0.0), 'im0': dict(win=0, xwin=0.0, dsum=0.0, gapnow=0.0, gapfix=0.0)}
    ex = []
    for s in range(a0, a1 + 1):
        p = os.path.join(d, f'sellr_s{s}.tsv')
        if not os.path.exists(p):
            print(f'欠けた表 sellr_s{s}'); continue
        with open(p, encoding='utf-8', newline='') as fh:
            for r in csv.DictReader(fh, delimiter='\t'):
                tot['rows'] += 1
                X = f(r['prevExportAll'])
                if not (X > 0):
                    continue
                tot['xrows'] += 1; tot['xsum'] += X
                P, I, S, D = f(r['lastProduced']), f(r['prevImportAll']), f(r['stock']), f(r['lastDemand'])
                for k, base in (('im1', P + S), ('im0', P + I + S)):
                    now = max(P + I, min(base, D))
                    fix = max(P + I, min(base + X, D))
                    if fix != now:
                        x = form[k]
                        x['win'] += 1; x['xwin'] += X; x['dsum'] += fix - now
                        x['gapnow'] += (D + X) - now; x['gapfix'] += (D + X) - fix
                        if k == 'im1' and len(ex) < show and D > 10 and X > 0.05 * D:
                            ex.append((s, r['year'], r['region'], r['good'], P, I, S, D, X, now, fix))
    print(f'# (1576) c178im paper_ex.py ins={d} 種 {a0}〜{a1}')
    print(f'行 {tot["rows"]}・輸出のある行（prevExportAll＞0）{tot["xrows"]}・その X の和 {tot["xsum"]:.1f}')
    for k, nm in (('im1', '旗 1 の im の形 min(P+S, D)'), ('im0', '旗 0 の im の形 min(P+I+S, D)')):
        x = form[k]
        sh = x['win'] / tot['xrows'] if tot['xrows'] else float('nan')
        xs = x['xwin'] / tot['xsum'] if tot['xsum'] else float('nan')
        print(f'{nm}：2 度数える窓の行 {x["win"]}（輸出のある行の {sh:.4f}）・その行の X の和の取り分 {xs:.4f}・'
              f'直すと供給が増える量の和 {x["dsum"]:.1f}・需給差（D+X−供給）の和 今 {x["gapnow"]:.1f} → 直した形 {x["gapfix"]:.1f}')
    for e in ex:
        s, y, reg, g, P, I, S, D, X, now, fix = e
        print(f'例 種{s} {y} {reg} {g}：P {P:.2f}・I {I:.2f}・S {S:.2f}・D {D:.2f}・X {X:.2f}＝需要の側 D+X {D + X:.2f}・供給 今 {now:.2f}（X が S から引かれた後）→ 輸出を 1 度に {fix:.2f}')


main()
