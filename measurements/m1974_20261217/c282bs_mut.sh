cd D:/PoB_work/wt_c282bs || exit 2
OUT=D:/PoB_work/wt_c282bs/measurements/m1972_20261217_mut_bs.txt; : > $OUT
F=PriceOfBread.SimCore/Instruments/InstrumentsBuyShadow.cs
mut() { python -I -X utf8 -c "
import sys;p=sys.argv[1];b=open(p,'rb').read().decode();o='if (!(gate > 0)) o = 0;';assert b.count(o)==1;open(p,'wb').write(b.replace(o,sys.argv[2]).encode())" $F "$2"
  echo "== $1" >> $OUT
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c282bs_art --filter "FullyQualifiedName~InstrumentsBuyShadowGateTests" 2>&1 | grep -E "^(成功|失敗)!" | cut -c1-120 >> $OUT
  git checkout -q -- $F; }
mut MB1_旧の字へ戻す 'if (!baumol && !(gate > 0)) o = 0;'
mut MB2_未発明の枝を消す 'if (false) o = 0;'
mut MB3_条件を壊す 'if (gate < 0) o = 0;'
git worktree add -q D:/PoB_work/c282bs_work/mtree HEAD
bash scripts/instruments/c112tt/mutate.sh D:/PoB_work/c282bs_work/mtree D:/PoB_work/c282bs_work/m1.txt M1_未発明の枝を消す
{ echo "== mutate.sh M1"; cat D:/PoB_work/c282bs_work/m1.txt; } >> $OUT
echo done > D:/PoB_work/c282bs_work/mut.done
