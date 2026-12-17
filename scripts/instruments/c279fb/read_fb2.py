# (1957) c279fb 線 3 の 2 回目〈工事中の錠・端数の向き〉の紙の台本（読むだけ・(1953) read_fb.py の写しに記録の行を足した）。
# 使い方: python -I -X utf8 read_fb.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
#   生のフォルダは計器の表 fslot_s<種>.tsv・aib_s<種>.tsv・treasledger_s<種>.tsv を持つ（INS=1 の ins）。
# 出す物（基線と腕を同じ台本で数える）:
#   (a) 国営の建設の支出（treasledger の FactoryBuild の符号を返した額）の 10 年の和・全種と全ての国の和。門＝基線が正の 10 年ごとに 腕÷基線 が 0.1〜10 の内。
#   (b) 国営の席の和（fslot の builtScaleSum を州で足す）の四半期の平均・腕÷基線（予言＝記録）。
#   (c) 国営の席の割合（builtScaleSum÷scaleSum の世界の和・1900 年以後の平均）（予言＝記録）。
#   (d) 国×四半期の国営の席の和の最大（国×財の棟数の保守側の上界の元）と N の上界＝最大÷99。
#   (e) aib の startedCount の和と startedOutlayPerMonth の平均（予言＝記録）。
#   (f) aib の右端の列 stateUnitsMaxNG（腕だけにある時）の最大（記録・99 以下が予言）。
#   (g) aib の pendBuildingCount（待ちのある工事中の国営の作り手・四半期の初日の AI の入口）の和（基線と腕）。
#   (h) 腕だけ：aib の右端 raiseInBuildCount（工事中の作り手の目標を上げた回）・stateProdCount と stateProdBuildingCount（入口の国営の作り手と、そのうち工事中）の比。
import sys, os, csv
csv.field_size_limit(1 << 30)

def rows(path):
    with open(path, 'r', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield ix, row

def num(x):
    try:
        v = float(x)
        return v
    except Exception:
        return None

def read(d, s0, ns):
    out = {'fb_dec': {}, 'seat_q': {}, 'scale_q': {}, 'natq': {}, 'started': 0.0, 'outlay': [], 'umax': None, 'seeds': 0, 'pendB': 0.0, 'raise': None, 'sp': 0.0, 'spb': 0.0}
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'treasledger_s{s}.tsv')
        if not os.path.exists(p):
            continue
        out['seeds'] += 1
        for ix, r in rows(p):
            if r[ix['item']] != 'FactoryBuild':
                continue
            y = int(r[ix['year']]); v = num(r[ix['value']])
            if v is None:
                continue
            dec = y // 10 * 10
            out['fb_dec'][dec] = out['fb_dec'].get(dec, 0.0) - v
        natq = {}
        pf = os.path.join(d, f'fslot_s{s}.tsv')
        for ix, r in (rows(pf) if os.path.exists(pf) else []):
            y = int(r[ix['year']]); q = r[ix['quarter']]
            b = num(r[ix['builtScaleSum']]); sc = num(r[ix['scaleSum']])
            if b is None or sc is None:
                continue
            k = (s, q)
            out['seat_q'][k] = out['seat_q'].get(k, 0.0) + b
            out['scale_q'][k] = (out['scale_q'].get(k, (0.0, y))[0] + sc, y)
            nk = (q, r[ix['nation']])
            natq[nk] = natq.get(nk, 0.0) + b
        if natq:
            out['natq'][s] = max(natq.values())
        for ix, r in rows(os.path.join(d, f'aib_s{s}.tsv')):
            v = num(r[ix['startedCount']])
            if v is not None:
                out['started'] += v
            o = num(r[ix['startedOutlayPerMonth']])
            if o is not None:
                out['outlay'].append(o)
            v = num(r[ix['pendBuildingCount']]) if 'pendBuildingCount' in ix else None
            if v is not None:
                out['pendB'] += v
            if 'raiseInBuildCount' in ix:
                v = num(r[ix['raiseInBuildCount']]); out['raise'] = (out['raise'] or 0.0) + (v or 0.0)
                out['sp'] += num(r[ix['stateProdCount']]) or 0.0; out['spb'] += num(r[ix['stateProdBuildingCount']]) or 0.0
            if 'stateUnitsMaxNG' in ix:
                u = num(r[ix['stateUnitsMaxNG']])
                if u is not None and (out['umax'] is None or u > out['umax']):
                    out['umax'] = u
    return out

def mean(a):
    return sum(a) / len(a) if a else float('nan')

def summary(o):
    seat = mean(list(o['seat_q'].values()))
    share_n = 0.0; share_d = 0.0
    for k, (sc, y) in o['scale_q'].items():
        if y >= 1900:
            share_n += o['seat_q'][k]; share_d += sc
    return seat, (share_n / share_d if share_d > 0 else float('nan'))

def main():
    base, arm = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    B = read(base, s0, ns); A = read(arm, s0, ns)
    print(f'seeds base={B["seeds"]} arm={A["seeds"]} from={s0}')
    bad = 0
    print('decade\tbaseFactoryBuild\tarmFactoryBuild\tratio\tgate')
    for dec in sorted(set(B['fb_dec']) | set(A['fb_dec'])):
        b = B['fb_dec'].get(dec, 0.0); a = A['fb_dec'].get(dec, 0.0)
        if b > 0:
            r = a / b
            ok = 0.1 <= r <= 10.0
            bad += 0 if ok else 1
            print(f'{dec}\t{b:.6g}\t{a:.6g}\t{r:.4g}\t{"ok" if ok else "NG"}')
        else:
            print(f'{dec}\t{b:.6g}\t{a:.6g}\tnan\trecord')
    tb = sum(B['fb_dec'].values()); ta = sum(A['fb_dec'].values())
    print(f'allFactoryBuild\t{tb:.6g}\t{ta:.6g}\t{(ta / tb if tb > 0 else float("nan")):.4g}')
    bs, bsh = summary(B); as_, ash = summary(A)
    print(f'stateSeatMeanPerSeedQuarter\t{bs:.6g}\t{as_:.6g}\t{(as_ / bs if bs > 0 else float("nan")):.4g}')
    print(f'stateSeatShare1900on\t{bsh:.4g}\t{ash:.4g}')
    bm = max(B['natq'].values()) if B['natq'] else float('nan'); am = max(A['natq'].values()) if A['natq'] else float('nan')
    print(f'natQuarterStateSeatMax\t{bm:.6g}\t{am:.6g}\tNupper(base)={bm / 99:.6g}')
    print(f'natQuarterStateSeatMaxBySeed\t' + ' '.join(f'{s}:{v:.4g}' for s, v in sorted(B['natq'].items())))
    print(f'startedCount\t{B["started"]:.6g}\t{A["started"]:.6g}')
    print(f'startedOutlayPerMonthMean\t{mean(B["outlay"]):.6g}\t{mean(A["outlay"]):.6g}')
    print(f'stateUnitsMaxNG(arm)\t{A["umax"]}')
    print(f'pendBuildingCount\t{B["pendB"]:.6g}\t{A["pendB"]:.6g}\t{(A["pendB"] / B["pendB"] if B["pendB"] > 0 else float("nan")):.4g}')
    print(f'raiseInBuildCount(arm)\t{A["raise"]}')
    print(f'stateProdBuildingShare(arm)\t{(A["spb"] / A["sp"] if A["sp"] > 0 else float("nan")):.4g}\tstateProd={A["sp"]:.6g}\tbuilding={A["spb"]:.6g}')
    print(f'GATE_FACTORYBUILD\t{"PASS" if bad == 0 and A["seeds"] == B["seeds"] and A["seeds"] > 0 else "FAIL"}\tbadDecades={bad}')

main()
