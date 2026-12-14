# (1861) c255su 突然変異（(1857) c254su/mutate.py の写しに μ5・μ6 を足した）：使い捨ての木 <木> で 1 本ずつ書き換え、門の試験（SuffrageScopePrefTests）を回して試験ごとの赤と緑を書く。
# 使い方: python -I -X utf8 mutate.py <使い捨ての木> <出力のフォルダ> <ビルドの置き場>
import os, re, subprocess, sys

TREE, OUT, ART = sys.argv[1], sys.argv[2], sys.argv[3]
PP = 'PriceOfBread.SimCore/PolicyPreferences.cs'
SP = 'PriceOfBread.SimCore/SelfPlay.cs'
IG = 'PriceOfBread.SimCore/InterestGroups.cs'
HEAD = '            case PolicyAxis.ColonialSuffrage:\n            case PolicyAxis.MigrantNativeSuffrage:\n            {\n'
M1 = (PP, HEAD, '            case PolicyAxis.ColonialSuffrage:\n                goto case PolicyAxis.Suffrage;\n            case PolicyAxis.MigrantNativeSuffrage:\n            {\n')
M2 = (PP, '                return mass ? t.Gain : -t.Loss + t.Threat;\n', '                return mass ? t.Gain : t.Threat;\n')
M3 = (PP, HEAD, '            case PolicyAxis.ColonialSuffrage:\n            case PolicyAxis.MigrantNativeSuffrage:\n                if (a == PolicyAxis.MigrantNativeSuffrage) return trad ? -1.0 : modern ? 1.0 : 0;\n            {\n')
M4a = (SP, '        ScopeLaw(PolicyAxis.ColonialSuffrage,', '        if (false) ScopeLaw(PolicyAxis.ColonialSuffrage,')
M4b = (SP, '        ScopeLaw(PolicyAxis.MigrantNativeSuffrage,', '        if (false) ScopeLaw(PolicyAxis.MigrantNativeSuffrage,')
M0_PP = (PP, HEAD, '            case PolicyAxis.ColonialSuffrage:\n                goto case PolicyAxis.Suffrage;\n            case PolicyAxis.MigrantNativeSuffrage:\n                return trad ? -1.0 : modern ? 1.0 : 0;\n            {\n')
M5 = (PP, '                double c0 = InterestGroups.SeatVoice(r, p, fv, ColonialSuffrageLaw.None, mig);\n                double c1 = InterestGroups.SeatVoice(r, p, fv, ColonialSuffrageLaw.OwnNationals, mig);\n                double c2 = InterestGroups.SeatVoice(r, p, fv, ColonialSuffrageLaw.Full, mig);\n                double m0 = InterestGroups.SeatVoice(r, p, fv, col, MigrantNativeSuffrageLaw.None);\n                double m1 = InterestGroups.SeatVoice(r, p, fv, col, MigrantNativeSuffrageLaw.Granted);\n', '                double c0 = fv * InterestGroups.SuffrageInclusion(r, p, ColonialSuffrageLaw.None, mig);\n                double c1 = fv * InterestGroups.SuffrageInclusion(r, p, ColonialSuffrageLaw.OwnNationals, mig);\n                double c2 = fv * InterestGroups.SuffrageInclusion(r, p, ColonialSuffrageLaw.Full, mig);\n                double m0 = fv * InterestGroups.SuffrageInclusion(r, p, col, MigrantNativeSuffrageLaw.None);\n                double m1 = fv * InterestGroups.SuffrageInclusion(r, p, col, MigrantNativeSuffrageLaw.Granted);\n')
M6 = (IG, '=> SeatVoice(r, p, FranchiseVoice(p, s, w.Coef), w.ColonialSuffrage, w.MigrantNativeSuffrage);', '=> SeatVoice(r, p, FranchiseVoice(p, s, w.Coef), ColonialSuffrageLaw.Full, w.MigrantNativeSuffrage);')
MUTS = [
    ('mu1_colonial_goto_suffrage', [M1]),
    ('mu2_no_loss', [M2]),
    ('mu3_migrant_fixed', [M3]),
    ('mu4_no_ai_rows', [M4a, M4b]),
    ('mu5_home_inclusion_copy', [M5]),
    ('mu6_seatvoice_not_delegating', [M6]),
    ('mu0_old_rules', [M0_PP, M4a, M4b]),
]


def edit(rel, old, new):
    p = os.path.join(TREE, rel)
    b = open(p, 'rb').read()
    s = b.decode('utf-8')
    if s.count(old) != 1:
        raise SystemExit(f'{rel}: 置き換え元の数 {s.count(old)}')
    open(p, 'wb').write(s.replace(old, new).encode('utf-8'))


os.makedirs(OUT, exist_ok=True)
summary = []
for name, edits in MUTS:
    subprocess.run(['git', '-C', TREE, 'checkout', '--', PP, SP, IG], check=True)
    for rel, old, new in edits:
        edit(rel, old, new)
    diff = subprocess.run(['git', '-C', TREE, 'diff'], capture_output=True, text=True, encoding='utf-8').stdout
    r = subprocess.run(['dotnet', 'test', os.path.join(TREE, 'PriceOfBread.Tests'), '-c', 'Release', '--artifacts-path', ART,
                        '--filter', 'FullyQualifiedName~SuffrageScopePrefTests', '--logger', 'console;verbosity=normal'],
                       capture_output=True, text=True, encoding='utf-8', errors='replace')
    log = r.stdout + r.stderr
    res = {}
    for m in re.finditer(r'^\s*(成功|失敗|Passed|Failed)\s+(PriceOfBread\.Tests\.SuffrageScopePrefTests\.[^\[\n]+?)\s*\[', log, re.M):
        res[m.group(2)] = 'red' if m.group(1) in ('失敗', 'Failed') else 'green'
    lines = [f'# {name} rc={r.returncode}', diff, '## 試験ごと'] + [f'{k}\t{v}' for k, v in sorted(res.items())]
    tail = [l for l in log.splitlines() if 'error' in l and 'warning' not in l][:5] + [l for l in log.splitlines() if '合計' in l or 'Total' in l][-2:]
    lines += ['## 末'] + tail
    open(os.path.join(OUT, name + '.txt'), 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
    summary.append((name, r.returncode, res))
subprocess.run(['git', '-C', TREE, 'checkout', '--', PP, SP, IG], check=True)
tests = sorted({k for _, _, res in summary for k in res})
with open(os.path.join(OUT, 'table.txt'), 'wb') as f:
    f.write(('突然変異\t' + '\t'.join(t.split('.')[-1][:40] for t in tests) + '\n').encode('utf-8'))
    for name, rc, res in summary:
        f.write((name + '\t' + '\t'.join(res.get(t, 'n/a') for t in tests) + '\n').encode('utf-8'))
open(os.path.join(OUT, 'done.mark'), 'wb').write(b'done\n')
