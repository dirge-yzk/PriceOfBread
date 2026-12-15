#!/usr/bin/env bash
# (1896) split_suite.sh の suite.done の突然変異の確かめ（ビルドしない・偽の dotnet を PATH の先頭に置く）。
#   bash scripts/instruments/c263zs/mut_done.sh <作業フォルダ（D:/…）>
W=$(cygpath -u "${1:?作業フォルダ}"); R=$(cd "$(dirname "$0")/../../.." && pwd)
SRC=$R/scripts/instruments/suite/split_suite.sh
mk() { # <木の名前> <trap を外すか 0|1>
  T=$W/tree_$1; mkdir -p $T/scripts/instruments/suite; cp $SRC $T/scripts/instruments/suite/split_suite.sh
  [ "$2" = 1 ] && python -I -X utf8 -c "import sys;p=sys.argv[1];t=open(p,'rb').read().split(b'\n');open(p,'wb').write(b'\n'.join(l for l in t if not l.startswith(b'trap ')))" $T/scripts/instruments/suite/split_suite.sh
}
mkdir -p $W/bin
printf '#!/usr/bin/env bash\nexit ${FAKE_DOTNET_RC:-0}\n' > $W/bin/dotnet; chmod +x $W/bin/dotnet
printf 'SPLIT_NAMES="H R"\nsplit_filter() { :; }\npob_filter() { :; }\n' > $W/filters_empty.sh
run() { # <ラベル> <木> <dotnet の rc> <作業フォルダ名>
  K=$W/wk_$1; rm -rf $K; mkdir -p $K; echo "stale rc=9 old OK" > $K/suite.done
  PATH=$W/bin:$PATH FAKE_DOTNET_RC=$3 FILTERS_SH=$W/filters_empty.sh bash $W/tree_$2/scripts/instruments/suite/split_suite.sh $K > /dev/null 2>&1
  echo "$1 exit=$? suite.done=[$(cat $K/suite.done 2>/dev/null)] suite.txt末=[$(tail -1 $K/suite.txt 2>/dev/null | cut -c1-40)]"
}
mk ok 0; mk nt 1
run M0_STOP ok 0
run M2_BUILDFAIL ok 1
run M1_trapなしSTOP nt 0
