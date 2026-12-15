cd D:/PoB_work/wt_c272sh
out=measurements/m1932_20261216_mutations_sh.txt
echo "m1932 突然変異（線 c272sh・各変異は同じ木で適用→試験→git checkout で戻す）" > $out
run() { # name file from to
  python -I -X utf8 -c "
import sys
p,a,b=sys.argv[1:4]
d=open(p,'rb').read(); a=a.encode(); b=b.encode(); assert d.count(a)==1,a; open(p,'wb').write(d.replace(a,b))" "$2" "$3" "$4"
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c272sh_work/art --filter "FullyQualifiedName~NationShip|FullyQualifiedName~RkInstrumentTests" > D:/PoB_work/c272sh_work/m_$1.log 2>&1
  echo "$1 : $(grep -E '^(成功|失敗)!' D:/PoB_work/c272sh_work/m_$1.log | tail -1) / 赤の試験: $(grep -E '^\s+(失敗|X) ' D:/PoB_work/c272sh_work/m_$1.log | cut -c1-90 | tr '\n' ';')" >> $out
  git checkout -- "$2"
}
S=PriceOfBread.SimCore/Instruments/InstrumentsSh.cs
run M1_coef0 $S "coef += inp.QtyPerOutput;" "coef += 0 * inp.QtyPerOutput;"
run M2_sold_as_demand $S "sold += r.Markets[gi].LastSold;" "sold += r.Markets[gi].LastDemand;"
run M3_no_steam $S "foreach (int gi in ship)" "foreach (int gi in ship.Take(1))"
run M4_no_cols PriceOfBread.SimCore/Instruments/Instruments.cs "cols.AddRange(NationShCols(w));" ""
echo done > D:/PoB_work/c272sh_work/mut.done
