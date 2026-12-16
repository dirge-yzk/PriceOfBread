cd D:/PoB_work/wt_c280t20
for m in a b c; do
 python -I -X utf8 D:/PoB_work/c280t20_work/mut.py $m
 echo "== mutation $m" 
 dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c280t20_art --filter "FullyQualifiedName~FoodMixTests.T2" 2>&1 | grep -E "^\s*失敗 |成功!|失敗!|エラー メッセージ|SelfN|SelfPanMax|超え" | cut -c1-220
 git checkout PriceOfBread.SimCore/Instruments/InstrumentsF2.cs
done
echo "== 元の木"
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c280t20_art --filter "FullyQualifiedName~FoodMixTests.T2" 2>&1 | grep -E "成功!|失敗!"
