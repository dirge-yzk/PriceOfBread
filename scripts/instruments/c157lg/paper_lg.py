# (1457) c157lg 紙の台本：今の盤面（keep_1454/base_ins＝旗 0・m1454）で、未発見の国の線路の買い・機関車の運び手の接触・1913 年の線路を数える。
# python -X utf8 paper_lg.py <名=フォルダ>... [--seeds=1-10]
# 読む表：trnation_s（railGateFlag＝自国の発見・railTargetIndex）・trrail_s（boughtCapPerYear・railTrackEnd）・disccontact_s（機関車の行・運び手ごと）
import sys, csv, os, collections
csv.field_size_limit(10**9)
s0, s1 = 1, 10
args = []
for a in sys.argv[1:]:
    if a.startswith('--seeds='): s0, s1 = map(int, a.split('=')[1].split('-'))
    else: args.append(a)
def f(x):
    try: return float(x)
    except: return 0.0
def dec(y): return (y // 10) * 10
MAJ = ['イギリス', 'フランス', 'プロイセン', 'アメリカ', 'ロシア', '清', '日本']
for a in args:
    name, d = a.split('=', 1)
    print('=====', name, d, '種', s0, '-', s1)
    gate = {}                       # (seed,year,nation)->railGateFlag
    und = collections.Counter()     # decade->未発見の国×種×年
    kn = collections.Counter()
    for s in range(s0, s1 + 1):
        p = os.path.join(d, 'trnation_s%d.tsv' % s)
        if not os.path.exists(p): continue
        with open(p, encoding='utf-8') as fh:
            r = csv.DictReader(fh, delimiter='\t')
            for row in r:
                y = int(row['year']); gf = f(row['railGateFlag'])
                gate[(s, y, row['nation'])] = gf
                (kn if gf > 0 else und)[dec(y)] += 1
    bought = collections.defaultdict(float)   # (decade,gate)->boughtCapPerYear の和
    track = collections.defaultdict(float)    # (decade,gate)->railTrackEnd の和（その年の終わり）
    t1913 = 0.0; pr1913 = collections.defaultdict(float); undBuyRows = 0; undTrackRows = 0
    for s in range(s0, s1 + 1):
        p = os.path.join(d, 'trrail_s%d.tsv' % s)
        if not os.path.exists(p): continue
        with open(p, encoding='utf-8') as fh:
            r = csv.DictReader(fh, delimiter='\t')
            for row in r:
                y = int(row['year']); n = row['nation']; gf = gate.get((s, y, n), -1)
                b = f(row['boughtCapPerYear']); t = f(row['railTrackEnd'])
                bought[(dec(y), gf)] += b; track[(dec(y), gf)] += t
                if gf == 0 and b > 0: undBuyRows += 1
                if gf == 0 and t > 0: undTrackRows += 1
                if y == 1913:
                    t1913 += t
                    if n == 'プロイセン': pr1913[s] += t
    print('未発見の国（railGateFlag=0）の州×年で boughtCapPerYear>0 の行', undBuyRows, '・railTrackEnd>0 の行', undTrackRows)
    print('年代  未発見の国×種×年  発見済み  発見済みの boughtCap の和  発見済み 1 国年あたり  未発見の boughtCap の和  ×（未発見の国年）の上界〈推〉')
    for dc in range(1780, 1920, 10):
        kb = bought[(dc, 1.0)]; ub = bought[(dc, 0.0)]
        per = kb / kn[dc] if kn[dc] else 0.0
        print('%d  %6d  %6d  %14.1f  %10.2f  %12.1f  %14.1f' % (dc, und[dc], kn[dc], kb, per, ub, per * und[dc]))
    print('1913 年の RailTrack の和（全ての国・種の和）%.4g' % t1913)
    print('普の 1913 年の線路が 0 の種', sum(1 for s in range(s0, s1 + 1) if pr1913.get(s, 0.0) <= 0), '/', s1 - s0 + 1)
    # 接触（disccontact_s・機関車の行）
    cv = collections.defaultdict(float); cb = collections.defaultdict(set)
    for s in range(s0, s1 + 1):
        p = os.path.join(d, 'disccontact_s%d.tsv' % s)
        if not os.path.exists(p): continue
        with open(p, encoding='utf-8') as fh:
            r = csv.DictReader(fh, delimiter='\t')
            for row in r:
                if row['row'] != '機関車': continue
                y = int(row['year']); k = (dec(y), row['carrier'])
                cv[k] += f(row['valuePerQuarter']); cb[k].add((s, row['buyer']))
    print('機関車の行の接触の額（10 種の和）と買い手の国×種：年代 運び手=額(買い手)')
    for dc in range(1780, 1920, 10):
        cs = sorted({k[1] for k in cv if k[0] == dc})
        if cs: print(' ', dc, '  '.join('%s=%.4g(%d)' % (cr, cv[(dc, cr)], len(cb[(dc, cr)])) for cr in cs))
