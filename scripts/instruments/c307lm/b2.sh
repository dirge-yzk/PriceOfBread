W=D:/PoB_work/c307lm_work
T=$W/b2_tree
F="FullyQualifiedName~LmBoard2ProbeTests|FullyQualifiedName~FactoryTierTests.工場建設のフル走行で基礎貨幣を保存する|FullyQualifiedName~FactoryTierTests.建材が高すぎる間は着工できない|FullyQualifiedName~FranceTests.国営工場の建設と売却で基礎貨幣を保存し民営化される|FullyQualifiedName~StateFactoryTests.カウンターは意志であって実現ではない"
cp $W/probe/LmBoard2ProbeTests.cs $T/PriceOfBread.Tests/
TREE=$T ART=D:/PoB_work/c307lm_art_b2 TAG=b2 F="$F" bash $W/t1.sh
cd $T && git apply -R $W/lm_sim.diff
TREE=$T ART=D:/PoB_work/c307lm_art_b2 TAG=b2mu1 F="$F" bash $W/t1.sh
cd $T && git apply $W/lm_sim.diff
rm -f $T/PriceOfBread.Tests/LmBoard2ProbeTests.cs
echo "rc=0 $(date +%T)" > $W/b2all.done
