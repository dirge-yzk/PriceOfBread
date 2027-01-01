# (2449) c393fue 記録だけの読み手：自動車と軍用機の産出が正の国×年の数（nationgood_s の断面の年）・首都の外から買った国×年・発見した国の数と最初の年（disc_s の E の行を財ごとに）・軍の自動車の必要が立つ行（armsfill_s）。
#   python -I -X utf8 read_cars.py <生のフォルダ> [最初の種=1] [最後の種=10]
# 自動車か軍用機の発見が 1 行でも在る種は、最初の発見の四半期から後を〈この線も混じる〉と読む（最後の列）。内燃機関と航空機だけの種は混じらない。
# armsfill_s の other の必要÷平時の規模は 汽船 .2 だけなら .2、自動車 .02 だけなら .02、両方なら .22。
import os, sys
D, A, B = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 1, int(sys.argv[3]) if len(sys.argv) > 3 else 10
def rows(name, s):
    with open(os.path.join(D, f'{name}_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {c: i for i, c in enumerate(h)}
        for l in f: yield ix, l.rstrip('\n').split('\t')
GOODS, FOUND = ('自動車', '軍用機', '化学兵器'), ('自動車', '軍用機', '航空機', '内燃機関')
print('種\t' + '\t'.join(f'{g}を作った国年\t{g}を他国から買った国年' for g in GOODS) + '\t' + '\t'.join(f'{g}を発見した国\t{g}の最初の発見の年' for g in FOUND) + '\t発見の行の全数\t汽船の必要が立つ行\t自動車の必要が立つ行\t軍の行\tこの線が混じる最初の四半期')
for s in range(A, B + 1):
    c = {g: [0, 0] for g in GOODS}
    for ix, r in rows('nationgood', s):
        g = r[ix['good']]
        if g in c:
            c[g][0] += float(r[ix['producedQty']]) > 0; c[g][1] += float(r[ix['crossImportQty']]) > 0
    al, found = 0, {g: [] for g in FOUND}
    for ix, r in rows('disc', s):
        if r[0] == 'E':
            al += 1
            if r[ix['row']] in found: found[r[ix['row']]].append((int(r[ix['quarter']]), r[ix['year']]))
    ship = car = n = 0
    for ix, r in rows('armsfill', s):
        peace = .02 * float(r[ix['rifleArmoryTargetQty']]); n += 1
        if not peace > 0: continue
        x = float(r[ix['otherWantQty']]) / peace
        ship += x > .19; car += abs(x - .02) < .005 or abs(x - .22) < .005
    print('\t'.join(map(str, [s, *c['自動車'], *c['軍用機'], *c['化学兵器'], *(x for g in FOUND for x in (len(found[g]), min(found[g])[1] if found[g] else '-')), al, ship, car, n, min((q for g in ('自動車', '軍用機') for q, _ in found[g]), default='-')])), flush=True)
