# (1704) 線 c208mr の紙の台本：大衆運動の合流の年表の行（旧の規則なら書いた行・新しい規則の行・実際に書いた行）と、
#   結束・蜂起・政党の資格・戦争の行を、基線の生と腕の生に同じ定義で掛けて並べる（どれも記録・採否の門にしない）。
# 呼び方：python -X utf8 -I merge_read.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10]
#   合流の読み手（read_m1703.sh の写し）の末の行：python -X utf8 -I $S/c208mr/merge_read.py "$BASE" "$INS" $SB > "$OUT/merge_mr.txt"
# 読む表（エンジンの関数を読まない・表の列だけ）：
#   facfloor2_s：facMergeZero（四半期の終わりに結束がちょうど 0 の勢力＝その四半期に吸われた側＝旧の規則なら書いた行）・
#                facMergeNew（そのうち前の四半期の終わりに 0 でなかった物＝計器が自分で読んだ新しい規則の行）・
#                facMergeLogged（その四半期に Factions.Step が年表へ書いた合流の行＝実際の側）・partyQualFac（政党の資格を満たす勢力）
#   dcont_s：facCohGateCount（結束 0.8 以上の勢力）・factionsMaxCohesionIndex（最大の結束）・factionRevoltsCum（国ごとの最後の値の和）
#   wars_s：行の数（戦争の行＝上書き 10 の W1 と同じ定義）
# 記録の行：
#   R1 旧の規則の行＝Σ facMergeZero・R2 新しい規則の行＝Σ facMergeNew・R3 実際に書いた行＝Σ facMergeLogged（1 世界あたりも）
#   R4 形の読み：旗 1 なら R3 ≦ R2 ≦ R1 かつ R3 < R1（旗 0 は R3＝R1＝旧の規則のまま）・R3÷R1
#   R5 結束・蜂起・政党・戦争の数と腕÷基線
import sys, os, csv

csv.field_size_limit(1 << 30)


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
           'revolts': 0.0, 'wars': 0, 'missing': []}
    for s in seeds:
        t = rows(os.path.join(d, f'facfloor2_s{s}.tsv'))
        if t is None:
            acc['missing'].append(f'facfloor2_s{s}')
        else:
            h, rs = t
            iz, inw, il, ip = col(h, 'facMergeZero'), col(h, 'facMergeNew'), col(h, 'facMergeLogged'), col(h, 'partyQualFac')
            if min(iz, inw, il) < 0:
                acc['mergeCols'] = False
            for r in rs:
                if iz >= 0: acc['zero'] += num(r[iz])
                if inw >= 0: acc['new'] += num(r[inw])
                if il >= 0: acc['logged'] += num(r[il])
                if ip >= 0: acc['party'] += num(r[ip])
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
            acc['wars'] += len(t[1])
    return acc


def fmt(x):
    return f'{x:,.0f}' if abs(x) >= 100 else f'{x:,.4g}'


def main():
    base, arm, sb = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(sb, sb + n))
    sides = [('基線', base)] + ([('腕', arm)] if arm != '-' else [])
    got = {nm: read_dir(d, seeds) for nm, d in sides}
    print(f'(1704) c208mr 合流の年表の行と周りの数（種 {sb}〜{sb + n - 1}・{n} 世界）')
    for nm, d in sides:
        a = got[nm]
        print(f'[{nm}] {d}' + (f'  欠け: {",".join(a["missing"])}' if a['missing'] else ''))
        if a['mergeCols']:
            z, nw, lg = a['zero'], a['new'], a['logged']
            print(f'  R1 旧の規則の行 {fmt(z)}（{fmt(z / n)}／世界）  R2 新しい規則の行（計器が読んだ） {fmt(nw)}（{fmt(nw / n)}／世界）  R3 書いた行 {fmt(lg)}（{fmt(lg / n)}／世界）')
            shape1 = lg <= nw <= z and lg < z
            print(f'  R4 形：R3≦R2≦R1 かつ R3<R1＝{"旗 1 の形" if shape1 else ("旗 0 の形（R3＝R1）" if lg == z else "どちらでもない（読む）")}  R3÷R1={lg / z if z > 0 else float("nan"):.4f}  R2−R3（蜂起で 0 になった側の取り違え）={fmt(nw - lg)}')
        else:
            print('  R1〜R4：列なし（facMergeZero・facMergeNew・facMergeLogged が無い＝旗 0 の器の前の生・形は読めない＝門にしない）')
        mc = a['maxcoh'] / a['maxcohN'] if a['maxcohN'] else float('nan')
        print(f'  R5 結束 0.8 以上の勢力×行 {fmt(a["gate"])}  最大の結束の平均 {mc:.6f}  蜂起の累計 {fmt(a["revolts"])}  政党の資格×行 {fmt(a["party"])}  戦争の行 {a["wars"]:,}')
    if len(sides) == 2:
        b, r = got['基線'], got['腕']
        def ratio(k):
            return (r[k] / b[k]) if b[k] else float('nan')
        print(f'[腕÷基線] 結束 0.8 以上 {ratio("gate"):.6f}  蜂起 {ratio("revolts"):.6f}  政党の資格 {ratio("party"):.6f}  戦争の行 {(r["wars"] / b["wars"]) if b["wars"] else float("nan"):.6f}')
        if b['mergeCols'] and r['mergeCols']:
            print(f'[腕÷基線] R1 {ratio("zero"):.6f}  R2 {ratio("new"):.6f}  R3 {ratio("logged"):.6f}')


if __name__ == '__main__':
    main()
