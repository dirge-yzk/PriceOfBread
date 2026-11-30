# (1466) c158ro 腕 B の記録（門ではない）：旗 1（運行＝線路×TransportDecay×機関車の発見）と基線（旗 0）を、
#   nationgood（石炭・高度労働力・労働力の需要の量と値段）と spend（インフラ保守・送電網の投資家の支出）で、国×年の 10 種の中央に並べる。
#   追記 2：1820〜1850 年の国別の行（清・朝鮮・露・マラータ・英）と、紙の比を 30（TransportCapPerUnit）で割った分解は paper_ro.txt と並べて読む。
#   エンジンの関数は呼ばない。使い方: python rec_ro.py B=<腕の ins> M=<基線の ins> [N1=<ヌル腕>] [N2=<ヌル腕>] [PICK=石炭,高度労働力,労働力,セメント]
#   財は名前で引き、instr.good_id で名前が財の表にあるかを確かめる（財の番号を書かない＝GoodIdGuardTests）。
import sys, os, statistics as st
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import instr
args = dict(a.split('=', 1) for a in sys.argv[1:])
PICK = args.pop('PICK', '石炭,高度労働力,労働力,セメント').split(',')
for _n in PICK: instr.good_id(_n)   # 名前が財の表に無ければ止まる
NATS = ['イギリス', 'プロイセン', 'アメリカ', 'ロシア', '日本', '清', '朝鮮', 'マラータ同盟', 'フランス']
YEARS = [1820, 1830, 1840, 1850, 1870, 1913]

def seeds(d, pre):
    return sorted(int(f[len(pre) + 2:-4]) for f in os.listdir(d) if f.startswith(pre + '_s') and f.endswith('.tsv'))

def fl(x):
    try: return float(x)
    except ValueError: return float('nan')

def load_ng(d):
    out = {}   # (seed, year, nation, good) -> (demand, price)
    wld = {}   # (seed, year, good) -> world demand
    for s in seeds(d, 'nationgood'):
        with open(os.path.join(d, 'nationgood_s%d.tsv' % s), encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for l in f:
                r = l.rstrip('\n').split('\t')
                g = r[ix['good']]
                if g not in PICK: continue
                y = int(r[ix['year']])
                if y not in YEARS: continue
                dq = fl(r[ix['demandQty']]); px = fl(r[ix['priceMeanGold']])
                out[(s, y, r[ix['nation']], g)] = (dq, px)
                if dq == dq: wld[(s, y, g)] = wld.get((s, y, g), 0.0) + dq
    return out, wld

def load_spend(d):
    out = {}   # (seed, bucket, nation, name) -> pay
    for s in seeds(d, 'spend'):
        with open(os.path.join(d, 'spend_s%d.tsv' % s), encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for l in f:
                r = l.rstrip('\n').split('\t')
                if r[ix['kind']] != 'extra': continue
                nm = r[ix['slotName']]
                if nm not in ('インフラ保守', '送電網'): continue
                k = (s, r[ix['bucket']] + ':' + r[ix['firstQuarter']] + '-' + r[ix['lastQuarter']], r[ix['nation']], nm)
                out[k] = out.get(k, 0.0) + fl(r[ix['payPerMonth']])
    return out

def med(v):
    v = [x for x in v if x == x]
    return st.median(v) if v else float('nan')

def dv(a, b): return a / b if b and b == b and a == a else float('nan')

sets = {k: load_ng(v) for k, v in args.items()}
S = sorted({k[0] for k in sets['B'][0]})
print('# 腕と基線の種', S, '・表＝nationgood（年の行）・10 種の中央・比＝B÷M')
print('# 世界の需要の和（61 国）')
print('year\tgood\t' + '\t'.join('%s_med' % k for k in sets) + '\tB/M')
for y in YEARS:
    for g in PICK:
        m = {k: med([sets[k][1].get((s, y, g), float('nan')) for s in S]) for k in sets}
        print('%d\t%s\t%s\t%.4f' % (y, g, '\t'.join('%.6g' % m[k] for k in sets), dv(m['B'], m['M'])))
print('# 国×年：需要の量と値段（priceMeanGold）')
print('nation\tyear\tgood\tdemandB\tdemandM\tB/M\tpriceB\tpriceM\tpB/pM' + ''.join('\tdemand%s\tprice%s' % (k, k) for k in sets if k not in ('B', 'M')))
for n in NATS:
    for y in YEARS:
        for g in PICK:
            row = {}
            for k in sets:
                row[k] = (med([sets[k][0].get((s, y, n, g), (float('nan'),) * 2)[0] for s in S]),
                          med([sets[k][0].get((s, y, n, g), (float('nan'),) * 2)[1] for s in S]))
            ex = ''.join('\t%.6g\t%.6g' % row[k] for k in sets if k not in ('B', 'M'))
            print('%s\t%d\t%s\t%.6g\t%.6g\t%.4f\t%.6g\t%.6g\t%.4f%s' % (n, y, g, row['B'][0], row['M'][0], dv(row['B'][0], row['M'][0]),
                                                           row['B'][1], row['M'][1], dv(row['B'][1], row['M'][1]), ex))
sp = {k: load_spend(args[k]) for k in ('B', 'M')}
print('# 投資家の支出（spend の extra・月あたり・10 種の中央）：インフラ保守（旗 0＝セメント＋石炭＋運行要員・旗 1 も同じ和）と送電網')
bk = sorted({k[1] for k in sp['B']} | {k[1] for k in sp['M']}, key=lambda b: int(b.split(':')[0]))
print('nation\tbucket\tname\tB\tM\tB/M')
for n in NATS:
    for b in bk:
        for nm in ('インフラ保守', '送電網'):
            vb = med([sp['B'].get((s, b, n, nm), 0.0) for s in S]); vm = med([sp['M'].get((s, b, n, nm), 0.0) for s in S])
            if vb == 0 and vm == 0: continue
            print('%s\t%s\t%s\t%.6g\t%.6g\t%.4f' % (n, b, nm, vb, vm, dv(vb, vm)))
tot = {k: {} for k in sp}
for k in sp:
    for (s, b, n, nm), v in sp[k].items(): tot[k][(s, b, nm)] = tot[k].get((s, b, nm), 0.0) + v
print('# 世界（挙げた国の pickedFlag に関わらず spend に出た国の和）')
for b in bk:
    for nm in ('インフラ保守', '送電網'):
        vb = med([tot['B'].get((s, b, nm), 0.0) for s in S]); vm = med([tot['M'].get((s, b, nm), 0.0) for s in S])
        print('世界\t%s\t%s\t%.6g\t%.6g\t%.4f' % (b, nm, vb, vm, dv(vb, vm)))
