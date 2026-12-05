# (1446) 合流：c155ha2/ha2_gate.py の写し（種の起点 SB だけ足した・門は同じ）
# (1443) c155ha2 腕 B の門と記録の読み手（生の region_s・migcap_s を読むだけ・エンジンと係数を読まない）。
#   使い方: python ha2_gate.py <腕の ins> <基線の ins> [種の数=10]
# 門（作る物の大きさの下限＝桁の線・★(1425)）：種ごとに ①国内の移民の和（region_s の migrationInKPerQuarter）②越境の移民の和（region_s の crossBorderInKPerQuarter）が基線の同じ種の 1/10 以上。
# 記録：domCap の最大・上限が律速した行（国内・越境）・越境の上限÷(3×国内の上限) の 1 以下の行の割合・見張りの州の国内の流入と越境の流出（半世紀ごと）・米 1850〜1913 年の越境の受け入れ。
import sys, collections, os
SB = int(os.environ.get("SB", "1"))   # (1446) S11 は 11
arm = sys.argv[1].rstrip('/') + '/'; base = sys.argv[2].rstrip('/') + '/'; n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
WATCH = [('イギリス', 'ロンドン'), ('イギリス', 'マンチェスター'), ('アメリカ', 'ニューヨーク'), ('アメリカ', '西部'), ('アメリカ', 'セントポール'), ('イギリス', 'フォートウィリアム')]

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            a = line.rstrip('\n').split('\t')
            if len(a) == len(h): yield ix, a

def region_read(d, s):
    dom = xin = us = 0.0; bad = 0; watch = collections.defaultdict(lambda: [0.0, 0.0, 0.0])
    for ix, a in rows(d + f'region_s{s}.tsv'):
        try:
            mi = float(a[ix['migrationInKPerQuarter']]); xi = float(a[ix['crossBorderInKPerQuarter']]); xo = float(a[ix['crossBorderOutKPerQuarter']]); y = int(a[ix['year']])
        except ValueError: bad += 1; continue
        if not (mi == mi and xi == xi): bad += 1; continue
        dom += mi; xin += xi
        nat = a[ix['nation']]; reg = a[ix['region']]
        if nat == 'アメリカ' and 1850 <= y <= 1913: us += xi
        if (nat, reg) in WATCH:
            w = watch[(nat, reg, y // 50 * 50)]; w[0] += mi; w[1] += xo; w[2] += xi
    return dom, xin, us, watch, bad

def migcap_read(d, s):
    r = dict(dmax=0.0, dmaxAt=None, dbind=0, drows=0, xbind=0, xrows=0, xle=0)
    try:
        for ix, a in rows(d + f'migcap_s{s}.tsv'):
            try:
                dp = float(a[ix['domPlanNewKPerMonth']]); dc = float(a[ix['domCapKPerMonth']])
                xp = float(a[ix['xbPlanNewKPerQuarter']]); xc = float(a[ix['xbCapKPerQuarter']])
            except ValueError: continue
            if dc > r['dmax']: r['dmax'] = dc; r['dmaxAt'] = (a[ix['year']], a[ix['nation']], a[ix['region']], a[ix['populationK']])
            if dp > 0: r['drows'] += 1; r['dbind'] += dp > dc
            if xp > 0:
                r['xrows'] += 1; r['xbind'] += xp > xc
                if xc > 0 and dc > 0: r['xle'] += xc <= 3 * dc
    except FileNotFoundError: return None
    return r

fail = 0
print('== 門（下限）：種 | 国内 腕 基線 腕÷基線 | 越境 腕 基線 腕÷基線 | 判定（両方 ≧0.1）')
info = {}
for s in range(SB, SB + n):
    da, xa, ua, wa, ba = region_read(arm, s); db, xb, ub, wb, bb = region_read(base, s)
    rd = da / db if db > 0 else float('nan'); rx = xa / xb if xb > 0 else float('nan')
    ok = rd >= 0.1 and rx >= 0.1
    fail += not ok
    print(s, '|', round(da), round(db), round(rd, 3), '|', round(xa), round(xb), round(rx, 3), '|', 'OK' if ok else '★落ちた', f'非数の行 腕{ba} 基線{bb}')
    info[s] = (ua, ub, wa, wb)
print('門の判定:', '通った' if fail == 0 else f'落ちた {fail} 種')
print('== 記録：migcap（種 | 腕 domCap の最大(年 国 州 人口) 国内の律速/計画 越境の律速/計画 越境≦3×国内の行 | 基線 同じ）')
for s in range(SB, SB + n):
    A = migcap_read(arm, s); B = migcap_read(base, s)
    f = lambda r: 'na' if r is None else f"{r['dmax']:.3g}{r['dmaxAt']} {r['dbind']}/{r['drows']} {r['xbind']}/{r['xrows']} {r['xle']}"
    print(s, '|', f(A), '|', f(B))
print('== 記録：米 1850〜1913 年の越境の受け入れ（千人・史実 約 30,000）：種 腕 基線')
for s in range(SB, SB + n): print(s, round(info[s][0], 3), round(info[s][1], 3))
print('== 記録：見張りの州（半世紀ごと・千人の和）：種 国 州 半世紀 | 腕 国内の流入 越境の流出 越境の流入 | 基線 同じ')
for s in range(SB, SB + n):
    wa, wb = info[s][2], info[s][3]
    for k in sorted(set(wa) | set(wb)):
        A = wa.get(k, [0, 0, 0]); B = wb.get(k, [0, 0, 0])
        print(s, *k, '|', *[round(x, 1) for x in A], '|', *[round(x, 1) for x in B])
sys.exit(1 if fail else 0)
