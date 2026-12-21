# (2104) c315ss 突然変異の台本（使い捨ての木で 1 本ずつ当てて戻す）。
# 使い方: python -I -X utf8 mut.py <使い捨ての木> <成果物のフォルダ> <出力 tsv> [突然変異の名 ...]
# 各突然変異：ファイルの文字列を 1 か所だけ置き換え → 試験の束をビルド → 単体の機構の試験（SubsistenceFirstTests・RetiredNameRosterTests）を回す → trx から赤の試験を拾う → git checkout で戻す。
import os, re, subprocess, sys

ES = 'PriceOfBread.SimCore/EconomyStep.cs'
MUT = {
    'M0': [],
    'M1': [(ES, 'SubsQ[gd.Id] = Catalog.FarmLaborPerOutputOf(g) * y; SubsC[gd.Id] = c;', 'SubsQ[gd.Id] = Catalog.FarmLaborPerOutputOf(g) * y; SubsC[gd.Id] = 0.0 * c;')],
    'M2': [(ES, 'lStar += nj * (SubsQ[id] + SubsC[id] * hh);', 'lStar += nj * (SubsQ[id] + SubsC[id] * hs);')],
    'M3': [(ES, 'lStar += nj * (SubsQ[id] + SubsC[id] * hh);', 'lStar += nj * (SubsQ[id] + SubsC[id] * 1.0);')],
    'M4': [(ES, 'lStar += nj * (SubsQ[id] + SubsC[id] * hh);', 'lStar += nj * (SubsQ[id] * hh + SubsC[id] * hh);')],
    'M5': [(ES, 'scratch.SsF[cg] += f; scratch.Made[cg] += f; scratch.ActSum[cg] += f; produced[cg] += f;', 'scratch.SsF[cg] += f; produced[cg] += f;')],
    'M6': [(ES, 'region.Pops[scratch.SsFi].EarnedPerMonth += new MoneyPerMonth(revenue[gi] * SurplusShare(f, scratch.ActSum[gi]));', '_ = revenue[gi] * SurplusShare(f, scratch.ActSum[gi]);')],
    'M7': [(ES, 'region.Pops[scratch.SsFi].EarnedPerMonth += new MoneyPerMonth(revenue[gi] * SurplusShare(f, scratch.ActSum[gi]));',
            '{ double pay = revenue[gi] * SurplusShare(f, scratch.ActSum[gi]); revenue[gi] -= pay; region.Pops[scratch.SsFi].EarnedPerMonth += new MoneyPerMonth(pay); }')],
    # M7b（追記 2・反証役の低）：農家の払いを作り手の分けの周より前に置き、売上から引いてから作り手へ分ける（商人の取り分の型）＝S6 で赤のはず
    'M7b': [(ES, '        List<Producer>? retiring = null;', '        if (scratch.SsFi >= 0) for (int gi = 0; gi < ng; gi++) { double f = scratch.SsF[gi]; if (!(f > 0) || producerCount[gi] == 0) continue; double pay = revenue[gi] * SurplusShare(f, scratch.ActSum[gi]); revenue[gi] -= pay; region.Pops[scratch.SsFi].EarnedPerMonth += new MoneyPerMonth(pay); }\n        List<Producer>? retiring = null;'),
            (ES, 'region.Pops[scratch.SsFi].EarnedPerMonth += new MoneyPerMonth(revenue[gi] * SurplusShare(f, scratch.ActSum[gi]));', '_ = f;')],
    'M8': [(ES, 'region.LastSubsistenceOutput += sub;', 'region.LastSubsistenceOutput += sub * (scratch.SsHh > 0 ? scratch.SsH / scratch.SsHh : 1.0);')],
    'M9': [(ES, 'p.SubsistenceValuePerMonth += new MoneyPerMonth(sub * m.Price); }', 'p.SubsistenceValuePerMonth += new MoneyPerMonth((sub > p.GoodNeed ? p.GoodNeed : sub) * m.Price); }')],
    'M10': [(ES, '            }\n            mNeed = nNeed * (1.0 - p.SubsistenceShare * sc.SsHh);',
             '                mNeed += gn * Math.Max(0.0, 1.0 - p.SubsistenceShare * sc.StapleSelf[id]);\n            }')],
    'M11': [(ES, 'double fill = eK > 0 ? eAll / eK : 0.0;', 'double fill = eK > 0 ? 1.0 : 0.0;')],
    'M12': [(ES, '{ scratch.SsT += scratch.SsRem; s.Capacity = c0 - scratch.SsRem; scratch.SsRem = 0; }', '{ scratch.SsT += scratch.SsRem; s.Capacity = c0; scratch.SsRem = 0; }')],
    'M13': [(ES, '(m.LastProduced - m.LastSold) / (m.LastProduced + tk)', '(m.LastProduced - m.LastSold) / m.LastProduced')],
    'M14': [('PriceOfBread.SimCore/Model.cs', '    [System.NonSerialized] public double SubsistenceShare;', '    public double SubsistenceBasis;\n    [System.NonSerialized] public double SubsistenceShare;')],
    'M15': [(ES, 'if (dormant[pi] != 1 && s.GoodId >= 0 && s.GoodId < ng) row[s.GoodId] = true;', 'if (s.GoodId >= 0 && s.GoodId < ng) row[s.GoodId] = true;')],
    'M16': [(ES, '                s.HeadsLastMonth *= s.Capacity / c0;\n', '                s.HeadsLastMonth *= s.Capacity / c0; s.Output *= s.Capacity / c0;\n')],
}

def sh(cmd, cwd):
    return subprocess.run(cmd, cwd=cwd, shell=True, capture_output=True, text=True, encoding='utf-8', errors='replace')

def main():
    tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
    names = sys.argv[4:] or list(MUT)
    res_dir = os.path.join(art, 'trx')
    os.makedirs(res_dir, exist_ok=True)
    with open(out, 'a', encoding='utf-8', newline='\n') as fo:
        for name in names:
            files = set()
            ok = True
            for f, a, b in MUT[name]:
                p = os.path.join(tree, f)
                s = open(p, 'rb').read().decode('utf-8')
                if s.count(a) != 1:
                    fo.write(f'{name}\tAPPLY-FAIL\t{f}\t{s.count(a)}\n'); fo.flush(); ok = False; break
                open(p, 'wb').write(s.replace(a, b).encode('utf-8')); files.add(f)
            if ok:
                b = sh(f'dotnet build PriceOfBread.Tests -c Release --artifacts-path "{art}" -nologo', tree)
                if b.returncode != 0:
                    fo.write(f'{name}\tBUILD-FAIL\t\t\n'); fo.flush()
                else:
                    trx = f'{name}.trx'
                    sh(f'dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "{art}" --filter "FullyQualifiedName~SubsistenceFirstTests|FullyQualifiedName~RetiredNameRosterTests" --logger "trx;LogFileName={trx}" --results-directory "{res_dir}"', tree)
                    t = open(os.path.join(res_dir, trx), encoding='utf-8').read()
                    failed = sorted(set(re.sub(r'^PriceOfBread\.Tests\.', '', m) for m in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="Failed"', t)))
                    total = len(re.findall(r'<UnitTestResult ', t))
                    fo.write(f'{name}\t{"RED" if failed else "GREEN"}\t{total}\t{" / ".join(failed)}\n'); fo.flush()
            for f in files:
                sh(f'git checkout -- "{f}"', tree)
    return 0

if __name__ == '__main__':
    sys.exit(main())
