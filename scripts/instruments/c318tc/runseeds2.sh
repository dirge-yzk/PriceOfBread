cd D:/PoB_work/c318tc_work
F=PriceOfBread.Tests/InstrumentHookClosureTests.cs
for t in base md; do for seed in 1797 1798; do
 ( cd t_$t && python -I -X utf8 -c "
p='$F'; s=open(p,'rb').read().decode('utf-8'); open(p,'wb').write(s.replace('RunSeed = 1796UL','RunSeed = $seed' + 'UL').encode('utf-8'))"
  r=$(cd t_$t && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_$t --filter "FullyQualifiedName~InstrumentHookClosureTests.FullRunWritesManyTables" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 | tr '\n' ' ')
  echo -e "$t\t$seed\t$r" >> seeds2_tc_raw.tsv
  cp D:/PoB_work/wt_c318tc/$F t_$t/$F )
done; done
echo done > seeds2.done
