# (1869) c257su 突然変異（c255su/mutate.py の μ0〜μ6 を今の木の字に合わせて回し直し、μ7〜μ9 を足した）。
# 使い捨ての木 <木> で 1 本ずつ書き換え、門の試験（SuffrageScopePrefTests）を回して試験ごとの赤と緑を書く。
# 使い方: python -I -X utf8 mutate.py <使い捨ての木> <出力のフォルダ> <ビルドの置き場>
import os, re, subprocess, sys

TREE, OUT, ART = sys.argv[1], sys.argv[2], sys.argv[3]
PP = 'PriceOfBread.SimCore/PolicyPreferences.cs'
SP = 'PriceOfBread.SimCore/SelfPlay.cs'
IG = 'PriceOfBread.SimCore/InterestGroups.cs'
PO = 'PriceOfBread.SimCore/Politics.cs'
HEAD = '            case PolicyAxis.ColonialSuffrage:\n            case PolicyAxis.MigrantNativeSuffrage:\n            {\n'
M1 = (PP, HEAD, '            case PolicyAxis.ColonialSuffrage:\n                goto case PolicyAxis.Suffrage;\n            case PolicyAxis.MigrantNativeSuffrage:\n            {\n')
M2 = (PP, '                return mass ? t.Gain : -t.Loss + t.Threat;\n', '                return mass ? t.Gain : t.Threat;\n')
M3 = (PP, HEAD, '            case PolicyAxis.ColonialSuffrage:\n            case PolicyAxis.MigrantNativeSuffrage:\n                if (a == PolicyAxis.MigrantNativeSuffrage) return trad ? -1.0 : modern ? 1.0 : 0;\n            {\n')
M4a = (SP, '        ScopeLaw(PolicyAxis.ColonialSuffrage,', '        if (false) ScopeLaw(PolicyAxis.ColonialSuffrage,')
M4b = (SP, '        ScopeLaw(PolicyAxis.MigrantNativeSuffrage,', '        if (false) ScopeLaw(PolicyAxis.MigrantNativeSuffrage,')
M0_PP = (PP, HEAD, '            case PolicyAxis.ColonialSuffrage:\n                goto case PolicyAxis.Suffrage;\n            case PolicyAxis.MigrantNativeSuffrage:\n                return trad ? -1.0 : modern ? 1.0 : 0;\n            {\n')
I = ' ' * 20
M5 = (PP, ''.join(f'{I}double {v} = InterestGroups.SeatVoice(r, p, fv, {a}, {b});\n' for v, a, b in
                  [('c0', 'ColonialSuffrageLaw.None', 'mig'), ('c1', 'ColonialSuffrageLaw.OwnNationals', 'mig'), ('c2', 'ColonialSuffrageLaw.Full', 'mig'),
                   ('m0', 'col', 'MigrantNativeSuffrageLaw.None'), ('m1', 'col', 'MigrantNativeSuffrageLaw.Granted')]),
      ''.join(f'{I}double {v} = fv * InterestGroups.SuffrageInclusion(r, p, {a}, {b});\n' for v, a, b in
              [('c0', 'ColonialSuffrageLaw.None', 'mig'), ('c1', 'ColonialSuffrageLaw.OwnNationals', 'mig'), ('c2', 'ColonialSuffrageLaw.Full', 'mig'),
               ('m0', 'col', 'MigrantNativeSuffrageLaw.None'), ('m1', 'col', 'MigrantNativeSuffrageLaw.Granted')]))
M6 = (IG, '=> SeatVoice(r, p, FranchiseVoice(p, s, w.Coef), w.ColonialSuffrage, w.MigrantNativeSuffrage);', '=> SeatVoice(r, p, FranchiseVoice(p, s, w.Coef), ColonialSuffrageLaw.Full, w.MigrantNativeSuffrage);')
# μ7 脅しを POP ごとの旧の式（Σ Size×闘争度×Δ算入・兵と閉じた層も数える）へ戻す（得は州の口のまま）
M7a = (PP, '                    mil[0] += regMil * d0; pop[0] += d0; mil[1] += regMil * d1; pop[1] += d1;\n',
       '                    pop[0] += d0; pop[1] += d1;\n                    foreach (var q in r.Pops) { double i0 = InterestGroups.SuffrageInclusion(r, q, ColonialSuffrageLaw.None, mig), i1 = InterestGroups.SuffrageInclusion(r, q, ColonialSuffrageLaw.OwnNationals, mig), i2 = InterestGroups.SuffrageInclusion(r, q, ColonialSuffrageLaw.Full, mig); mil[0] += q.Size * q.Militancy * (i1 - i0); mil[1] += q.Size * q.Militancy * (i2 - i1); }\n')
M7b = (PP, '                    mil[2] += regMil * d0; pop[2] += d0;\n',
       '                    pop[2] += d0;\n                    foreach (var q in r.Pops) mil[2] += q.Size * q.Militancy * (InterestGroups.SuffrageInclusion(r, q, col, MigrantNativeSuffrageLaw.Granted) - InterestGroups.SuffrageInclusion(r, q, col, MigrantNativeSuffrageLaw.None));\n')
# μ8 段を渡す口へ国の今の段を渡す（段の差が 0 になる）
M8a = (PP, 'Politics.RegionAvgSuffrageInclusion(r, ColonialSuffrageLaw.None, mig);', 'Politics.RegionAvgSuffrageInclusion(r, col, mig);')
M8b = (PP, 'Politics.RegionAvgSuffrageInclusion(r, ColonialSuffrageLaw.OwnNationals, mig).Avg;', 'Politics.RegionAvgSuffrageInclusion(r, col, mig).Avg;')
M8c = (PP, 'Politics.RegionAvgSuffrageInclusion(r, ColonialSuffrageLaw.Full, mig).Avg;', 'Politics.RegionAvgSuffrageInclusion(r, col, mig).Avg;')
M8d = (PP, 'Politics.RegionAvgSuffrageInclusion(r, col, MigrantNativeSuffrageLaw.None);', 'Politics.RegionAvgSuffrageInclusion(r, col, mig);')
M8e = (PP, 'Politics.RegionAvgSuffrageInclusion(r, col, MigrantNativeSuffrageLaw.Granted).Avg', 'Politics.RegionAvgSuffrageInclusion(r, col, mig).Avg')
# μ9 段を渡す口が兵を除かない（兵の除き方を外す）
M9 = (PO, 'foreach (var p in r.Pops) if (!p.IsSoldier) { inc += InterestGroups.SuffrageInclusion(r, p, colonial, migrant) * p.Size;',
      'foreach (var p in r.Pops) if (true) { inc += InterestGroups.SuffrageInclusion(r, p, colonial, migrant) * p.Size;')
MUTS = [
    ('mu1_colonial_goto_suffrage', [M1]),
    ('mu2_no_loss', [M2]),
    ('mu3_migrant_fixed', [M3]),
    ('mu4_no_ai_rows', [M4a, M4b]),
    ('mu5_home_inclusion_copy', [M5]),
    ('mu6_seatvoice_not_delegating', [M6]),
    ('mu0_old_rules', [M0_PP, M4a, M4b]),
    ('mu7_threat_per_pop_old', [M7a, M7b]),
    ('mu8_stage_mouth_reads_current', [M8a, M8b, M8c, M8d, M8e]),
    ('mu9_mouth_counts_soldiers', [M9]),
]
FILES = [PP, SP, IG, PO]


def edit(rel, old, new):
    p = os.path.join(TREE, rel)
    b = open(p, 'rb').read()
    crlf = b'\r\n' in b
    s = b.decode('utf-8').replace('\r\n', '\n')
    if s.count(old) != 1:
        raise SystemExit(f'{rel}: 置き換え元の数 {s.count(old)}')
    s = s.replace(old, new)
    if crlf:
        s = s.replace('\n', '\r\n')
    open(p, 'wb').write(s.encode('utf-8'))


os.makedirs(OUT, exist_ok=True)
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
summary = []
for name, edits in MUTS:
    if only and name not in only:
        continue
    subprocess.run(['git', '-C', TREE, 'checkout', '--'] + FILES, check=True)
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
    lines = [f'# {name} rc={r.returncode}', diff.replace('\r', ''), '## 試験ごと'] + [f'{k}\t{v}' for k, v in sorted(res.items())]
    tail = [l for l in log.splitlines() if 'error' in l and 'warning' not in l][:5] + [l for l in log.splitlines() if '合計' in l or 'Total' in l][-2:]
    lines += ['## 末'] + tail
    open(os.path.join(OUT, name + '.txt'), 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
    summary.append((name, r.returncode, res))
subprocess.run(['git', '-C', TREE, 'checkout', '--'] + FILES, check=True)
tests = sorted({k for _, _, res in summary for k in res})
with open(os.path.join(OUT, 'table.txt'), 'wb') as f:
    f.write(('突然変異\t' + '\t'.join(t.split('.')[-1][:24] for t in tests) + '\n').encode('utf-8'))
    for name, rc, res in summary:
        f.write((name + '\t' + '\t'.join(res.get(t, 'n/a') for t in tests) + '\n').encode('utf-8'))
open(os.path.join(OUT, 'done.mark'), 'wb').write(b'done\n')
