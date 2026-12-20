t=$1
cd D:/PoB_work/c318tc_work/t_$t
F=PriceOfBread.Tests/InstrumentHookClosureTests.cs
for seed in 1796 1797 1798; do
  python -I -X utf8 -c "
import sys
p='$F'; s=open(p,'rb').read().decode('utf-8'); s=s.replace('RunSeed = 1796UL','RunSeed = $seed' + 'UL'); open(p,'wb').write(s.encode('utf-8'))"
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_$t --filter "FullyQualifiedName~InstrumentHookClosureTests|FullyQualifiedName~PolicyPoliticsTests|FullyQualifiedName~TaxChainMechanismTests" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-220 | tr '\n' ' ')
  echo -e "$t\t$seed\t$r" >> ../seeds_tc_raw.tsv
  git checkout -q -- $F && cp D:/PoB_work/wt_c318tc/$F $F
done
echo done > ../seeds_$t.done
