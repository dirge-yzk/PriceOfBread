# (2130) c321mu M4（速度 1）と M5（速度 0）を当てて TaxChainMechanismTests の赤の Assert を読む（m2122 の表の理由の確かめ）
W=D:/PoB_work/c321mu_work
cd D:/PoB_work/wt_c321mu_mut
cp D:/PoB_work/wt_c321mu/scripts/instruments/c321mu/mut.py scripts/instruments/c321mu/mut.py
for m in m4 m5; do
  python -I -X utf8 scripts/instruments/c321mu/mut.py $m
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c321mu_art --filter "FullyQualifiedName~TaxChainMechanismTests" > $W/out_$m.txt 2>&1
  git checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
done
echo done > $W/m45.done
