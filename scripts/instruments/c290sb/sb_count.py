# (2012) c290sb：monlaw_s の秘密投票の段・他の法の軸の上げ下げ・政体の入れ替わりを種ごとに数える（読むだけ）
# 使い方：python -I -X utf8 sb_count.py <ins フォルダ> [種の起点=1] [種の数=10]
import sys, os, csv
d = sys.argv[1]; s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1; n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
AX_END = 'polityCode'
tot = {'sb_up': 0, 'sb_dn': 0, 'oth_up': 0, 'oth_dn': 0, 'pol': 0}
for s in range(s0, s0 + n):
    p = os.path.join(d, f'monlaw_s{s}.tsv')
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        i0 = h.index('EducationLaw'); ipol = h.index('polityCode'); inat = h.index('nation'); iyr = h.index('year')
        axes = [k for k in range(i0, len(h)) if not h[k].startswith('lawGateOpen') and not h[k].endswith('Target')]  # AI の目標の列を除く
        isb = h.index('SecretBallot')
        last = {}; c = dict.fromkeys(tot, 0); first = {}
        for row in r:
            nat = row[inat]
            v = [row[k] for k in axes]; pol = row[ipol]
            if nat in last:
                pv, pp = last[nat]
                for j, k in enumerate(axes):
                    if v[j] != pv[j]:
                        try: up = float(v[j]) > float(pv[j])
                        except ValueError: continue
                        key = ('sb_' if k == isb else 'oth_') + ('up' if up else 'dn'); c[key] += 1
                if pol != pp: c['pol'] += 1
            if row[isb] not in ('0', '') and nat not in first: first[nat] = row[iyr]
            last[nat] = (v, pol)
    for k in tot: tot[k] += c[k]
    fy = ' '.join(f'{k}:{first[k]}' for k in ['イギリス', 'プロイセン', 'フランス', 'アメリカ', 'ドイツ'] if k in first)
    print(f's{s}\t' + '\t'.join(f'{k}={c[k]}' for k in c) + f'\tsecret_nations={len(first)}\t{fy}')
print('total\t' + '\t'.join(f'{k}={tot[k]}' for k in tot))
