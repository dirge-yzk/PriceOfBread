#!/usr/bin/env bash
# (1921) 合流：pn の突然変異 2 本を使い捨ての木で回し直す（反証役 v の中 1）
W=D:/PoB_work/m1921_work; T=$W/mutpn; OUT=$W/mut_pn.txt
git -C D:/PoB_work/wt_m1921 worktree add --detach $T 7511314d8 > $W/mutpn_add.log 2>&1
F=$T/PriceOfBread.SimCore/Fiscal.cs
OLD='double pensionLevel = w.SocialSecurityLaw == SocialSecurityLaw.Pension ? 1.0 : 0.0;'
echo "# (1921) pn の突然変異（木 7511314d8 の写し・Fiscal.cs の水準の行・SmallFixes471Tests を回す）" > $OUT
for m in none one zero; do
  case $m in none) NEW="$OLD";; one) NEW='double pensionLevel = 1.0;';; zero) NEW='double pensionLevel = 0.0;';; esac
  git -C $T checkout -q -- PriceOfBread.SimCore/Fiscal.cs
  python -I -X utf8 $T/scripts/instruments/tools/replace1.py "$F" "$OLD" "$NEW" > /dev/null 2>&1 || [ $m = none ]
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path $W/mutpn_art --filter "FullyQualifiedName~SmallFixes471Tests" --logger "trx;LogFileName=$m.trx" --results-directory $W/mutpn_trx > $W/mutpn_$m.log 2>&1
  echo "== $m rc=$?" >> $OUT
  grep -E '^\s+失敗 |合計:' $W/mutpn_$m.log >> $OUT
done
git -C $T checkout -q -- PriceOfBread.SimCore/Fiscal.cs
git -C D:/PoB_work/wt_m1921 worktree remove --force $T
echo MUTDONE >> $OUT
