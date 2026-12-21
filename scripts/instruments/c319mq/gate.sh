# 門と突然変異（(2121) c319mq）。出力：D:/PoB_work/c319mq_work/gate_raw.tsv
W=D:/PoB_work/c319mq_work
S=D:/PoB_work/wt_c319mq
H=PriceOfBread.Tests/InstrumentHookClosureTests.cs
Q=PriceOfBread.Tests/StartWarmupTests.cs
R=replace1.py
run() { # 木 ラベル フィルタ
  cd $W/t_$1 || return
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path $W/art_$1 --filter "$3" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 | tr '\n' ' ')
  printf '%s\t%s\t%s\n' "$1" "$2" "$r" >> $W/gate_raw.tsv
}
rep() { python -I -X utf8 $S/scripts/instruments/tools/replace1.py "$@" > /dev/null; }
rest() { cp $S/$H $W/t_$1/$H; cp $S/$Q $W/t_$1/$Q; }
F="FullyQualifiedName~InstrumentHookClosureTests|FullyQualifiedName~StartWarmupTests3"
for t in base md; do rest $t; run $t clean-1796 "$F"; done
for seed in 1797 1798; do
  cd $W/t_base; python -I -X utf8 -c "
p='$H'; s=open(p,'rb').read().decode('utf-8'); assert 'RunSeed = 1796UL' in s; open(p,'wb').write(s.replace('RunSeed = 1796UL','RunSeed = ${seed}UL').encode('utf-8'))"
  run base seed-$seed "FullyQualifiedName~InstrumentHookClosureTests"; rest base
done
cd $W/t_base; rep $H 'f[2] == "14"' 'f[2] == "99"'; run base M1-peace-month-assert "FullyQualifiedName~InstrumentHookClosureTests.FullRunWritesManyTables"; rest base
cd $W/t_base; rep $H 'd5.ResolvePeace(sim.Coef, new War { A = fr5!, B = pr5!, Score = 1.0 });' '_ = d5;'; run base M2-no-ResolvePeace "FullyQualifiedName~InstrumentHookClosureTests.FullRunWritesManyTables"; rest base
cd $W/t_md; rep $Q 'qingDirect <= 0.3' 'qingDirect <= 0.03'; run md M3-line-0.03 "FullyQualifiedName~StartWarmupTests3"; rest md
cd $W/t_base; rep $Q 'qingDirect <= 0.3' 'qingDirect <= 0.003'; run base M4-line-0.003 "FullyQualifiedName~StartWarmupTests3"; rest base
echo done > $W/gate.done
