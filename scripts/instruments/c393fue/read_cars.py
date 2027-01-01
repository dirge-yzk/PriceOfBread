# (2449) c393fue 記録だけの読み手：自動車と軍用機の産出が正の国×年の数（nationgood_s の断面の年）・首都の外から買った国×年・発見の行（disc_s の E）・軍の自動車の必要が立つ行（armsfill_s）。
#   python -I -X utf8 read_cars.py <生のフォルダ> [最初の種=1] [最後の種=10]
# armsfill_s の other の必要÷平時の規模は 汽船 .2 だけなら .2、自動車 .02 だけなら .02、両方なら .22。
import os, sys
D, A, B = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 1, int(sys.argv[3]) if len(sys.argv) > 3 else 10
def rows(name, s):
    with open(os.path.join(D, f'{name}_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {c: i for i, c in enumerate(h)}
        for l in f: yield ix, l.rstrip('\n').split('\t')
GOODS, FOUND = ('自動車', '軍用機', '化学兵器'), ('自動車', '軍用機', '航空機', '内燃機関')
print('種\t' + '\t'.join(f'{g}を作った国年\t{g}を他国から買った国年' for g in GOODS) + '\t自動車か軍用機か内燃機関の発見の行\t発見の行の全数\t汽船の必要が立つ行\t自動車の必要が立つ行\t軍の行')
for s in range(A, B + 1):
    c = {g: [0, 0] for g in GOODS}
    for ix, r in rows('nationgood', s):
        g = r[ix['good']]
        if g in c:
            c[g][0] += float(r[ix['producedQty']]) > 0; c[g][1] += float(r[ix['crossImportQty']]) > 0
    hit = al = 0
    for ix, r in rows('disc', s):
        if r[0] == 'E': al += 1; hit += any(k in r[ix['row']] for k in FOUND)
    ship = car = n = 0
    for ix, r in rows('armsfill', s):
        peace = .02 * float(r[ix['rifleArmoryTargetQty']]); n += 1
        if not peace > 0: continue
        x = float(r[ix['otherWantQty']]) / peace
        ship += x > .19; car += abs(x - .02) < .005 or abs(x - .22) < .005
    print('\t'.join(map(str, [s, *c['自動車'], *c['軍用機'], *c['化学兵器'], hit, al, ship, car, n])), flush=True)
