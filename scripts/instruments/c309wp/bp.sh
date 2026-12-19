# (2087) c309wp 盤 P を 1 本の木で回す（使い捨ての木に試験を写し・隔離ビルド・結果は作業フォルダへ）。
# 呼び方：bash scripts/instruments/c309wp/bp.sh <木> <札>  → D:/PoB_work/c309wp_work/bp_<札>.{txt,log,build,done}
T=$1; TAG=$2
W=D:/PoB_work/c309wp_work
S=D:/PoB_work/wt_c309wp/scripts/instruments/c309wp
rm -f $W/bp_$TAG.done $W/bp_$TAG.txt
cp $S/BoardPProbeTests.cs.txt $T/PriceOfBread.Tests/BoardPProbeTests.cs
mkdir -p $W/tmp_$TAG; export TEMP=$W/tmp_$TAG TMP=$W/tmp_$TAG
export POB_BOARDP_OUT=$W/bp_$TAG.txt
cd $T
A=$W/art_$TAG
if dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $W/bp_$TAG.build 2>&1; then
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "FullyQualifiedName~BoardPProbeTests" > $W/bp_$TAG.log 2>&1
  echo "rc=$? $(date +%T)" > $W/bp_$TAG.done
else
  echo "BUILDFAIL $(date +%T)" > $W/bp_$TAG.done
fi
rm -f $T/PriceOfBread.Tests/BoardPProbeTests.cs
