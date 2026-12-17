# (1984) c285m2 突然変異を順に回す：bash mut.sh <使い捨ての木> <成果物の道> <出力フォルダ>
# 木は git worktree add --detach で切った写し。突然変異ごとに当てて Tests をビルドし、対象の試験を回し、git checkout で戻す。
T=$1; ART=$2; O=$3; SP="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
mkdir -p $O
for k in m1 m2 m3 m4 m5; do
  case $k in
    m4) F="FullyQualifiedName~MilitancyLossFamineTests|FullyQualifiedName~TerritoryTests" ;;
    m5) F="FullyQualifiedName~MilitancyLossFamineTests|FullyQualifiedName~UnificationPeaceAnnexTests" ;;
    *)  F="FullyQualifiedName~MilitancyLossFamineTests" ;;
  esac
  (cd $T && git checkout -q -- PriceOfBread.SimCore) || exit 1
  python -I -X utf8 $SP/mut.py $T $k > $O/$k.log 2>&1 || { echo "MUTFAIL $k" >> $O/$k.log; continue; }
  (cd $T && dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path $ART -nologo -v q) >> $O/$k.build.log 2>&1
  (cd $T && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --no-build --artifacts-path $ART --filter "$F") >> $O/$k.log 2>&1
  echo "rc=$?" >> $O/$k.log
done
(cd $T && git checkout -q -- PriceOfBread.SimCore)
echo done > $O/mut.done
