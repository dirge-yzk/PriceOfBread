cd D:/PoB_work/c318tc_work/t_base
F=PriceOfBread.Tests/InstrumentHookClosureTests.cs
python -I -X utf8 -c "
p='$F'; s=open(p,'rb').read().decode('utf-8')
a='foreach (var nn in sim.Nations) nn.World.TriggerEpidemic(sim.Coef, 1.0);'; b='{ }'
assert s.count(a)==1; open(p,'wb').write(s.replace(a,b).encode('utf-8'))"
r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_base --filter "FullyQualifiedName~InstrumentHookClosureTests.FullRunWritesManyTables" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS|前提が起きない" | cut -c1-220 | tr '\n' ' ')
echo -e "M5fix\t$r" >> ../mut3_tc_raw.tsv
cp D:/PoB_work/wt_c318tc/$F $F
echo done > ../mut4.done
