# (2080) c308lm 追記2 の読み：線の木（線 B なし）に盤 2 の読みを当て、次に μ1、次に μ3c（μ3＋盤 1 の (d) の 2 つの Assert を外す）を回す。
# 呼び方：bash scripts/instruments/c308lm/p2.sh <使い捨ての木（線の木の頭から切る）> <作業フォルダ> <線の木>
T=$1; W=$2; L=$3; A=D:/PoB_work/c308lm_art_pm; M=$L/scripts/instruments/c308lm
cp $M/LmBoard2ProbeTests.cs.txt $T/PriceOfBread.Tests/LmBoard2ProbeTests.cs
W=$W TREE=$T ART=$A TAG=b2m F="FullyQualifiedName~LmBoard2ProbeTests" bash $M/t1.sh
python -I -X utf8 $M/mutate_lm.py $T mu1 > $W/b2mmu1.apply 2>&1
W=$W TREE=$T ART=$A TAG=b2mmu1 F="FullyQualifiedName~LmBoard2ProbeTests" bash $M/t1.sh
cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs && rm -f PriceOfBread.Tests/LmBoard2ProbeTests.cs
for k in mu3 mu3c1 mu3c2; do python -I -X utf8 $M/mutate_lm.py $T $k >> $W/mu3c.apply 2>&1; done
W=$W TREE=$T ART=$A TAG=mu3c F="FullyQualifiedName~HouseholdLumberRingTests" bash $M/t1.sh
cd $T && git checkout -q -- PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.Tests/HouseholdLumberRingTests.cs
echo "rc=0 $(date +%T)" > $W/p2all.done
