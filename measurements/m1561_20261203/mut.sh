cd D:/PoB_work/wt_c175zf
O=D:/PoB_work/c175zf_work/mut_out.txt; : > $O
T=PriceOfBread.Tests/FlagLifeTableTests.cs
run() { dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c175zf_art --filter "FullyQualifiedName~FlagLifeTableTests" 2>&1 | grep -aE "^(成功|失敗)!|^  失敗 " | head -4 >> $O; }
m() { echo "== $1" >> $O; python -I D:/PoB_work/c175zf_work/mutpy.py "$2" "$3" "$4"; run; git checkout -q $2; }
m "M1 bool を母集合から落とす" $T " || f.FieldType == typeof(bool) || f.FieldType == typeof(Share)" " || f.FieldType == typeof(Share)"
m "M2 Share を落とす" $T "f.FieldType == typeof(bool) || f.FieldType == typeof(Share)" "f.FieldType == typeof(bool)"
m "M3 int を落とす" $T "f.FieldType == typeof(int) || " ""
m "M4 表の FleetContactPerGdp の行を外す" scripts/instruments/flags/flag_life.tsv "FleetContactPerGdp	1	旗	不明	不明	(1561) c175zf
" ""
echo "== M5 filters.sh から RetiredNameRosterTests を外す(selftest)" >> $O
sed_free=$(python -I - <<'PY'
b=open('D:/PoB_work/wt_c175zf/scripts/instruments/suite/filters.sh','rb').read().replace(b' RetiredNameRosterTests"',b'"')
open('D:/PoB_work/c175zf_work/filters_m5.sh','wb').write(b)
PY
)
bash scripts/instruments/tools/filters_selftest.sh D:/PoB_work/c175zf_work/filters_m5.sh 2>&1 | tail -1 >> $O
echo fin >> $O; echo done > D:/PoB_work/c175zf_work/mut.done
