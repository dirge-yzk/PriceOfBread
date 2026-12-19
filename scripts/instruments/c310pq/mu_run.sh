# (2093) 突然変異を使い捨ての木 T で順に回す。T は HEAD（旧の試験）の detached 木。
# 呼び方：bash scripts/instruments/c310pq/mu_run.sh <T> <作業フォルダ> <線の木>   （線の木＝新の試験の置き場）
T=$1; W=$2; L=$3
SRC=PriceOfBread.SimCore/Simulation.cs; TST=PriceOfBread.Tests/HouseholdPaperTests.cs
run() { # 名 試験(old|new) 変異...
  k=$1; v=$2; shift 2
  cd $T && git checkout -q -- $SRC $TST PriceOfBread.Tests/BreakDetectionTests.cs
  [ "$v" = new ] && cp $L/$TST $T/$TST
  : > $W/$k.apply
  for m in "$@"; do
    if [ "$m" = mu5 ]; then python -I -X utf8 $L/scripts/instruments/c310pq/mutate_pq.py $T mu5 >> $W/$k.apply 2>&1
    else python -I -X utf8 $L/scripts/instruments/c309wp/mutate_wp.py $T $m >> $W/$k.apply 2>&1; fi
  done
  F="FullyQualifiedName~HouseholdPaperTests|FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~HouseholdLumberRingTests|FullyQualifiedName~BreakDetectionTests" W=$W TREE=$T TAG=$k bash $L/scripts/instruments/c310pq/t1.sh
}
run old_mu5 old mu5
run new_none new
run new_mu5 new mu5
run new_mu1 new mu1
run new_mu2 new mu2
run new_mu3 new mu3
run new_mu4 new mu4
cd $T && git checkout -q -- $SRC $TST PriceOfBread.Tests/BreakDetectionTests.cs
echo "rc=0 $(date +%T)" > $W/muall.done
