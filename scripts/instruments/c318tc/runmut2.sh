cd D:/PoB_work/c318tc_work/t_base
F=PriceOfBread.Tests/InstrumentHookClosureTests.cs
for m in M4 M5; do
  python -I -X utf8 -c "
p='$F'; s=open(p,'rb').read().decode('utf-8')
if '$m'=='M4': a='d5.ResolvePeace(sim.Coef, new War { A = fr5!, B = pr5!, Score = 1.0 });'; b='_ = d5;'
else: a='foreach (var nn in sim.Nations) nn.World.TriggerEpidemic(sim.Coef, 1.0);'; b=''
assert s.count(a)==1; open(p,'wb').write(s.replace(a,b).encode('utf-8'))"
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_base --filter "FullyQualifiedName~InstrumentHookClosureTests" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 | tr '\n' ' ')
  echo -e "$m\t$r" >> ../mut2_tc_raw.tsv
  git checkout -q -- $F && cp D:/PoB_work/wt_c318tc/$F $F
done
echo done > ../mut2.done
