# 突然変異：HEAD の SimCore の写しを 1 か所ずつ壊してビルドし、試験の写しの dll だけを差し替えて、その門の試験のクラスだけを回す。mut.sh <出力>
set -u
T=D:/PoB_work/wt_c361s3; M=D:/PoB_work/c361s3_mut; W=D:/PoB_work/c361s3_work; O=$1; H=$(cd $T && git rev-parse HEAD)
rm -rf $M; mkdir -p $M/bin; cp -r $T/PriceOfBread.Tests/bin/Release/net10.0/. $M/bin/; : > $O
tree(){ rm -rf $M/src; mkdir -p $M/src; ( cd $T && git archive $1 -- $(git ls-tree --name-only $1 | grep -vE '^(measurements|docs|bgm-preview|scripts|PriceOfBread\.(App|Runner|Display|Tests|Tests\.Ui))$') ) | ( cd $M/src && tar -x ); }
one(){ # 名 説明 クラス
 local f; f=$(echo "$3" | sed 's/[^|]*/FullyQualifiedName~&/g')
 echo "== $1 $2 〔回したクラス $3〕" >> $O
 rm -rf $M/src/PriceOfBread.SimCore/bin
 if ! dotnet build $M/src/PriceOfBread.SimCore/PriceOfBread.SimCore.csproj -c Release -v q -nologo -nodeReuse:false > $M/build.log 2>&1; then echo "  ビルドできない" >> $O; grep -m3 'error' $M/build.log >> $O; return; fi
 cp $M/src/PriceOfBread.SimCore/bin/Release/net10.0/PriceOfBread.SimCore.dll $M/bin/
 ( cd $M/bin && dotnet test PriceOfBread.Tests.dll --filter "$f" --logger "console;verbosity=normal" ) > $M/test_$1.log 2>&1
 grep -aE '^ *(失敗|Failed) PriceOfBread|^ *(テストの合計数|成功|失敗|合計|Total tests|Passed|Failed) *:|MissingMethod' $M/test_$1.log | sed 's/ \[[^]]*\]$//' | sort -u | sed 's/^ */  /' >> $O; }
A='ClearingQuarterFreezeTests|NavalAttritionOrderTests|EpidemicSourceYearsTests|EpidemicTransmissionOrderTests|EpidemicByUrbanContactTests'
echo "(2312) c361s3 突然変異。木 $H・着手前 8588e338f73e2e7c1ac4451779896cba9ab4720b" >> $O
tree HEAD; one m0 '対照（字を変えない）' "$A"
while IFS='#' read -r k d c; do [ -z "$k" ] && continue; tree HEAD; python -I -X utf8 $W/mut_edit.py $k $M/src/PriceOfBread.SimCore/ >> $O 2>&1 || { echo "== $k 壊せない" >> $O; continue; }; one "$k" "$d" "$c"; done <<'L'
m1#割合を出すそばから艦の物差しを減らす#NavalAttritionOrderTests
m2#控えて渡す四半期から 1 を引く#ClearingQuarterFreezeTests
m3#四半期の末の清算だけ〈今の暦−1〉で渡す#ClearingQuarterFreezeTests
m4#開幕の年で始めない#EpidemicSourceYearsTests
m5#感染源でない国も減らす#EpidemicSourceYearsTests|EpidemicTransmissionOrderTests
m6#感染窓の減りを年の頭の決算にも残す#EpidemicSourceYearsTests
m7#敵の居ない国も沈める#NavalAttritionOrderTests
L
tree 8588e338f73e2e7c1ac4451779896cba9ab4720b; one m8 '何もしない実装＝着手前の SimCore の dll' "$A"
echo "おわり $(date '+%F %T')" >> $O
