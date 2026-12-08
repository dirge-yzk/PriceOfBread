# (1727) 線 c216mg の紙の台本（c208mr/merge_read.py を写して直した）：大衆運動の合流の年表の行・同じ組のくり返し・吸われた塊・
#   結束（0.8 以上・1 ちょうど）・蜂起・政党の資格・戦争の行を、基線の生と腕の生に同じ定義で掛けて並べる（どれも記録・採否の門にしない）。
# 呼び方：python -X utf8 -I read_mg.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1726.sh の写し）の末の行：python -X utf8 -I $S/c216mg/read_mg.py "$BASE" "$INS" $SB > "$OUT/read_mg.txt"
# 読む表（エンジンの関数を読まない・表の列だけ）：
#   facfloor2_s：facMergeZero・facMergeNew・facMergeLogged（(1704) の 3 列）・partyQualFac（政党の資格を満たす勢力）
#                (1727) の 6 列（無い生は〈列なし〉と出す＝基線 m1726 の生には無い）：
#                facAbsorbed（足切りを越えた塊のうち、自分の鍵の勢力が無く、範囲内に同じ組と思想の勢力がある物＝吸われた塊）・
#                facMergeRepeat（その四半期の合流の行のうち、同じ国で同じ組〔吸われた側の名・大きい側の名〕の行が前にもあった物）・
#                facMergePairs（その国でこれまでに行が出た組の数・累計）・facMergePairs2（そのうち 2 回以上の組・累計）・
#                facMergePairMax（その国で同じ組の行の最大の回数・累計）・facCohOne（四半期の終わりに結束が 1 ちょうどの勢力＝Clamp01 に当たった）
#   dcont_s：facCohGateCount（結束 0.8 以上の勢力）・factionsMaxCohesionIndex（最大の結束）・factionRevoltsCum（国ごとの最後の値の和）
#   wars_s：行の数（戦争の行）
# 記録の行：
#   R1〜R4（(1704) と同じ）・R5 結束・蜂起・政党・戦争
#   R6 同じ組：くり返しの行 Σ facMergeRepeat・組の数 Σ（国ごとの最後の facMergePairs）・2 回以上の割合・同じ組の最大（世界ごとの最大の平均と全体の最大）
#   R7 吸われた塊×行 Σ facAbsorbed・R8 結束 1 ちょうどの勢力×行 Σ facCohOne
import sys, os, csv

csv.field_size_limit(1 << 30)

MG_COLS = ('facAbsorbed', 'facMergeRepeat', 'facMergePairs', 'facMergePairs2', 'facMergePairMax', 'facCohOne')


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, 'r', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        head = next(r, None)
        if head is None:
            return None
        return head, list(r)


def col(head, name):
    return head.index(name) if name in head else -1


def num(s):
    try:
        return float(s)
    except ValueError:
        return 0.0


def read_dir(d, seeds):
    acc = {'zero': 0.0, 'new': 0.0, 'logged': 0.0, 'mergeCols': True, 'party': 0.0, 'gate': 0.0, 'maxcoh': 0.0, 'maxcohN': 0,
           'revolts': 0.0, 'wars': 0, 'warsBy': {}, 'missing': [], 'mgCols': True, 'absorbed': 0.0, 'repeat': 0.0, 'pairs': 0.0, 'pairs2': 0.0,
           'pairMaxSum': 0.0, 'pairMaxAll': 0.0, 'cohOne': 0.0, 'worlds': 0}
    for s in seeds:
        t = rows(os.path.join(d, f'facfloor2_s{s}.tsv'))
        if t is None:
            acc['missing'].append(f'facfloor2_s{s}')
        else:
            h, rs = t
            acc['worlds'] += 1
            iz, inw, il, ip = col(h, 'facMergeZero'), col(h, 'facMergeNew'), col(h, 'facMergeLogged'), col(h, 'partyQualFac')
            mg = {k: col(h, k) for k in MG_COLS}
            has_mg = min(mg.values()) >= 0
            ina = col(h, 'nation')
            if min(iz, inw, il) < 0:
                acc['mergeCols'] = False
            if not has_mg:
                acc['mgCols'] = False
            last = {}
            for r in rs:
                if iz >= 0: acc['zero'] += num(r[iz])
                if inw >= 0: acc['new'] += num(r[inw])
                if il >= 0: acc['logged'] += num(r[il])
                if ip >= 0: acc['party'] += num(r[ip])
                if has_mg:
                    acc['absorbed'] += num(r[mg['facAbsorbed']])
                    acc['repeat'] += num(r[mg['facMergeRepeat']])
                    acc['cohOne'] += num(r[mg['facCohOne']])
                    if ina >= 0:
                        last[r[ina]] = (num(r[mg['facMergePairs']]), num(r[mg['facMergePairs2']]), num(r[mg['facMergePairMax']]))
            if last:
                acc['pairs'] += sum(v[0] for v in last.values())
                acc['pairs2'] += sum(v[1] for v in last.values())
                wmax = max(v[2] for v in last.values())
                acc['pairMaxSum'] += wmax
                acc['pairMaxAll'] = max(acc['pairMaxAll'], wmax)
        t = rows(os.path.join(d, f'dcont_s{s}.tsv'))
        if t is None:
            acc['missing'].append(f'dcont_s{s}')
        else:
            h, rs = t
            ig, im, irv, ina = col(h, 'facCohGateCount'), col(h, 'factionsMaxCohesionIndex'), col(h, 'factionRevoltsCum'), col(h, 'nation')
            last = {}
            for r in rs:
                if ig >= 0: acc['gate'] += num(r[ig])
                if im >= 0: acc['maxcoh'] += num(r[im]); acc['maxcohN'] += 1
                if irv >= 0 and ina >= 0: last[r[ina]] = num(r[irv])
            acc['revolts'] += sum(last.values())
        t = rows(os.path.join(d, f'wars_s{s}.tsv'))
        if t is None:
            acc['missing'].append(f'wars_s{s}')
        else:
            acc['wars'] += len(t[1]); acc['warsBy'][s] = len(t[1])
    return acc


def fmt(x):
    return f'{x:,.0f}' if abs(x) >= 100 else f'{x:,.4g}'


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(sb, sb + n))
    sides = [('基線', base)] + ([('腕', arm)] if arm != '-' else [])
    got = {nm: read_dir(d, seeds) for nm, d in sides}
    print(f'(1727) c216mg 合流の年表の行・同じ組のくり返し・吸われた塊と周りの数（種 {sb}〜{sb + n - 1}・{n} 世界）')
    for nm, d in sides:
        a = got[nm]
        print(f'[{nm}] {d}' + (f'  欠け: {",".join(a["missing"])}' if a['missing'] else ''))
        if a['mergeCols']:
            z, nw, lg = a['zero'], a['new'], a['logged']
            print(f'  R1 結束 0 の勢力×行（旧の規則の行） {fmt(z)}（{fmt(z / n)}／世界）  R2 そのうち前の行で 0 でない物 {fmt(nw)}（{fmt(nw / n)}／世界）  R3 書いた行 {fmt(lg)}（{fmt(lg / n)}／世界）')
            print(f'  R4 R3÷R1={lg / z if z > 0 else float("nan"):.4f}  R2−R3={fmt(nw - lg)}')
        else:
            print('  R1〜R4：列なし')
        mc = a['maxcoh'] / a['maxcohN'] if a['maxcohN'] else float('nan')
        print(f'  R5 結束 0.8 以上の勢力×行 {fmt(a["gate"])}  最大の結束の平均 {mc:.6f}  蜂起の累計 {fmt(a["revolts"])}  政党の資格×行 {fmt(a["party"])}  戦争の行 {a["wars"]:,}')
        if a['mgCols']:
            w = max(a['worlds'], 1)
            frac = a['pairs2'] / a['pairs'] if a['pairs'] > 0 else float('nan')
            print(f'  R6 くり返しの行 {fmt(a["repeat"])}（{fmt(a["repeat"] / w)}／世界）  組の数 {fmt(a["pairs"])}  2 回以上の組 {fmt(a["pairs2"])}（割合 {frac:.4f}）  '
                  f'同じ組の最大：世界ごとの最大の平均 {a["pairMaxSum"] / w:.2f}・全体の最大 {a["pairMaxAll"]:.0f}')
            print(f'  R7 吸われた塊×行 {fmt(a["absorbed"])}（{fmt(a["absorbed"] / w)}／世界）  R8 結束 1 ちょうどの勢力×行 {fmt(a["cohOne"])}（{fmt(a["cohOne"] / w)}／世界）')
        else:
            print('  R6〜R8：列なし（(1727) の 6 列が無い生＝旗の器の前・門にしない）')
    if len(sides) == 2:
        b, r = got['基線'], got['腕']
        def ratio(k):
            return (r[k] / b[k]) if b[k] else float('nan')
        both = sorted(set(b['warsBy']) & set(r['warsBy']))   # (1727) 反証役の指摘 4：戦争の行の比は両方にある種だけで取る
        wb, wr = sum(b['warsBy'][s] for s in both), sum(r['warsBy'][s] for s in both)
        print(f'[腕÷基線] 結束 0.8 以上 {ratio("gate"):.6f}  蜂起 {ratio("revolts"):.6f}  政党の資格 {ratio("party"):.6f}  戦争の行 {(wr / wb) if wb else float("nan"):.6f}（両方にある {len(both)} 種）')
        if b['mergeCols'] and r['mergeCols']:
            print(f'[腕÷基線] R1 {ratio("zero"):.6f}  R2 {ratio("new"):.6f}  R3 {ratio("logged"):.6f}')


if __name__ == '__main__':
    main()
