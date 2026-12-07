# (1690) c204fj 注：旗 PriceSupplyImportOnce・PriceDemandExportOnce・PriceSupplyCapWithExport は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1592) c181im 紙：値の式（MarketFlow.StepDay）の供給の上限を需要 D から D＋X（需要の側 demandRaw と同じ量）へ移すと、どの行の供給が変わるか。
#   使い方: python -X utf8 -I paper_cap.py <ins（sellr_s<種>.tsv がある所）> [--seeds 1-10] [--name 名]
#   読む表: sellr（州×財×年末の四半期・lastDemand・prevExportAll・prevImportAll・lastProduced・stock・price）。エンジンの関数は呼ばない。
#   近似（名乗る）: sellr は年末の四半期の 1 時点。X に prevExportAll・I に prevImportAll を使う（(1576) paper_ex.py と同じ近似＝値の式が読む LastExport・LastImport と月が 1 つずれる）。
#   今の形（旗 PriceSupplyImportOnce 1・PriceDemandExportOnce 1）: 旧＝max(P+I, min(P+S+X, D))／新（旗 PriceSupplyCapWithExport 1）＝max(P+I, min(P+S+X, D+X))。需要の側は両方とも D+X。
#   新≠旧 ⇔ X＞0 かつ P+S+X＞D かつ min(P+S+X, D+X)＞P+I。流れの項 flow＝(D+X−供給)÷(D+X+供給)（値＝参照の時の式）を両方で数える。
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
    opt = {'--seeds': '1-10', '--name': ''}
    pos = []
    i = 0
    while i < len(av):
        if av[i] in opt:
            opt[av[i]] = av[i + 1]; i += 2
        else:
            pos.append(av[i]); i += 1
    d = pos[0]
    a0, a1 = (int(x) for x in opt['--seeds'].split('-'))
    t = dict(rows=0, xrows=0, xsum=0.0, diff=0, xdiff=0.0, dsup=0.0, dval=0.0, bal=0, f0=0.0, f1=0.0, oldsum=0.0, live=0)
    per = {}
    miss = 0
    for s in range(a0, a1 + 1):
        p = os.path.join(d, f'sellr_s{s}.tsv')
        if not os.path.exists(p):
            print(f'欠けた表 sellr_s{s}'); miss += 1; continue
        dn = 0
        with open(p, encoding='utf-8', newline='') as fh:
            for r in csv.DictReader(fh, delimiter='\t'):
                t['rows'] += 1
                P, I, S, D, X = f(r['lastProduced']), f(r['prevImportAll']), f(r['stock']), f(r['lastDemand']), f(r['prevExportAll'])
                if D < 1e-9 and P < 1e-9:
                    continue
                t['live'] += 1
                ss = P + S + X
                old = max(P + I, min(ss, D))
                new = max(P + I, min(ss, D + X))
                t['oldsum'] += old
                if X > 0:
                    t['xrows'] += 1; t['xsum'] += X
                if new != old:
                    t['diff'] += 1; dn += 1; t['xdiff'] += X; t['dsup'] += new - old; t['dval'] += (new - old) * f(r['price'])
                    if new == D + X:
                        t['bal'] += 1
                    t['f0'] += (D + X - old) / (D + X + old); t['f1'] += (D + X - new) / (D + X + new)
        per[s] = dn
    nm = opt['--name'] or d
    print(f'# (1592) c181im paper_cap.py {nm} ins={d} 種 {a0}〜{a1}（欠け {miss}）')
    print(f'行 {t["rows"]}・値の式が回る行（D か P が正）{t["live"]}・輸出のある行 {t["xrows"]}・その X の和 {t["xsum"]:.1f}')
    sh = t['diff'] / t['xrows'] if t['xrows'] else float('nan')
    xs = t['xdiff'] / t['xsum'] if t['xsum'] else float('nan')
    rel = t['dsup'] / t['oldsum'] if t['oldsum'] else float('nan')
    print(f'新≠旧の行 {t["diff"]}（輸出のある行の {sh:.4f}・値の式が回る行の {t["diff"] / max(1, t["live"]):.5f}）・その行の X の取り分 {xs:.4f}・'
          f'新で需要の側と釣り合う行（新＝D+X）{t["bal"]}')
    print(f'供給の増え Σ(新−旧) {t["dsup"]:.1f}（Σ旧 の {rel:.5f}）・値段で評価 Σ(新−旧)×price {t["dval"]:.1f}')
    if t['diff']:
        print(f'新≠旧の行の流れの項の平均 旧 {t["f0"] / t["diff"]:.4f} → 新 {t["f1"] / t["diff"]:.4f}（正＝値を上げる向き）')
    print('種ごとの新≠旧の行 ' + ' '.join(f'{s}:{per[s]}' for s in sorted(per)))


main()
