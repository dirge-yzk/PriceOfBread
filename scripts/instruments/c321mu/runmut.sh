# (2130) c321mu 変異を 1 本ずつ当てて該当クラスを回す。木は D:/PoB_work/wt_c321mu_mut（使い捨ての写し）。出力 D:/PoB_work/c321mu_work/mut_raw.tsv
T=D:/PoB_work/wt_c321mu_mut
W=D:/PoB_work/c321mu_work
cd $T
rm -f $W/mut_raw.tsv $W/mut.done
for m in base tau1 tau2 tau3 tau4 mu1 mu2 nu; do
  [ $m != base ] && python -I -X utf8 scripts/instruments/c321mu/mut.py $m
  case $m in mu*|nu|base) F="FullyQualifiedName~TaxChainMechanismTests|FullyQualifiedName~MadeOutputClearingTests";; *) F="FullyQualifiedName~TaxChainMechanismTests";; esac
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c321mu_art --filter "$F" > $W/out_$m.txt 2>&1
  r=$(grep -E "^\s+失敗 |成功!|失敗!|error CS|Assert\.|LastInputFill が|参照点が|大衆の貯蓄|対照" $W/out_$m.txt | cut -c1-200 | tr '\n' ' ')
  printf '%s\t%s\n' $m "$r" >> $W/mut_raw.tsv
  git checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
done
echo done > $W/mut.done
