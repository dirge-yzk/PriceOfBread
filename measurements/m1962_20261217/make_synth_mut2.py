"""(1962) 合成の入力を作り an_i1.py を通し、(b) の比を台本が自分の式で数えた期待値と突き合わせる台本（(1958) の make_synth.py を、行の恒等を守る盤面で作り直した物）。
  python -I -X utf8 make_synth.py <作業フォルダ> [--mut]   --mut＝天井を行の gain に戻した突然変異（赤＝終了コード 1 になるはず）
行の恒等：gainWithTechMean＝GAIN0÷sat²（エンジンの形）・hurdleMean＝0.7＋1.5×クラウディング−0.05×過熱・netReturnMean＝gain−hurdle。
期待値は an_i1.py の関数を呼ばず、ここで行の中央値から数える。突き合わせは側車 t_stage0_b.tsv（repr）と 1e-9。"""
import sys, os, subprocess, statistics
HERE = r'D:/PoB_work/wt_c280gc/measurements/m1962_20261217'
W = sys.argv[1]; MUT = '--mut' in sys.argv
os.makedirs(W, exist_ok=True)
head = open(os.path.join(HERE, 'synth_cons_header.txt'), encoding='utf-8').read().rstrip('\n').split('\t')
NAT = ['イギリス', 'フランス', 'ネーデルラント', 'ポルトガル']
HURDLE0, SPEED, PERCON, GAIN0, CROWD_W, HEAT_W = 0.7, 0.012, 0.01, 1.2, 1.5, 0.05
# 州の型：(sat, クラウディング, 過熱)。過熱の州で hurdle<0.7＝比が 1 を超える（上の端は過熱 1.5 の 0.075÷0.5＝15%）
def types(ni):
    return [(1.0, 0.0, 0.0), (1.1, 0.02, 0.0), (1.0, 0.0, 0.5 * (ni + 1) if ni < 3 else 1.5), (1.2, 0.0, 0.0)]
QS = {'Q5-40': (5, 6, 7), 'Q41-160': (45, 46, 47)}
rows = []; exp = {}
for ni, n in enumerate(NAT):
    for ti, (sat, crowd, heat) in enumerate(types(ni)):
        reg = f'R{ni}{ti}'
        gain = GAIN0 / (sat * sat)
        hurdle = HURDLE0 + CROWD_W * crowd - HEAT_W * heat
        net = gain - hurdle
        units = SPEED * max(net, 0) / PERCON
        for win, qs in QS.items():
            e = exp.setdefault((win, n), {'net': [], 'hur': [], 'low': [], 'units': []})
            for q in qs:
                e['net'].append(max(0.0, net) / (GAIN0 - HURDLE0)); e['hur'].append((HURDLE0 + CROWD_W * crowd + HEAT_W * heat) / HURDLE0)
                e['low'].append(1.0 if hurdle < HURDLE0 else 0.0); e['units'].append(units / (SPEED * (GAIN0 - HURDLE0) / PERCON))
                r = dict.fromkeys(head, '0')
                r.update(quarter=str(q), year=str(1783 + q // 4), nation=n, region=reg, tier='Core', activeFlag='1', populationK='500',
                         termMonthsCount='3', desiringMonthsCount='3', gainWithTechMean=repr(gain), satMean=repr(sat), crowdingPremiumMean=repr(crowd),
                         financialHeatMean=repr(heat), hurdleMean=repr(hurdle), netReturnMean=repr(net), absorbFactorMean='1', desiredUnitsMean=repr(units),
                         unitMoneyMean='100', desiredMoneyPerMonth=repr(units * 100), plannedMoneyPerMonth='1', budgetMoneyPerMonth='1', paidPerMonth='1',
                         investorEarnedPerMonth='1000')
                rows.append('\t'.join(r[h] for h in head))
open(os.path.join(W, 'cons_s1.tsv'), 'w', encoding='utf-8', newline='\n').write('\t'.join(head) + '\n' + '\n'.join(rows) + '\n')
with open(os.path.join(W, 'nation_s1.tsv'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('quarter\tnation\tearnedTotalPerMonth\n')
    for n in NAT:
        for q in range(4, 160):
            f.write(f'{q}\t{n}\t1000000\n')
script = os.path.join(HERE, '..', '..', 'scripts', 'instruments', 'i1', 'an_i1.py')
if MUT:
    src = open(script, encoding='utf-8').read()
    a = "ceil_gain = GAIN0; ceil_net"
    assert a in src, '突然変異の置き換え先が無い'
    src = src.replace(a, "ceil_gain = r['gainWithTechMean']; ceil_net")
    src = src.replace("HERE = r'D:/PoB_work/wt_c280gc/measurements/m1962_20261217'", "HERE = r'" + os.path.dirname(os.path.abspath(script)) + "'")
    script = os.path.join(W, 'an_i1_mut.py'); open(script, 'w', encoding='utf-8', newline='\n').write(src)
out = subprocess.run([sys.executable, '-I', '-X', 'utf8', script, W, os.path.join(W, 'out')], capture_output=True, text=True, encoding='utf-8')
if out.returncode:
    print('通らない', out.stderr[-600:]); sys.exit(2)
side = {}
for ln in open(os.path.join(W, 'out', 't_stage0_b.tsv'), encoding='utf-8').read().splitlines()[1:]:
    w, n, k, v = ln.split('\t'); side[(w, n, k)] = float(v)
KEY = {'units': 'units/ceil', 'net': '(gain-hurdle)/ceilNet', 'hur': 'hurdle/0.7'}
mx = 0.0; cnt = 0; over1 = 0
for (win, n), e in exp.items():
    for k, kk in KEY.items():
        mx = max(mx, abs(side[(win, n, kk)] - statistics.median(e[k]))); cnt += 1
    mx = max(mx, abs(side[(win, n, 'hurdle<0.7')] - sum(e['low']) / len(e['low']))); cnt += 1
    over1 += sum(1 for x in e['net'] if x > 1)
ok = mx < 1e-9 and over1 > 0
print(f'比較 {cnt} 点・期待値との最大差 {mx:.3e}・比が 1 を超える期待の行 {over1}・一致: {ok}')
sys.exit(0 if ok else 1)
