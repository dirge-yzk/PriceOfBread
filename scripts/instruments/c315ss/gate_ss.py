# (2104) c315ss 自給を先に（台帳 A114）の紙の台本＝合流が M と S11 の生にそのまま掛ける。
# 使い方: python -I -X utf8 gate_ss.py <腕の生のフォルダ> [基線の生のフォルダ] [種の起点 1] [種の数 10]
# 読む表は subst_s<種>.tsv だけ（S11 の名簿 measurements/m2103_20261220/s11_tables.txt にある表）。
# 門（狙いどおり働いたか・事前登録 measurements/m2104_20261220_prereg_ss.txt §3）：
#   G1a 農家の層のいる州×四半期のうち α（自給の割合）が 1 の行の割合 ≧ 0.90
#   G1b α＝1 かつ ĥ＝1 の行で〈食べた量÷その月の層の主食の必要 ssFoodNeedEngine〉が 1 から相対 1e-6 以内の行の割合 ≧ 0.99（(2104) 追記 1：四半期の末の人数で組んだ ssNeedInst は月の後の人数の動きでずれる）
#   G1c 全ての行で計器が独立に組んだ食べた量とエンジンの食べた量（州の LastSubsistenceOutput）が相対 1e-6 以内の行の割合 ≧ 0.99
#   G2  ss 列の非有限 0
# (2104) 追記 2（腕の前・反証役の高）：G1b と G1c の母集合は計器の土地の逓減 ssLandInst＝1 の行だけ（計器は四半期の末の村の人数で ĥ を組み、
#   エンジンは Run の時の人数で組む＝逓減が 1 未満の行は人数の動きで ĥ がずれる）。外した行の数と一致の数は記録。
#   G1a〜G1c は〈記帳の一致の番人〉（狙いどおり働いたかの根拠は単体の試験 S1〜S15 と突然変異の表）。閾値は変えていない。
# ss の列が無い盤面（線の前の木＝旗 0 に当たる）は G1 を FAIL とし、旧の列から〈食べた量÷必要〉を数えて並べる。
# 記録（門にしない）：余り F の和・重なりの和と能力の和に対する比・α<1 の行・ĥ<1 の行。
import csv, math, os, sys

csv.field_size_limit(1 << 30)

def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        head = next(rd)
        ix = {h: i for i, h in enumerate(head)}
        for r in rd:
            yield ix, r

def fnum(s):
    try:
        return float(s)
    except ValueError:
        return float('nan')

def read_arm(d, s0, n):
    out = {'rows': 0, 'farm': 0, 'a1': 0, 'a1h1': 0, 'a1h1ok': 0, 'instok': 0, 'nonfin': 0, 'alt1': 0, 'hlt1': 0, 'landout': 0, 'landoutok': 0, 'gfarm': 0, 'lstar': 0.0,
           'surplus': 0.0, 'overlap': 0.0, 'capafter': 0.0, 'eaten': 0.0, 'need': 0.0, 'hasSs': None, 'oldRatioOk': 0, 'oldRows': 0, 'oldSum': 0.0, 'oldNeed': 0.0, 'seeds': 0}
    cols = ['ssFarmerSize', 'ssNeedInst', 'ssLstarInst', 'ssHhat', 'ssH', 'ssAlpha', 'ssEatenEngine', 'ssEatenInst', 'ssSurplusInst', 'ssOverlap', 'ssFarmCapAfter', 'ssFoodNeedEngine']
    lcol = 'ssLandInst'
    for k in range(s0, s0 + n):
        p = os.path.join(d, f'subst_s{k}.tsv')
        if not os.path.exists(p):
            continue
        out['seeds'] += 1
        for ix, r in rows(p):
            out['rows'] += 1
            has = 'ssAlpha' in ix
            if out['hasSs'] is None:
                out['hasSs'] = has
            if not has:
                sp = fnum(r[ix['subPopK']]); nd = fnum(r[ix['stapleNeedPerCapita']]); es = fnum(r[ix['engineSubOutputPerMonth']])
                if sp > 0 and nd > 0:
                    out['oldRows'] += 1; out['oldSum'] += es; out['oldNeed'] += sp * nd
                    if abs(es / (sp * nd) - 1.0) <= 1e-6:
                        out['oldRatioOk'] += 1
                continue
            v = {c: fnum(r[ix[c]]) for c in cols}
            if any(not math.isfinite(x) for x in v.values()):
                out['nonfin'] += 1
                continue
            if not (v['ssNeedInst'] > 0):
                continue
            out['farm'] += 1
            land1 = (fnum(r[ix[lcol]]) >= 1.0 - 1e-12) if lcol in ix else True
            instok = abs(v['ssEatenEngine'] - v['ssEatenInst']) <= 1e-6 * max(1.0, abs(v['ssEatenInst']))
            out['lstar'] += v['ssLstarInst']
            if not land1:
                out['landout'] += 1
                if instok: out['landoutok'] += 1
            a1 = v['ssAlpha'] >= 1.0 - 1e-12
            h1 = v['ssHhat'] >= 1.0 - 1e-12
            if a1: out['a1'] += 1
            else: out['alt1'] += 1
            if not h1: out['hlt1'] += 1
            if land1: out['gfarm'] += 1
            if a1 and h1 and land1:
                out['a1h1'] += 1
                if v['ssFoodNeedEngine'] > 0 and abs(v['ssEatenEngine'] / v['ssFoodNeedEngine'] - 1.0) <= 1e-6: out['a1h1ok'] += 1
            if land1 and instok: out['instok'] += 1
            out['surplus'] += v['ssSurplusInst']; out['overlap'] += v['ssOverlap']; out['capafter'] += v['ssFarmCapAfter']
            out['eaten'] += v['ssEatenEngine']; out['need'] += v['ssFoodNeedEngine']
    return out

def main():
    if len(sys.argv) < 2:
        print(__doc__ or 'usage: gate_ss.py ARM [BASE] [S0] [N]'); return 2
    arm = sys.argv[1]; base = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != '-' else None
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1; n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    a = read_arm(arm, s0, n)
    print(f'腕 {arm}・種 {s0}..{s0 + n - 1}（読めた種 {a["seeds"]}）・行 {a["rows"]}')
    fails = []
    if a['seeds'] == 0:
        print('判定: FAIL（subst_s の表が無い）'); return 1
    if not a['hasSs']:
        r = a['oldRatioOk'] / a['oldRows'] if a['oldRows'] else float('nan')
        mean = a['oldSum'] / a['oldNeed'] if a['oldNeed'] else float('nan')
        print(f'ss の列が無い盤面（旗 0 に当たる）：旧の列で〈食べた量÷必要〉が 1 の行の割合 {r:.4f}（{a["oldRatioOk"]}/{a["oldRows"]}）・和の比 {mean:.4f}')
        print('G1a FAIL（列なし）・G1b FAIL（列なし・旧の列の割合は上）・G1c FAIL（列なし）・G2 —')
        print('判定: FAIL'); return 1
    farm = a['farm']
    g1a = a['a1'] / farm if farm else float('nan')
    g1b = a['a1h1ok'] / a['a1h1'] if a['a1h1'] else float('nan')
    gf = a['gfarm']
    g1c = a['instok'] / gf if gf else float('nan')
    print(f'G1a α＝1 の行の割合 {g1a:.6f}（{a["a1"]}/{farm}・下限 0.90）')
    print(f'G1b 土地の逓減が 1 で α＝1 かつ ĥ＝1 の行で食べた量÷必要＝1 の割合 {g1b:.6f}（{a["a1h1ok"]}/{a["a1h1"]}・下限 0.99）')
    print(f'G1c 土地の逓減が 1 の行で計器とエンジンの食べた量の一致の割合 {g1c:.6f}（{a["instok"]}/{gf}・下限 0.99）')
    print(f'記録: 土地の逓減が 1 未満で母集合から外した行 {a["landout"]}・そのうち一致 {a["landoutok"]}・要る労働の和÷取った後の能力の和 {a["lstar"] / a["capafter"] if a["capafter"] else float("nan"):.6g}')
    print(f'G2 非有限の行 {a["nonfin"]}（上限 0）')
    if not (g1a >= 0.90): fails.append('G1a')
    if not (g1b >= 0.99): fails.append('G1b')
    if not (g1c >= 0.99): fails.append('G1c')
    if a['nonfin'] != 0: fails.append('G2')
    print(f'記録: α<1 の行 {a["alt1"]}・ĥ<1 の行 {a["hlt1"]}・余り F の和 {a["surplus"]:.6g}・食べた量の和÷必要の和 {a["eaten"] / a["need"] if a["need"] else float("nan"):.6f}')
    print(f'記録: 重なりの和 {a["overlap"]:.6g}・能力の和 {a["capafter"]:.6g}・比 {a["overlap"] / a["capafter"] if a["capafter"] else float("nan"):.6g}')
    if base:
        b = read_arm(base, s0, n)
        if b['seeds'] and not b['hasSs'] and b['oldNeed']:
            print(f'基線 {base}：旧の列の食べた量の和÷必要の和 {b["oldSum"] / b["oldNeed"]:.6f}（行 {b["oldRows"]}）')
        elif b['seeds'] and b['hasSs']:
            print(f'基線 {base}：重なりの和 {b["overlap"]:.6g}・比 {b["overlap"] / b["capafter"] if b["capafter"] else float("nan"):.6g}')
    print('判定: ' + ('PASS' if not fails else 'FAIL（' + '・'.join(fails) + '）'))
    return 0 if not fails else 1

if __name__ == '__main__':
    sys.exit(main())
