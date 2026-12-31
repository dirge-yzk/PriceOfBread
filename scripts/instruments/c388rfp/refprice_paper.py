# (2431) c388rfp 参照の値段の紙の計算：木の表（goods.json・Catalog.cs の OpenRecipes・Discoveries・WeaponSuccessorGoods・労働の口）だけを読み、エンジンの式を呼ばずに 1 段目と 2 段目を解く。
# 使い方: python -I -X utf8 refprice_paper.py <木> <出力の tsv>    ほかの台本は import せず、出力の tsv（id good tier stage1 stage2 ratio open pick）を読む。
import json, os, re, sys
sys.stdout.reconfigure(newline='\n')
tree, out = sys.argv[1], sys.argv[2]
sc = os.path.join(tree, 'PriceOfBread.SimCore')
goods = json.load(open(os.path.join(sc, 'goods.json'), encoding='utf-8-sig'))
src = open(os.path.join(sc, 'Catalog.cs'), encoding='utf-8-sig').read()
code = '\n'.join(l.split('//')[0] for l in src.splitlines())
ID = {}
for m in re.finditer(r'\b(\w+Id) = (\d+)\b', code): ID[m.group(1)] = int(m.group(2))
name = {g['id']: g['name'] for g in goods}; tier = {g['id']: g['tier'] for g in goods}
def num(n): return float(re.search(r'public const double ' + n + r' = ([\d.]+);', code).group(1))
VA, RGO = num('FactoryVa'), num('RgoVa')
def switch(fn):
    body = re.search(fn + r'\(int id\) => id switch\s*\{(.*?)\};', code, re.S).group(1)
    t, dflt = {}, 0.0
    for part in re.finditer(r'([\w\s]+?)\s*=>\s*([\d.]+)', body.replace('\n', ' ')):
        for k in part.group(1).split(' or '):
            k = k.strip()
            if k == '_': dflt = float(part.group(2))
            else: t[ID[k]] = float(part.group(2))
    return lambda i: t.get(i, dflt)
serv, adv, lab, farm = switch('ServiceRefPrice'), switch('AdvLaborPerOutput'), switch(r'\bLaborPerOutputOf'), switch('FarmLaborPerOutputOf')
disc = {(ID.get(a, -1), b) for a, b in re.findall(r'new\("[^"]+", (\w+), "([^"]*)", DiscoveryField', code)}
succ = {ID[x.strip()] for x in re.search(r'WeaponSuccessorGoods = \[(.*?)\]', code).group(1).split(',')}
tab = re.search(r'\bOpenRecipes =\s*\[(.*?)\n    \];', code, re.S).group(1)
alts = [(ID[g], r, [(ID[a], float(q)) for a, q in re.findall(r'I\((\w+), ([\d.]+)\)', mats)]) for g, r, mats in re.findall(r'\((\w+), "([^"]+)", \[(.*?)\]\),', tab)]
service = {g['id'] for g in goods if g['tier'] == 'Service'}
inp = {g['id']: [(int(i.get('goodId', i.get('GoodId'))), float(i.get('qtyPerOutput', i.get('QtyPerOutput')))) for i in g['inputs']] for g in goods}
base = {g['id'] for g in goods if g['id'] in service or not inp[g['id']]}
def cost(i, mats, p): return VA + lab(i) * serv(ID['LaborId']) + adv(i) * serv(ID['AdvLaborId']) + sum(q * p[a] for a, q in mats)
def init(): return {i: serv(i) if i in service else RGO + farm(i) * serv(ID['FarmLaborId']) if not inp[i] else VA for i in name}
p1 = init()
for _ in range(60):
    for i in name:
        if i not in base: p1[i] = cost(i, inp[i], p1)
cands = {i: ([('(既定)', inp[i])] if (i, '') not in disc and i not in succ else []) + [(r, m) for g, r, m in alts if g == i and (g, r) not in disc] for i in name if i not in base}
op = set(base)
while True:
    add = {i for i in cands if i not in op and any(all(a in op for a, _ in m) for _, m in cands[i])}
    if not add: break
    op |= add
p2 = {i: (p1[i] if i not in op or i in base else VA) for i in name}
pick = {}
for _ in range(60):
    for i in cands:
        if i in op:
            c = [(cost(i, m, p2), r) for r, m in cands[i] if all(a in op for a, _ in m)]
            b = min(c, key=lambda x: x[0]); p2[i] = b[0]; pick[i] = b[1]
with open(out, 'w', encoding='utf-8', newline='\n') as f:
    f.write('id\tgood\ttier\tstage1\tstage2\tratio\topen\tpick\n')
    for i in sorted(name): f.write(f"{i}\t{name[i]}\t{tier[i]}\t{p1[i]:.10f}\t{p2[i]:.10f}\t{p2[i]/p1[i]:.4f}\t{int(i in op)}\t{pick.get(i, '')}\n")
mv = [i for i in sorted(name) if abs(p2[i] / p1[i] - 1) > 1e-9]
print(f'財 {len(name)}・表の行 {len(alts)}・発見の作り方の行 {len(disc)}・開いた作り方を持つ財 {len(op) - len(base)}・開幕に作れない財 {len(name) - len(op)}・動く財 {len(mv)}')
for i in mv:
    print(f"{name[i]}\t{p1[i]:.4f}\t{p2[i]:.4f}\t×{p2[i]/p1[i]:.3f}\t{pick[i]}\t" + ' / '.join(f'{r} {cost(i, m, p2):.4f}' + ('' if all(a in op for a, _ in m) else '（材料が無い）') for r, m in cands[i]))
print('開幕に作れない財：' + '・'.join(name[i] for i in sorted(name) if i not in op))
