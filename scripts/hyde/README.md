# 耕地を州へ割る台本（版 4・2026-12-22）
入力（origin/main の写し・in/）：places.json・world.json・landmass.json・Landmass.cs・landmask.bin・landmask_land.bin・Landmask.cs・goods.json。格子の生：D:/PoB_work/hyde_raw_1222/cropland.nc（消さない）。
実行順（python -I -X utf8・D:/PoB_work/hyde_venv の python）：assign.py（20 枚→割り付け・assign_cells.npz と agg.pkl）→ out1.py（province_cropland.tsv と国の表）→ check.py（旧版との差）・boxtest.py（地域の箱ごとの確かめ）・countrytest.py（印の州の和対箱）。lab.py は陸のつながりの下請け。旧の 2 段（1950 年の割り付け→window70.py）は 1 本にした。旧版の出力は old_v3/。
決め方（世界で 1 つ）：
- 時間は 1780〜1970 年の 10 年ごと 20 枚（time＝1-5-1 からの日数÷365＋1。欠け−9999 は 0）。格子ごとの最大が正のマス（1,077,137）を全て割る。割り付けた和＋割り付けなし＝格子の生の和を台本の中で確かめる（差 −0.00006 百万 ha＝漏れ 0）。
- 単位の点は landmass.json の座標。places.json と 100 km を超えて食い違うのは内陸ベンガルだけ（places.json がカルカッタ）。ただし 4 州（中央メキシコ・ヌエバ・エスパーニャ銀地帯・ヌエバ・グラナダ・カナダ）は、2026-12-24 に landmass.json の座標が港町へ移ったので、割り付けた時の内陸の都の点を lab.py の SPLIT_PT が持ち、そこで割る（places.json の arable と試験の tsv の座標の列もこの点の値）。港町の点で割り直すと、この 4 州と隣の州の耕地が変わる〈AI の推奨・確認待ち〉。単位＝本国州 227＋初期植民地 81＋標的の植民地 23＝337。places.json の標的の行のうち 7 行（アシャンティ・コンゴ・コーカンド・サマルカンド・ハーグ・ユトレヒト・ボストン）は州と重なるので単位に入れない。
- 格子の陸の塊：landmask.bin（0.1 度・島が離れる）のつながりを 0.2 度まで寄せて引く。引けない時だけ landmask_land.bin（海峡をつなげる版）を 0.6 度まで寄せる。同じつながりに別の陸の塊の名（landmass.json）の単位が混じる時は、格子の最も近い塊の名で絞る。つながりに単位が無い時だけ旧の道（同じ塊の名の最も近い単位）。
- 飛び地（ENCLAVE：ジブラルタル・ポンディシェリ）は半径 12 km の内の格子だけ受ける。割り付け用の補い点（EXTRA：アッサム→中核ベンガル・フロリダ半島→ルイジアナ・フロリダ）はゲームの州に無い土地を 1783 年の持ち主の側へ渡す。どちらも〈AI の推奨・確認待ち〉。国別の倍率ではなく点の補い。
- 出す列：max1950／max1970（格子ごとの最大・窓 1950／1970 年）・ysmax1950／ysmax1970（州ごとの、年の和の最大）・y1780〜y1950。単位は千 ha（1 km²＝100 ha）。
出典：Klein Goldewijk, K., Beusen, A., Doelman, J., Stehfest, E. (2017)〈記憶：著者の並び〉。ファイルの references は〈Klein Goldewijk et al. (2017), Earth Syst. Sci. Data, 9, 927-953.〉、version は HYDE3.3、license は〈CC BY 3.0〉（ファイルの属性）。Zenodo の写しが CC BY 4.0 という点は指示書の記述で、私は確かめていない。

置き場：環境変数 HYDE_WORK（既定 D:/PoB_work/spare_1205/hyde1222）に in/ と出力が要る。格子の生（約 448MB）はリポジトリに入れない＝格子が無い時は places.json の arable（千 ha・ysmax1950）を正とし、試験は PriceOfBread.Tests/Data/hyde_province_cropland.tsv だけを読む。
places.json の arable は province_cropland.tsv の ysmax1950_kha 列（窓 1950 年・州ごとの年の和の最大）。7 行（アシャンティ・コンゴ・コーカンド・サマルカンド・ハーグ・ユトレヒト・ボストン）は州と重なるので欄なし。
