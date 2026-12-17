#!/usr/bin/env bash
# (1997) c287hc 突然変異 M1〜M3（同じ木に一度に入れ、3 つの試験を回し、git checkout で戻す・コミットしない）
cd D:/PoB_work/wt_c287hc
W=D:/PoB_work/c287hc_work; A=D:/PoB_work/c287hc_art; R=scripts/instruments/tools/replace1.py
rm -f $W/mut.done
python -I -X utf8 $R PriceOfBread.SimCore/MultiNationSim.cs 'bool par = ParallelDays && Nations.Count > 1' 'bool par = true && Nations.Count > 1' > $W/mut.log 2>&1
python -I -X utf8 $R PriceOfBread.SimCore/Fiscal.cs 'Math.Max(0, c.BondBaseRatePerYear.Value / Math.Max(1e-9, w.GovBondRatePerYear.Value))' 'Math.Clamp(c.BondBaseRatePerYear.Value / Math.Max(1e-9, w.GovBondRatePerYear.Value), 0, 3.0)' >> $W/mut.log 2>&1
python -I -X utf8 - >> $W/mut.log 2>&1 <<'PY'
p='scripts/instruments/flags/flag_life.tsv'; b=open(p,'rb').read().decode('utf-8').split('\n')
for i,l in enumerate(b):
    c=l.split('\t')
    if c[0]=='CriminalClassEnabled': c[6]='後'; b[i]='\t'.join(c); print('M3 applied')
open(p,'wb').write('\n'.join(b).encode('utf-8'))
PY
git diff --numstat >> $W/mut.log
for t in DayParallelTests "FiscalTests.外資の貸し手は低金利の国ほど深い" FlagLifeTableTests; do
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --filter "FullyQualifiedName~$t" >> $W/mut_tests.log 2>&1
  echo "MUT $t rc=$?" >> $W/mut.log
done
git checkout -- PriceOfBread.SimCore/MultiNationSim.cs PriceOfBread.SimCore/Fiscal.cs scripts/instruments/flags/flag_life.tsv
echo "rc=0 $(date +%H:%M)" > $W/mut.done
