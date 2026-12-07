# (1690) c204fj 注：旗 PriceSupplyImportOnce・PriceDemandExportOnce・PriceSupplyCapWithExport は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1592) c181im 計器 imcap_s の読み手（記録だけ・採否に使わない）：国×四半期の行を種と時代ごとに足す。
#   使い方: python -X utf8 -I read_imcap.py <ins（imcap_s<種>.tsv がある所）> [--seeds 1-10] [--name 名]
#   列: quarter year nation flag rows rowsX rowsDiff sumOld sumNew sumD sumX valOld valNew（InstrumentsImcap.cs の ImcapHeaderText）。
#   旧＝上限 D・新＝上限 D＋X の供給（同じ盤面・計器が自分で数えた）。flag はその国の旗 PriceSupplyCapWithExport（旗 1 の腕は新の供給で値が動いた）。
import sys, os, csv
sys.stdout.reconfigure(newline='\n')

ERAS = ((1783, 1849), (1850, 1899), (1900, 1950))
KEYS = ('rows', 'rowsX', 'rowsDiff', 'sumOld', 'sumNew', 'sumD', 'sumX', 'valOld', 'valNew')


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
    tot = {k: 0.0 for k in KEYS}
    era = {e: {k: 0.0 for k in KEYS} for e in ERAS}
    flags = set()
    per = {}
    miss = 0
    nrows = 0
    for s in range(a0, a1 + 1):
        p = os.path.join(d, f'imcap_s{s}.tsv')
        if not os.path.exists(p):
            print(f'欠けた表 imcap_s{s}'); miss += 1; continue
        ps = {k: 0.0 for k in KEYS}
        with open(p, encoding='utf-8', newline='') as fh:
            for r in csv.DictReader(fh, delimiter='\t'):
                nrows += 1
                flags.add(r['flag'])
                y = int(r['year'])
                for k in KEYS:
                    v = float(r[k])
                    tot[k] += v; ps[k] += v
                    for e in ERAS:
                        if e[0] <= y <= e[1]:
                            era[e][k] += v
        per[s] = ps
    nm = opt['--name'] or d
    print(f'# (1592) c181im read_imcap.py {nm} ins={d} 種 {a0}〜{a1}（欠け {miss}）・表の行 {nrows}（1 種あたり {nrows / max(1, a1 - a0 + 1 - miss):.0f}）・flag の値 {sorted(flags)}')

    def line(lab, t):
        sh = t['rowsDiff'] / t['rows'] if t['rows'] else float('nan')
        shx = t['rowsDiff'] / t['rowsX'] if t['rowsX'] else float('nan')
        rq = t['sumNew'] / t['sumOld'] if t['sumOld'] else float('nan')
        rv = t['valNew'] / t['valOld'] if t['valOld'] else float('nan')
        print(f'{lab}：市場×月 {t["rows"]:.0f}・輸出のある {t["rowsX"]:.0f}・新≠旧 {t["rowsDiff"]:.0f}（全体の {sh:.5f}・輸出のある行の {shx:.4f}）・'
              f'Σ新÷Σ旧 量 {rq:.5f}・値段で評価 {rv:.5f}・ΣX÷ΣD {t["sumX"] / t["sumD"] if t["sumD"] else float("nan"):.5f}')
    line('全体', tot)
    for e in ERAS:
        line(f'{e[0]}〜{e[1]}', era[e])
    print('種ごとの新≠旧 ' + ' '.join(f'{s}:{per[s]["rowsDiff"]:.0f}' for s in sorted(per)))


main()
