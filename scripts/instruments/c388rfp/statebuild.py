# (2431) c388rfp 国営の着工の財ごとの数（nation_s の stateFacilityStartedGoods・記録だけ）。使い方: python -I -X utf8 statebuild.py <M の生> <S11 の生>
import collections, re, sys
sys.stdout.reconfigure(newline='\n')
E = ((1783, 1809), (1810, 1849), (1850, 1889), (1890, 1950)); G = '鋼 機械 蒸気機関 線路 紙 キニーネ 火砲 小銃 軍艦 時計 肥料 書籍 新聞'.split()
C = collections.Counter(); T = collections.Counter()
for d, ss in ((sys.argv[1], range(1, 11)), (sys.argv[2], range(11, 21))):
    for s in ss:
        with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\n').split('\t'); iy, ig, ic = h.index('year'), h.index('stateFacilityStartedGoods'), h.index('stateFacilityStartedCount')
            for l in f:
                c = l.rstrip('\n').split('\t')
                if not c[ic] or c[ic] in ('0', 'nan'): continue
                e = next(e for e in E if e[0] <= int(c[iy]) <= e[1]); T[e] += float(c[ic])
                for x in re.split(r'[・,;|/ ]+', c[ig]):
                    m = re.match(r'(.+?)[:x×=](\d+)$', x); C[e, m.group(1) if m else x] += int(m.group(2)) if m else 1
print('財', *(f'{a}-{b}' for a, b in E), sep='\t'); print('全ての財（種の平均）', *(f'{T[e] / 20:.1f}' for e in E), sep='\t')
for g in G: print(g, *(f'{C[e, g] / 20:.2f}' for e in E), sep='\t')
print('上の財の名でない多い物', C.most_common(6))
