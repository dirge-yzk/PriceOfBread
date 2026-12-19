(2078) c307fk 突然変異の結果（署名 Claude Sonnet 5.5）
mu1  倒産の条件を常に偽：BankruptReentryShortage ほか 6 クラスは緑のまま（それらは倒産の発生を主張しない）＝穴の名乗り
mu1b 同じ変異で FactoryEquipmentTests を回す：赤 1（倒産の遷移で設備が消えない…）＝門 μ1 はこれで成立
mu2  名簿の行を外し名を書き戻す：緑（行が無いので当然・台本の取り違え）
mu2b 名簿の行は残し名を書き戻す：赤 1（廃止した名を読む行の数は名簿の許可表のとおり）＝門 μ2
mu3  Coefficients に bool の欄を 1 つ足す：赤 2（FlagLifeTableTests）＝門 μ3
全試験：suite.txt（頭 cb65c5063・Tests 3898＋Ui 362＝4260・FullLength 6 緑）。赤は 1（旗の寿命の表の行の数の下限 82・直して 12 本緑）。試験の数は 4260 のまま。
SimCore の差は cb65c5063 の後 0 行。
