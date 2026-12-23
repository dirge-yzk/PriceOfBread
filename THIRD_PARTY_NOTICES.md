# 第三者の素材の表記

このリポジトリが同梱・利用している第三者の素材と、その許諾の種類。

| 素材 | 使いみち | 許諾 | 備考 |
| --- | --- | --- | --- |
| Noto Sans JP（NotoSansJP-VF.ttf） | 画面の日本語の字体 | SIL Open Font License 1.1 | 許諾の文は `PriceOfBread.App/Assets/Fonts/FONT_NOTICES.md` に写した。同梱している |
| Times New Roman | 画面の英数字の字体 | Monotype の権利（Windows 付属） | **同梱しない**。システムの字体を名指すだけ |
| Inter（Avalonia.Fonts.Inter） | 標準の字体の部品（画面の字体の指定では Noto Sans JP が先） | SIL Open Font License 1.1 | NuGet 部品として読み込む |
| 背景の絵画（`PriceOfBread.App/Assets/moonlit.jpg`） | タイトル画面・国選択の背景 | パブリックドメイン（著作権切れ） | 仮：Joseph Wright of Derby（1734〜1797）『Moonlit Landscape（月夜の風景）』1793 年ごろ。元のファイル名からの推定で、所蔵と年は未確認 |
| 世界地図 worldmap.svg（`PriceOfBread.App/Assets/worldmap.svg`） | 地図の下絵 | パブリックドメイン | 仮：Wikimedia Commons の BlankMap-World6-Equirectangular.svg（ファイルの中の名と許諾の欄による）。以前の amCharts の記載とは食い違うので未確認 |
| HYDE 3.3 の耕地の格子（Klein Goldewijk et al. 2017, Earth Syst. Sci. Data 9:927-953） | 州ごとの耕地（places.json の arable・Tests/Data の表） | CC BY 3.0（ファイル内の license 欄） | 改変：5 分角の格子（1780〜1970 年の 10 年ごと）を州の点へ割り付け、窓 1950 年・州ごとの年の和の最大を取った（台本 scripts/hyde/）。格子の生は同梱しない |
| Avalonia（Avalonia・Avalonia.Desktop・Avalonia.Themes.Fluent・Avalonia.Fonts.Inter・AvaloniaUI.DiagnosticsSupport） | 画面の枠組み | MIT | |
| CommunityToolkit.Mvvm | 画面の部品の補助 | MIT | |
| SkiaSharp・HarfBuzzSharp（Avalonia が連れてくる） | 描画・文字の整形 | MIT | |
