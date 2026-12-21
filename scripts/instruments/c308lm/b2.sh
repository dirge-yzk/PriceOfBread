# (2080) c308lm 盤 2：origin/main に origin/c304lb2 を merge した使い捨ての木に線の変更を当て、盤 2 の読みと (c) の 4 本を回す。次に μ1 を当てて同じ物を回す。
# 呼び方：bash scripts/instruments/c308lm/b2.sh <使い捨ての木> <作業フォルダ> <線の木>
T=$1; W=$2; L=$3
F="FullyQualifiedName~LmBoard2ProbeTests|FullyQualifiedName~FactoryTierTests.工場建設のフル走行で基礎貨幣を保存する|FullyQualifiedName~FactoryTierTests.建材が高すぎる間は着工できない|FullyQualifiedName~FranceTests.国営工場の建設と売却で基礎貨幣を保存し民営化される|FullyQualifiedName~StateFactoryTests.カウンターは意志であって実現ではない"
cp $L/scripts/instruments/c308lm/LmBoard2ProbeTests.cs.txt $T/PriceOfBread.Tests/LmBoard2ProbeTests.cs
W=$W TREE=$T ART=D:/PoB_work/c308lm_art_b2 TAG=b2 F="$F" bash $L/scripts/instruments/c308lm/t1.sh
python -I -X utf8 $L/scripts/instruments/c308lm/mutate_lm.py $T mu1 > $W/b2mu1.apply 2>&1
W=$W TREE=$T ART=D:/PoB_work/c308lm_art_b2 TAG=b2mu1 F="$F" bash $L/scripts/instruments/c308lm/t1.sh
cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs && rm -f PriceOfBread.Tests/LmBoard2ProbeTests.cs
echo "rc=0 $(date +%T)" > $W/b2all.done
