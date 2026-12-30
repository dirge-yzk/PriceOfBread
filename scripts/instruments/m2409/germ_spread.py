# (2409) 線 c382dp の世界での働きの足しの読み（結果を見た後に組んだ・記録だけ・門ではない）。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 germ_spread.py <dp_read.py の --fold の置き場> <線の M の畳みの名の頭> <線の S11 の頭> <基線の M の頭> <基線の S11 の頭>
# ①細菌学を知った国の数（年ごと・種の中央と幅）②知った国と知らない国に分けた人口の比（1899・1949 年・線 dp の国別の年の平均の和÷基線の同じ国の和。知った＝その種でその年までに知った国。両方の側に居る国だけ）③9 か国とスペインの、知った種の数と年の中央
import json, sys, statistics as st
C, *P = sys.argv[1:]; L = lambda p, s: json.load(open(f'{C}/{p}_s{s}.json', encoding='utf-8'))
X = {s: L(P[s > 10], s) for s in range(1, 21)}; B = {s: L(P[2 + (s > 10)], s) for s in range(1, 21)}
for y in (1885, 1900, 1913, 1930, 1949):
    v = [sum(k <= y for k in X[s]['known'].values()) for s in X]; print(f'{y} 年までに知った国 中央 {st.median(v):g}（{min(v)}〜{max(v)}）')
for y in (1870, 1899, 1913, 1949):
    o = {}
    for nm, f in (('知った国', lambda s, g: X[s]['known'].get(g, 9999) <= 1899), ('知らない国', lambda s, g: X[s]['known'].get(g, 9999) > 1899)):
        r = []
        for s in X:
            G = [k.split('|')[1] for k in X[s]['N'] if k.startswith(f'{y}|') and k in B[s]['N']]; G = [g for g in G if f(s, g)]
            r.append(sum(X[s]['N'][f'{y}|{g}'] for g in G) / sum(B[s]['N'][f'{y}|{g}'] for g in G))
        o[nm] = f'{nm}（1899 年までの分け方） {st.median(r):.3f}（種 1〜10 {st.median(r[:10]):.3f}・11〜20 {st.median(r[10:]):.3f}）'
    print(f'{y} 年の人口 線÷基線：' + '｜'.join(o.values()))
for g in '清 マラータ同盟 イギリス 日本 フランス ロシア オスマン オーストリア スペイン プロイセン アメリカ'.split():
    v = sorted(X[s]['known'][g] for s in X if g in X[s]['known']); print(g, f'知った種 {len(v)}/20', f'年の中央 {st.median(v):g}（{v[0]}〜{v[-1]}）' if v else '-', sep='\t')
