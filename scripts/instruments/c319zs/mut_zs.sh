#!/usr/bin/env bash
# (2123) split_suite.sh の 0 件・0 バイトの穴の突然変異の確かめ（ビルドしない・偽の dotnet）。
#   bash scripts/instruments/c319zs/mut_zs.sh <作業フォルダ（D:/…）> <出力の tsv>
W=$(cygpath -u "${1:?作業フォルダ}"); OUT=${2:?tsv}; R=$(cd "$(dirname "$0")/../../.." && pwd)
S=$R/scripts/instruments; mkdir -p $W/bin
cp $S/c319zs/fake_dotnet.sh $W/bin/dotnet; chmod +x $W/bin/dotnet
printf 'SPLIT_NAMES="A B"\nsplit_filter() { echo "Name~$1"; }\npob_filter() { :; }\n' > $W/filters_fake.sh
mk() { # <名> <python の置換 旧> <新>
  T=$W/tree_$1; rm -rf $T; mkdir -p $T/scripts/instruments/suite
  cp $S/suite/split_one.sh $S/suite/trx_sum.py $T/scripts/instruments/suite/
  printf '#!/usr/bin/env bash\necho "savetest OK" > $POB_WORK/savetest.txt; echo "leakhunt OK" > $POB_WORK/leakhunt.txt\n' > $T/scripts/instruments/saveleak.sh
  printf '#!/usr/bin/env bash\nexit 0\n' > $T/scripts/instruments/suite/saveleak_ok.sh
  python -I -X utf8 -c "
import sys
s=open(sys.argv[1],'rb').read().decode('utf-8'); o,n=sys.argv[3],sys.argv[4]
if o: assert o in s, o
s=s.replace(o,n) if o else s
open(sys.argv[2],'wb').write(s.encode('utf-8'))" $S/suite/split_suite.sh $T/scripts/instruments/suite/split_suite.sh "$2" "$3"
}
: > $OUT; printf 'ラベル\texit\tsuite.done\tRED の行\n' >> $OUT
run() { # <ラベル> <木> <環境...>
  L=$1; T=$2; shift 2; K=$W/wk_$L; rm -rf $K; mkdir -p $K
  env "PATH=$W/bin:$PATH" "FILTERS_SH=$W/filters_fake.sh" SKIPINS=1 "$@" bash $W/tree_$T/scripts/instruments/suite/split_suite.sh $K > /dev/null 2>&1; E=$?
  printf '%s\t%s\t%s\t%s\n' "$L" "$E" "$(cat $K/suite.done 2>/dev/null)" "$(grep -E '^(RED|FullLength は|FullLength：)' $K/suite.txt | cut -c1-60 | tr '\n' '|')" >> $OUT
}
mk ok "" ""
mk m1 'Category=FullLength" --logger' 'Category=NoSuchXx" --logger'
mk m2 'PriceOfBread.Tests.Ui -c Release --artifacts-path $A --no-build --logger' 'PriceOfBread.Tests.Uix -c Release --artifacts-path $A --no-build --logger'
mk m3 'ZF=""; ' 'rm -f $WK/trx/tests_B.trx; ZF=""; '
mk m4 'ZF=""; ' 'rm -f $WK/trx/full.trx; ZF=""; '
run M0_正 ok
run M1_Fullの字が当たらない m1
run M2_Uiの道が壊れ m2
run M3_trx_Bを消す m3
run M4_full_trxを消す m4
run M5_Aの出力0バイト ok FAKE_SILENT_A=1
run M6_SKIPFULL ok SKIPFULL=1
run M7_FullLengthが0件 ok FAKE_LF=0
cat $OUT
