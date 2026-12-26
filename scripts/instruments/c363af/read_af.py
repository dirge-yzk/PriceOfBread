# (2323) c363af の世界の数（記録だけ・門でない）：python -I -X utf8 read_af.py <生のフォルダ> <種の始> <種の終>
# armsfill_s と equipden_s を（四半期・国）で合わせ、首都の州の戦時の行だけを数える。寄与の割合が 1 を超える行には、必要までと数えた時の充足の下がり（紙の値）も出す。
# 弾薬と馬は分けて出す（反証の中 1）。〈買い過ぎ〉の表は寄与の割合でなく GotQty と平時の必要の比で数えるので、この線の後の木でも 0 にならない。
import csv, sys, statistics as st, collections
B, A, Z = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
def f(s): return float(s) if s not in ('nan', '') else float('nan')
def rows(t, s): return csv.DictReader(open(f'{B}/{t}_s{s}.tsv', encoding='utf-8'), delimiter='\t')
def q(x, p): return sorted(x)[int(p * (len(x) - 1))] if x else float('nan')
nat = collections.Counter(); drops = []; allf = []; allr = []; tot = [0] * 5
G = ('ammo', 'horse'); who = collections.Counter(); mult = []
buy = {g: [0.0, 0.0] for g in G}; push = {g: [] for g in G}; shr = {g: [] for g in G}; drop1 = {g: [] for g in G}; over = collections.Counter()
print('種\t戦時の行\t寄与>1の行\t逆算の寄与の和>必要の行\t下がり>0.01\t充足1の行\t充足の平均\t即応度の平均')
for s in range(A, Z + 1):
    war = {(r['quarter'], r['nation']): r for r in rows('equipden', s)}
    c = [0] * 5; fl = []; rd = []
    for r in rows('armsfill', s):
        e = war.get((r['quarter'], r['nation'])); want = f(r['wantQtyTotal'])
        if e is None or not want > 0: continue
        c[0] += 1; m = f(e['warMultRatio']); ex = 0.0; need = 0.0; mult.append(m); big = []
        for g in ('ammo', 'horse'):
            w = f(r[g + 'WantQty']) / m; sh = f(r[g + 'FillContribShare']); need += w
            if sh > 1 + 1e-9: ex += (sh - 1) * w; big.append(g)
            got = f(r[g + 'GotQty']); buy[g][0] += got; buy[g][1] += max(0.0, got - w); over[g] += got > w * (1 + 1e-9)
            shr[g].append(sh if sh == sh else 0.0); x1 = max(0.0, sh - 1) * w if sh == sh else 0.0; push[g].append(x1 / want)
            if x1 > 0: F1 = f(r['fillContribQtyTotal']); drop1[g].append(min(1, F1 / want) - min(1, (F1 - x1) / want))
        if big: who['と'.join(big)] += 1
        if ex > 0:
            c[1] += 1; nat[r['nation']] += 1; F = f(r['fillContribQtyTotal'])
            d = min(1, F / want) - min(1, (F - ex) / want); drops.append(d); c[3] += d > 0.01
        c[2] += f(e['consumedGotQty']) > need * (1 + 1e-6)
        x = f(r['engineEquipFillShare']); c[4] += x >= 1 - 1e-9; fl.append(x); rd.append(f(r['readinessShare']))
    print(s, *c, f'{st.mean(fl):.4f}', f'{st.mean(rd):.4f}', sep='\t'); allf += fl; allr += rd; tot = [a + b for a, b in zip(tot, c)]
print('和', *tot, f'{st.mean(allf):.4f}', f'{st.mean(allr):.4f}', sep='\t')
print('エンジンの充足 10%・中央・90%', *[f'{q(allf, p):.4f}' for p in (.1, .5, .9)])
print('下がり（紙） 中央・90%・最大', *[f'{q(drops, p):.4f}' for p in (.5, .9, 1)])
print('寄与>1の行の多い国', *[f'{k} {v}' for k, v in nat.most_common(8)])
print('戦時の倍率 中央・90%', *[f'{q(mult, p):.1f}' for p in (.5, .9)])
print('寄与>1の行の内訳', *[f'{k} {v}' for k, v in who.most_common()])
print('財\t買えた量が平時の必要を超えた行\t買えた量のうち超えた分\t寄与の割合の中央\t超えた寄与÷必要の和の平均\tその財だけ切った下がりの中央\t同90%')
for g in G: print(g, over[g], f'{buy[g][1] / buy[g][0]:.4f}', f'{q(shr[g], .5):.4f}', f'{st.mean(push[g]):.4f}', f'{q(drop1[g], .5):.4f}', f'{q(drop1[g], .9):.4f}', sep='\t')
