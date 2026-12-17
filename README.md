# パンの値段（Price of Bread）

1783 年から 1950 年までを動かす、経済と政治のシミュレーションゲーム。

プレイヤーは 1 つの国の政府になる。軍を動かすことも、工場に何を作れと命じることもできない。できるのは、税率を決め、法を通し、予算を配ることだけ。主食が値上がりすれば民衆は飢え、飢えれば怒り、怒りが限界を超えれば政府が倒れる。

## 状態

開発中。新しい機能の追加は止めていて、開発中に見つけた不具合の修正だけを続けている。

## ビルドと起動

.NET 10 の SDK が要る（Windows）。

```
dotnet build PriceOfBread.slnx -c Release
dotnet run --project PriceOfBread.App -c Release
```

| プロジェクト | 中身 |
|---|---|
| `PriceOfBread.SimCore` | シミュレーションの本体 |
| `PriceOfBread.App` | 画面（Avalonia） |
| `PriceOfBread.Display` | 画面に出す表と一覧（法・財政・市場・発見など） |
| `PriceOfBread.Runner` | 画面なしで回す道具（計測・初期値の書き出し） |
| `PriceOfBread.Tests`・`PriceOfBread.Tests.Ui` | 試験 |

## 開発の文書

- 開発の索引と決まりは [docs/README.md](docs/README.md)。台本や文書が〈README〉とだけ書いた所は、全てこちらを指す（このファイルではない）。
- 第三者の素材の許諾は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 利用の許諾

遊ぶこと・Mod を作って配ること・プレイ動画や配信は、断らずにしてよい。本作そのものの再配布、エンジンの改変、作者を名乗ることは禁止。詳しくは [LICENSE](LICENSE)。第三者の素材は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
