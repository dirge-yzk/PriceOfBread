# (2238) c346ag 紙：議席のある国で、国の思想の上位 3 つに同じ党の族の組があるか（＝旧の規則で議題が必ず重なる国四半期）を、計器の生だけから数える。
# 呼び方：python -I -X utf8 scripts/instruments/c346ag/paper_ag.py <生のフォルダ>...
# 思想の割合は国全体（人数×意識）の重み＝公示の得票の重みではない（得票の重みは生に無い）。
import csv, os, re, sys
sys.stdout.reconfigure(encoding='utf-8')
NAMES = ['Traditionalism', 'Reactionism', 'Liberalism', 'Republicanism', 'Nationalism', 'Socialism', 'Communism', 'Anarchism', 'Imperialism', 'Fascism', 'Royalism']
FAM = [0, 0, 1, 1, 0, 2, 2, 2, 0, 0, 0]
LEG = {'3', '4'}   # 立憲君主制・共和制（Model.cs の Polity の番号）
def rows(p):
    with open(p, encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t', quoting=csv.QUOTE_NONE)
for d in sys.argv[1:]:
    seeds = sorted(int(m[1]) for f in os.listdir(d) for m in [re.fullmatch(r'ideology_s(\d+)\.tsv', f)] if m)
    tot = three = nopair = 0
    combo = {}
    for s in seeds:
        seat = {(r['quarter'], r['nationUid']) for r in rows(os.path.join(d, f'parlseat_s{s}.tsv'))
                if r['polityCode'] in LEG and float(r['seatSumEnd']) > 1e-9}
        for r in rows(os.path.join(d, f'ideology_s{s}.tsv')):
            if (r['quarter'], r['nationUid']) not in seat: continue
            tot += 1
            v = [float(r[f'ideoNational{n}Share']) for n in NAMES]
            top = [i for i in sorted(range(11), key=lambda i: (-v[i], i))[:3] if v[i] > 1e-9]
            if len(top) < 3: continue
            three += 1
            f = [FAM[i] for i in top]
            combo[tuple(f)] = combo.get(tuple(f), 0) + 1
            if len(set(f)) == 3: nopair += 1
    print(f'{d}\t種 {len(seeds)}\t議席のある国四半期 {tot}\t上位が 3 つそろう {three}\t同じ族の組が無い {nopair}\t割合 {nopair / three if three else 0:.6f}')
    print('  族の並び（0 保守 1 自由 2 社会）', sorted(combo.items(), key=lambda x: -x[1])[:8])
