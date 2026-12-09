# (1738) 合流の読み手（記録だけ・採否に使わない）：tl（(1737)）の反証役 v と v2 の中〈発見の伝わりと発見の時計が止まる〉を、基線と腕で同じ数え方で並べる。
#   python -I -X utf8 discread.py <基線の生> <腕の生> <種の起点> <種の数>
#   [W] clock_s の W 行 worldTotalPerMonth を 10 年ごとに種の中央値で（新÷旧）。
#   [E] disc_s の E 行（国が行を解いた）を、1850・1900・1950 年まで（その年を含む）の〈解いた行の種類の数〉〈E 行の数〉で種ごとに。
#   [F] 行ごとの最初の解禁の年（種の中央値・無い種は 9999）。
#   [K] disccontact_s の行の数（種ごと）。
#   表が無い種は飛ばして数を書く（a11 は disc_s と disccontact_s を持たない＝[W] だけ）。
import sys, os, statistics as st
B, A, SB, N = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
seeds = list(range(SB, SB + N))

def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return [dict(zip(h, l.split('\t'))) for l in lines[1:] if l]

def med(xs):
    return st.median(xs) if xs else float('nan')

print('[W] 世界の高度労働の使用 worldTotalPerMonth（10 年ごと・種の中央値）')
w = {'B': {}, 'A': {}}
for tag, root in (('B', B), ('A', A)):
    for s in seeds:
        r = rows(os.path.join(root, f'clock_s{s}.tsv'))
        if r is None:
            continue
        per = {}
        for x in r:
            if x['kind'] != 'W':
                continue
            d = int(x['year']) // 10 * 10
            per.setdefault(d, []).append(float(x['worldTotalPerMonth']))
        for d, v in per.items():
            w[tag].setdefault(d, []).append(sum(v) / len(v))
print('年代\t旧\t新\t新÷旧\t種(旧/新)')
for d in sorted(set(w['B']) | set(w['A'])):
    b, a = med(w['B'].get(d, [])), med(w['A'].get(d, []))
    print(f"{d}\t{b:.0f}\t{a:.0f}\t{(a / b if b else float('nan')):.3f}\t{len(w['B'].get(d, []))}/{len(w['A'].get(d, []))}")

print('\n[E] 解いた行の種類の数／E 行の数（年まで・種ごと）')
first = {'B': {}, 'A': {}}
print('種\t旧1850\t新1850\t旧1900\t新1900\t旧1950\t新1950')
for s in seeds:
    out = [str(s)]
    vals = {}
    for tag, root in (('B', B), ('A', A)):
        r = rows(os.path.join(root, f'disc_s{s}.tsv'))
        if r is None:
            vals[tag] = None
            continue
        e = [x for x in r if x['kind'] == 'E']
        fy = {}
        for x in e:
            y = int(x['year'])
            fy[x['row']] = min(fy.get(x['row'], 9999), y)
        for k, y in fy.items():
            first[tag].setdefault(k, []).append(y)
        vals[tag] = {Y: (len({x['row'] for x in e if int(x['year']) <= Y}), sum(1 for x in e if int(x['year']) <= Y)) for Y in (1850, 1900, 1950)}
    if vals['B'] is None and vals['A'] is None:
        continue
    for Y in (1850, 1900, 1950):
        for tag in ('B', 'A'):
            v = vals[tag]
            out.append('-' if v is None else f'{v[Y][0]}/{v[Y][1]}')
    print('\t'.join(out))

print('\n[F] 行ごとの最初の解禁の年（種の中央値・解いた種の数）')
print('行\t旧\t新\t種(旧/新)')
for k in sorted(set(first['B']) | set(first['A']), key=lambda k: med(first['B'].get(k, [9999]))):
    b, a = first['B'].get(k, []), first['A'].get(k, [])
    print(f'{k}\t{med(b) if b else "-"}\t{med(a) if a else "-"}\t{len(b)}/{len(a)}')

print('\n[K] 接触の行 disccontact_s（種ごと・旧→新）')
for s in seeds:
    c = []
    for root in (B, A):
        p = os.path.join(root, f'disccontact_s{s}.tsv')
        if os.path.exists(p):
            with open(p, 'rb') as f:
                c.append(str(f.read().count(b'\n') - 1))
        else:
            c.append('-')
    print(f'{s}\t{c[0]}\t{c[1]}')
