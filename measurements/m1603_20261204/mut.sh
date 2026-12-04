cd D:/PoB_work/wt_c183ig
S=PriceOfBread.SimCore/Instruments
out=measurements/m1603_20261204/mutation.txt
echo "(1603) 突然変異：足した門を 1 つずつ外す（外した木でビルドし 2 本の Fact だけ回す・外したら git checkout で戻す）" > $out
run() { # name file old new
  python -I -X utf8 D:/PoB_work/c183ig_work/rep.py "$2" "$3" "$4" || { echo "$1 置き換え失敗" >> $out; return; }
  dotnet build PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c183ig_art > D:/PoB_work/c183ig_work/mb.txt 2>&1
  dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path D:/PoB_work/c183ig_art --filter "FullyQualifiedName~LrlockClassStockEpiBurscanFiscalBuildNothing|FullyQualifiedName~FiscalMonthRowsAreNotBuilt" > D:/PoB_work/c183ig_work/mt.txt 2>&1
  echo "$1: $(grep -E '^(成功|失敗)!' D:/PoB_work/c183ig_work/mt.txt | cut -c1-80) / 赤の試験: $(grep -E '^\s+(失敗|X) ' D:/PoB_work/c183ig_work/mt.txt | cut -c1-120 | tr '\n' ' ')" >> $out
  git checkout -- "$2"
}
run "M1 Tg.Lrlock の門を外す" $S/InstrumentsLrlock.cs "if (!Tg.Lrlock) return;" "if (false) return;"
run "M2 Tg.Class の門を外す" $S/Instruments.cs "if (!Tg.Class) return;" "if (false) return;"
run "M3 Tg.Stock の門を外す" $S/Instruments.cs "if (!Tg.Stock) return;" "if (false) return;"
run "M4 Tg.Epi の門を外す" $S/InstrumentsEpi.cs "if (!Tg.Epi) return;" "if (false) return;"
run "M5 Tg.Burscan の門を外す" $S/InstrumentsBur.cs "if (!Tg.Burscan) return;" "if (false) return;"
run "M6 Tg.Fiscal の門を外す" $S/Instruments.cs "if (Tg.Fiscal && IsPicked(w, st)" "if (IsPicked(w, st)"
echo done >> $out
touch D:/PoB_work/c183ig_work/mut.done
