# (1850) 注視の表の〈鍵の宇宙〉の差が、基準の mongood_s の〈兵力〉の鍵（an_mon.py の鍵の作り方＝国の名・同じ名に uid が 2 つ以上なら 名@uid）の数と同じかを数える。
# 呼び方：python -I -X utf8 mon_mp_keys.py <基準の生>
import glob, collections, sys
keys = set()
for p in sorted(glob.glob(sys.argv[1] + '/mongood_s*.tsv')):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = {x: h.index(x) for x in ('nationUid', 'nation', 'goodName')}
        rows = [r for r in (l.rstrip('\r\n').split('\t') for l in f) if len(r) == len(h)]
    u = collections.defaultdict(set)
    for r in rows: u[r[ix['nation']]].add(r[ix['nationUid']])
    for r in rows:
        if r[ix['goodName']] == '兵力':
            n = r[ix['nation']]; keys.add(n if len(u[n]) == 1 else f"{n}@{r[ix['nationUid']]}")
print('基準の mongood_s の兵力の鍵', len(keys))
