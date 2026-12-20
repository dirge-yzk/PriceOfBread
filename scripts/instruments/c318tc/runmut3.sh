cd D:/PoB_work/c318tc_work
F=PriceOfBread.Tests/InstrumentHookClosureTests.cs
flt="FullyQualifiedName~InstrumentHookClosureTests.FullRunWritesManyTables"
for t in md base; do
  r=$(cd t_$t && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_$t --filter "$flt" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 | tr '\n' ' ')
  echo -e "$t\tclean\t$r" >> mut3_tc_raw.tsv
done
cd t_base
for m in M4 M5; do
  python -I -X utf8 -c "
p='$F'; s=open(p,'rb').read().decode('utf-8')
if '$m'=='M4': a='d5.ResolvePeace(sim.Coef, new War { A = fr5!, B = pr5!, Score = 1.0 });'; b='_ = d5;'
else: a='foreach (var nn in sim.Nations) nn.World.TriggerEpidemic(sim.Coef, 1.0);'; b=''
assert s.count(a)==1; open(p,'wb').write(s.replace(a,b).encode('utf-8'))"
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_base --filter "$flt" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS|前提が起きない" | cut -c1-220 | tr '\n' ' ')
  echo -e "$m\t$r" >> ../mut3_tc_raw.tsv
  cp D:/PoB_work/wt_c318tc/$F $F
done
echo done > ../mut3.done
