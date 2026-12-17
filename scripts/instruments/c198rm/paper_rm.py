# (1662) c198rm の紙の台本：社会移動の物差し（アンカー）から閉じた上流（貴族・聖職者）を外す線の読み。
# 呼び方：python -I -X utf8 paper_rm.py <基線の生> [<腕の生>] [--seeds 1-10] [--out <ファイル>]
#   基線の生・腕の生＝計器つきの出力の ins（class_s・clsflow_s・merch_s・cons_s を読む）。腕を渡さなければ基線だけを読む。
#   種の起点は --seeds a-b（合流の S11 は 11-20）。
# 読むだけ・エンジンの関数を呼ばない。全て記録（門ではない＝門は単体の機構の試験と合流の止める線）。
import sys, os, csv, statistics, argparse

NATIONS = ['日本', 'フランス', 'イギリス', '清']
CAPS = ['江戸', 'パリ', 'ロンドン', '北京']
YEARS = [1783, 1800, 1830, 1860, 1880, 1900, 1930, 1949]
CLOSED = {0, 6}          # 貴族・聖職者（Model.cs の Closed の席＝class_s の group の closed）
CAPITALIST = 3
NEWCOLS = ['closedK', 'closedSavPerCap', 'openK', 'openAvgPerCap', 'capitalistK', 'capitalistSavPerCap',
           'capAnchorOld', 'capAnchorNew', 'capBelowFallOld', 'capBelowFallNew', 'capInsolventOld', 'capInsolventNew',
           'riseEligibleOld', 'riseEligibleNew']

def fnum(s):
    try:
        return float(s)
    except Exception:
        return float('nan')

def med(xs):
    xs = [x for x in xs if x == x]
    return statistics.median(xs) if xs else float('nan')

def g(x):
    return 'nan' if x != x else ('%.4g' % x)

def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield ix, row

def class_by_year(d, s):
    # 国×年×階級 → (size, savings)。年の最後の四半期の行（time が q で始まる行）を使う。
    out = {}
    p = os.path.join(d, 'class_s%d.tsv' % s)
    if not os.path.exists(p):
        return out
    for ix, row in rows(p):
        if not row[ix['time']].startswith('q') and row[ix['time']] != 'open':
            continue
        n = row[ix['nation']]
        if n not in NATIONS and n != '*':
            pass
        y = int(row[ix['year']]); c = int(row[ix['classId']])
        out[(n, y, c)] = (fnum(row[ix['sizeK']]), fnum(row[ix['savingsStock']]))
    return out

def clsflow_sum(d, s):
    # 国×階級 の fallOutK（上流の転落）・riseOutK の全期間の和
    out = {}
    p = os.path.join(d, 'clsflow_s%d.tsv' % s)
    if not os.path.exists(p):
        return out
    for ix, row in rows(p):
        if 'phase' in ix and row[ix['phase']] == '1': continue   # (1946) 助走の行は数えない
        k = (row[ix['nation']], int(row[ix['classId']]))
        a = out.setdefault(k, [0.0, 0.0])
        v = fnum(row[ix['fallOutK']]); a[0] += v if v == v else 0
        v = fnum(row[ix['riseOutK']]); a[1] += v if v == v else 0
    return out

def merch_caps(d, s):
    out = {}
    newsum = {'rows': 0, 'insOld': 0, 'insNew': 0, 'belowOld': 0, 'belowNew': 0, 'riseOld': 0, 'riseNew': 0}
    p = os.path.join(d, 'merch_s%d.tsv' % s)
    if not os.path.exists(p):
        return out, None
    has_new = None
    for ix, row in rows(p):
        if has_new is None:
            has_new = all(k in ix for k in NEWCOLS)
        if has_new:
            if fnum(row[ix['capitalistK']]) > 1e-9:
                newsum['rows'] += 1
                newsum['insOld'] += fnum(row[ix['capInsolventOld']]) > 0.5
                newsum['insNew'] += fnum(row[ix['capInsolventNew']]) > 0.5
                newsum['belowOld'] += fnum(row[ix['capBelowFallOld']]) > 0.5
                newsum['belowNew'] += fnum(row[ix['capBelowFallNew']]) > 0.5
            newsum['riseOld'] += fnum(row[ix['riseEligibleOld']])
            newsum['riseNew'] += fnum(row[ix['riseEligibleNew']])
        reg = row[ix['region']]
        if reg not in CAPS:
            continue
        y = int(row[ix['year']])
        if y not in YEARS:
            continue
        rec = {'avgPerCap': fnum(row[ix['avgPerCap']]), 'popK': fnum(row[ix['popK']])}
        if has_new:
            for k in NEWCOLS:
                rec[k] = fnum(row[ix[k]])
        out[(reg, y)] = rec   # 年の最後の四半期が残る
    return out, (newsum if has_new else None)

def cons_caps(d, s):
    out = {}
    p = os.path.join(d, 'cons_s%d.tsv' % s)
    if not os.path.exists(p):
        return out
    for ix, row in rows(p):
        reg = row[ix['region']]
        if reg not in CAPS:
            continue
        y = int(row[ix['year']])
        k = fnum(row[ix['investorSizeK']]); sv = fnum(row[ix['investorSavingsStock']]); e = fnum(row[ix['investorEarnedPerMonth']])
        out[(reg, y)] = (k, sv, e)
    return out

def clsflow_cols(d, s, cols):
    # (1662) 反証役の低への答え：国×階級 の任意の列の全期間の和
    out = {}
    p = os.path.join(d, 'clsflow_s%d.tsv' % s)
    if not os.path.exists(p):
        return out
    for ix, row in rows(p):
        if 'phase' in ix and row[ix['phase']] == '1': continue   # (1946) 助走の行は数えない
        k = (row[ix['nation']], int(row[ix['classId']]))
        a = out.setdefault(k, [0.0] * len(cols))
        for i, c in enumerate(cols):
            v = fnum(row[ix[c]]); a[i] += v if v == v else 0
    return out

MERCHANT, ARTISAN, CLERGY = 10, 11, 6
MA_COLS = ['pettyOutK', 'riseOutK', 'midFallOutK', 'clergyExitOutK', 'fallOutK']

def section_ma(base_cls, arm_cls, base, arm, seeds, w):
    # (1662) 商人と職人の 1949 年の数（class_s sizeK）・小営業の入口（全階級の pettyOutK の和）・商人と職人の資本家への昇格（riseOutK）と中流の転落（midFallOutK）・聖職者の離脱と転落（clergyExitOutK・fallOutK）＝全期間の和・種の中央
    w('## 記録：商人と職人の数（1949 sizeK）と小営業の入口・昇格・中流の転落・聖職者の離脱と転落（clsflow 全期間の和・種の中央）')
    w('国	腕	商人 1949	職人 1949	小営業の入口(全階級 pettyOut)	商人 riseOut	職人 riseOut	商人 midFallOut	職人 midFallOut	聖職者 clergyExitOut	聖職者 fallOut')
    for label, cls, d in (('基線', base_cls, base), ('腕', arm_cls, arm)):
        if not cls or not d:
            continue
        fl = [clsflow_cols(d, s, MA_COLS) for s in seeds]
        for n in NATIONS:
            def sz(c):
                return med([cb.get((n, 1949, c), (float('nan'),))[0] for cb in cls])
            def f(c, i):
                return med([x.get((n, c), [float('nan')] * len(MA_COLS))[i] for x in fl])
            petty = med([sum(v[0] for k, v in x.items() if k[0] == n) for x in fl])
            w('	'.join([n, label, g(sz(MERCHANT)), g(sz(ARTISAN)), g(petty), g(f(MERCHANT, 1)), g(f(ARTISAN, 1)), g(f(MERCHANT, 2)), g(f(ARTISAN, 2)), g(f(CLERGY, 3)), g(f(CLERGY, 4))]))

def section_class(label, d, seeds, w):
    w('## %s：国の階級の貯蓄（class_s の sizeK・savingsStock・年の最後の行・種の中央）' % label)
    w('国\t年\t貴族/単位\t聖職者/単位\t全体の平均/単位\t閉じた上流を除く平均/単位\t全体÷除く\t資本家/単位\t資本家の数(sizeK)')
    per = [class_by_year(d, s) for s in seeds]
    for n in NATIONS:
        for y in YEARS:
            vals = {k: [] for k in ('nob', 'cle', 'all', 'open', 'ratio', 'cap', 'capk')}
            for cb in per:
                cls = {c: cb.get((n, y, c)) for c in range(13)}
                if not any(cls.values()):
                    continue
                sz = sum(v[0] for v in cls.values() if v); sv = sum(max(0, v[1]) for v in cls.values() if v)
                osz = sum(v[0] for c, v in cls.items() if v and c not in CLOSED); osv = sum(max(0, v[1]) for c, v in cls.items() if v and c not in CLOSED)
                def pc(c):
                    v = cls.get(c)
                    return v[1] / v[0] if v and v[0] > 1e-12 else float('nan')
                vals['nob'].append(pc(0)); vals['cle'].append(pc(6))
                a = sv / sz if sz > 0 else float('nan'); o = osv / osz if osz > 0 else float('nan')
                vals['all'].append(a); vals['open'].append(o); vals['ratio'].append(a / o if o > 0 else float('nan'))
                vals['cap'].append(pc(CAPITALIST)); vals['capk'].append(cls[CAPITALIST][0] if cls.get(CAPITALIST) else float('nan'))
            w('\t'.join([n, str(y)] + [g(med(vals[k])) for k in ('nob', 'cle', 'all', 'open', 'ratio', 'cap', 'capk')]))
    return per

def section_caps(label, d, seeds, w):
    w('## %s：首都州（merch_s の avgPerCap・cons_s の投資家〔1823 年まで〕・種の中央）' % label)
    w('州\t年\t州の平均/単位(avgPerCap)\t旧の破産の線の資産の項(0.1×0.7×平均)\t資本家/単位(cons)\t資本家の年所得/単位(cons)\t資本家÷旧の破産の線(cons の年だけ)')
    mc = []; news = []
    for s in seeds:
        m, ns = merch_caps(d, s); mc.append(m); news.append(ns)
    cc = [cons_caps(d, s) for s in seeds]
    for reg in CAPS:
        for y in YEARS:
            av = med([m[(reg, y)]['avgPerCap'] for m in mc if (reg, y) in m])
            line_asset = 0.1 * 0.7 * av
            cpc = []; inc = []; ratio = []
            for i, cdict in enumerate(cc):
                if (reg, y) not in cdict or (reg, y) not in mc[i]:
                    continue
                k, sv, e = cdict[(reg, y)]
                if k > 1e-12:
                    p = sv / k; ann = 12 * max(0, e) / k
                    anchor = 0.7 * mc[i][(reg, y)]['avgPerCap'] + 0.3 * ann
                    cpc.append(p); inc.append(ann); ratio.append(p / (0.1 * anchor) if anchor > 0 else float('nan'))
            w('\t'.join([reg, str(y), g(av), g(line_asset), g(med(cpc)), g(med(inc)), g(med(ratio))]))
    return mc, news

def section_new(label, mc, news, w):
    if not any(news):
        w('## %s：新しい列（merch_s の末尾 %d 列）が無い＝旗の器の前の木の生（記録なし）' % (label, len(NEWCOLS)))
        return
    w('## %s：首都州の旧と新の物差し（merch_s の末尾の列・同じ盤面・種の中央）' % label)
    w('州\t年\t' + '\t'.join(NEWCOLS))
    for reg in CAPS:
        for y in YEARS:
            w('\t'.join([reg, str(y)] + [g(med([m[(reg, y)][k] for m in mc if (reg, y) in m and k in m[(reg, y)]])) for k in NEWCOLS]))
    w('## %s：全ての州×四半期の数（種の和）' % label)
    tot = {k: sum(ns[k] for ns in news if ns) for k in news[[i for i, x in enumerate(news) if x][0]]}
    w('資本家のいる州×四半期\t%d\t破産の線の下（旧）\t%d\t（新）\t%d\t転落の線の下（旧）\t%d\t（新）\t%d\t昇格に届く POP（旧）\t%d\t（新）\t%d' % (
        tot['rows'], tot['insOld'], tot['insNew'], tot['belowOld'], tot['belowNew'], tot['riseOld'], tot['riseNew']))

def section_compare(base_cls, arm_cls, base_flow, arm_flow, w):
    w('## 予言の記録：1949 年の資本家の数（sizeK・種の中央）と上流の転落の全期間の和（clsflow fallOutK・種の中央）')
    w('国\t資本家 基線\t資本家 腕\t腕÷基線\t貴族の転落 基線\t腕\t聖職者の転落 基線\t腕\t資本家の転落 基線\t腕')
    allnat = sorted({k[0] for cb in base_cls for k in cb} | {k[0] for cb in (arm_cls or []) for k in cb})
    for n in allnat:
        b = med([cb.get((n, 1949, CAPITALIST), (float('nan'),))[0] for cb in base_cls])
        a = med([cb.get((n, 1949, CAPITALIST), (float('nan'),))[0] for cb in arm_cls]) if arm_cls else float('nan')
        def fl(flows, c):
            return med([f.get((n, c), [float('nan')])[0] for f in flows]) if flows else float('nan')
        w('\t'.join([n, g(b), g(a), g(a / b if b == b and b > 0 else float('nan')), g(fl(base_flow, 0)), g(fl(arm_flow, 0)), g(fl(base_flow, 6)), g(fl(arm_flow, 6)), g(fl(base_flow, 3)), g(fl(arm_flow, 3))]))

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('base'); ap.add_argument('arm', nargs='?')
    ap.add_argument('--seeds', default='1-10'); ap.add_argument('--out')
    a = ap.parse_args()
    lo, hi = (int(x) for x in a.seeds.split('-'))
    seeds = list(range(lo, hi + 1))
    lines = []
    w = lines.append
    w('# paper_rm.py 基線=%s 腕=%s 種=%s' % (a.base, a.arm or '-', a.seeds))
    bc = section_class('基線', a.base, seeds, w)
    bmc, bnews = section_caps('基線', a.base, seeds, w)
    section_new('基線', bmc, bnews, w)
    bf = [clsflow_sum(a.base, s) for s in seeds]
    ac = af = None
    if a.arm:
        ac = section_class('腕', a.arm, seeds, w)
        amc, anews = section_caps('腕', a.arm, seeds, w)
        section_new('腕', amc, anews, w)
        af = [clsflow_sum(a.arm, s) for s in seeds]
    section_compare(bc, ac, bf, af, w)
    section_ma(bc, ac, a.base, a.arm, seeds, w)
    text = '\n'.join(lines) + '\n'
    if a.out:
        with open(a.out, 'wb') as f:
            f.write(text.encode('utf-8'))
    sys.stdout.write(text)

if __name__ == '__main__':
    main()
