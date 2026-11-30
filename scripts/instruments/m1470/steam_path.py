# (1470) 合流：c158ro の v2 の中 1〈蒸気の前倒しの経路〉を、今ある生の disc_s（蒸気機関の E・T 行）で読む（読むだけ・腕は回さない）。
# 使い方: python steam_path.py 名=<ins> ... （種は disc_s<種>.tsv のある物を全て読む＝種 11〜20 の生も読める）
import sys, os, statistics as st
from collections import defaultdict
ROW = '蒸気機関'
NAT9 = ['清','ロシア','オスマン','フランス','イギリス','プロイセン','オーストリア','日本','アメリカ']
arms = [a.split('=',1) for a in sys.argv[1:]]
for name, d in arms:
    first = defaultdict(list)      # nation -> [year per seed] (未発見は 9999)
    eterms = []                     # 9 国の E 行の (need, transmit, tech)
    tneed = defaultdict(list)       # (nation, decade) -> needTerm（T 行）
    ttr = defaultdict(list)
    n1830 = []
    for s in sorted(int(f[6:-4]) for f in os.listdir(d) if f.startswith('disc_s') and f.endswith('.tsv')):
        p = os.path.join(d, f'disc_s{s}.tsv')
        seen = {}
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k:i for i,k in enumerate(h)}
            for line in f:
                c = line.rstrip('\n').split('\t')
                if c[ix['row']] != ROW: continue
                y = int(c[ix['year']]); n = c[ix['nation']]
                if c[ix['kind']] == 'E':
                    if n not in seen:
                        seen[n] = y
                        if n in NAT9: eterms.append((float(c[ix['needTerm']]), float(c[ix['transmitTerm']]), float(c[ix['techTerm']]), n, y, s))
                elif n in NAT9 and y < 1850:
                    dec = (y//10)*10
                    tneed[(n,dec)].append(float(c[ix['needTerm']])); ttr[(n,dec)].append(float(c[ix['transmitTerm']]))
        for n in NAT9 + ['スペイン','ポルトガル']:
            first[n].append(seen.get(n, 9999))
        n1830.append(sum(1 for v in seen.values() if v <= 1830))
    print(f'== {name}  nations discovered by 1830 (per seed): {n1830}  median {st.median(n1830) if n1830 else "-"}')
    for n in NAT9 + ['スペイン','ポルトガル']:
        ys = first[n]; 
        if not ys: continue
        print(f'  first {n}: median {st.median(ys)}  <=1829: {sum(1 for v in ys if v<=1829)}/{len(ys)}')
    if eterms:
        nd = sum(1 for e in eterms if e[0] > e[1]); print(f'  9 国の E 行 {len(eterms)}: needTerm>transmitTerm {nd}・needTerm 中央 {st.median([e[0] for e in eterms]):.2f}・transmit 中央 {st.median([e[1] for e in eterms]):.2f}')
        early = [e for e in eterms if e[4] <= 1835]
        for e in sorted(early, key=lambda e:(e[3],e[5]))[:30]: print(f'    early E {e[3]} s{e[5]} {e[4]} need={e[0]:.1f} tr={e[1]:.1f} tech={e[2]:.1f}')
    for n in ['日本','オーストリア','フランス','ロシア']:
        row = []
        for dec in range(1790, 1850, 10):
            v = tneed.get((n,dec)); t = ttr.get((n,dec))
            row.append(f'{dec}:{(st.mean(v) if v else float("nan")):.1f}/{(st.mean(t) if t else float("nan")):.1f}')
        print(f'  T need/transmit {n}: ' + ' '.join(row))
