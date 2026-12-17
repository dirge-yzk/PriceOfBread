"""(1958) 合成の入力を作り an_i1.py を通して、netReturn÷天井のnet と 希望÷天井 が 1 以下かを確かめる台本。
  python -I -X utf8 make_synth.py <作業フォルダ> [--mut]    --mut＝天井を行の gain（1.2÷sat²）に戻した旧の形で数える突然変異（比が 1 を超えるはず）
入力の見出しは synth_cons_header.txt（Instruments.cs の cons_s の見出しの写し）。"""
import sys, os, subprocess, re
HERE = os.path.dirname(os.path.abspath(__file__))
W = sys.argv[1]; MUT = '--mut' in sys.argv
os.makedirs(W, exist_ok=True)
head = open(os.path.join(HERE, 'synth_cons_header.txt'), encoding='utf-8').read().rstrip('\n').split('\t')
NAT = ['イギリス', 'フランス', 'ネーデルラント', 'ポルトガル']
HURDLE, SPEED, PERCON, GAIN0 = 0.7, 0.012, 0.01, 1.2
rows = []
for ni, n in enumerate(NAT):
    for ri, reg in enumerate(['A' + str(ni), 'B' + str(ni)]):
        for q in (5, 6, 7, 45, 46, 47):
            sat = 1.0 if (ri == 0) else 1.1
            gain = GAIN0 / (sat * sat)           # エンジンの限界収益（sat の効き込み）。行の gainWithTechMean 列は月の平均で別の量＝ここでは 0.95 倍（天井ではない）に置く
            net = gain - HURDLE                    # クラウディング0・過熱0
            units = SPEED * max(net, 0) / PERCON   # 吸収 1
            r = dict.fromkeys(head, '0')
            r.update(quarter=str(q), year=str(1783 + q // 4), nation=n, region=reg, tier='Core', activeFlag='1', populationK='500',
                     termMonthsCount='3', desiringMonthsCount='3', gainWithTechMean=repr(gain * 0.95), satMean=repr(sat), crowdingPremiumMean='0', financialHeatMean='0',
                     hurdleMean=repr(HURDLE), netReturnMean=repr(net), absorbFactorMean='1', desiredUnitsMean=repr(units), unitMoneyMean='100',
                     desiredMoneyPerMonth=repr(units * 100), plannedMoneyPerMonth='1', budgetMoneyPerMonth='1', paidPerMonth='1', investorEarnedPerMonth='1000')
            rows.append('\t'.join(r[h] for h in head))
open(os.path.join(W, 'cons_s1.tsv'), 'w', encoding='utf-8', newline='\n').write('\t'.join(head) + '\n' + '\n'.join(rows) + '\n')
with open(os.path.join(W, 'nation_s1.tsv'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('quarter\tnation\tearnedTotalPerMonth\n')
    for n in NAT:
        for q in list(range(4, 40)) + list(range(40, 160)):
            f.write(f'{q}\t{n}\t1000000\n')
script = os.path.join(HERE, '..', '..', 'scripts', 'instruments', 'i1', 'an_i1.py')
if MUT:
    src = open(script, encoding='utf-8').read()
    src = src.replace("ceil_gain = GAIN0; ceil_net", "ceil_gain = r['gainWithTechMean']; ceil_net")
    tmp = os.path.join(W, 'an_i1_mut.py'); open(tmp, 'w', encoding='utf-8', newline='\n').write(src)
    # 同じ階層の instr を読めるよう scripts/instruments/i1 の隣に置く代わりに path を足す
    src = src.replace("HERE = os.path.dirname(os.path.abspath(__file__))", "HERE = r'" + os.path.dirname(os.path.abspath(script)) + "'")
    open(tmp, 'w', encoding='utf-8', newline='\n').write(src)
    script = tmp
out = subprocess.run([sys.executable, '-I', '-X', 'utf8', script, W, os.path.join(W, 'out')], capture_output=True, text=True, encoding='utf-8')
if out.returncode:
    print('通らない', out.stderr[-600:]); sys.exit(1)
txt = out.stdout
mx = 0.0; n = 0
sec = False
for ln in txt.splitlines():
    if ln.startswith('### (b)'): sec = True; continue
    if ln.startswith('### (c)'): sec = False
    if sec and ln.startswith('| ') and not ln.startswith('| 国') and not ln.startswith('|---'):
        c = [x.strip() for x in ln.strip('|').split('|')]
        mx = max(mx, float(c[1]), float(c[3])); n += 1
dcols = [ln for ln in txt.splitlines() if ln.startswith('| 州')]
print(f'(b) の国の行 {n}・実際の希望/天井 と netReturn/天井のnet の最大 {mx:.4f}・比が 1 以下: {mx <= 1.0 + 1e-9}・(d) の見出しの列数 {dcols[0].count("|") - 1 if dcols else "なし"}')
