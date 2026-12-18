# ★★★ CURRENT — 今の基線（⚠ 常に上書き・★ 追記しない）

> ⚠ **これは【今の数値】の1枚。**★ 設計の状態は `00_棚卸_<日付>.md`／⚠ 未裁定は `20260814_裁定待ち一覧.md`。
> ★★ **セッションを開いたら、README §1 の次にここを読む。**

★★★ **実装側が測定のたびに上書きすること**（⚠ 追記すると `HANDOFF.md〔削除済み・git の履歴にある〕` の二の舞になる）。

> ★★★ **作者 2026-12-05「D・Eドライブの削除は自由にしてください。ただし、PoB関係のファイルに限ります」（10-23 にも同じ許可）**：D: と E: の PoB の物は作者に聞かずに消してよく、消した物は報告に書く。対象外は PoB 以外の物・E:/PoB_archive/・E: のゲームのフォルダ・別のセッションの物（wt_uifix*・wt_lx*・lx_work ほか）・保留の材料として残すと決めた物（keep_1550_rej・c160im_work ほか）。合流が消すのは、作者のセッションの段 ② の古い keep（新しい keep の keepsum を確かめた後・次の合流の床に届かない時だけ）と、自分の作った物だけ。

---

⚠ 18 行目以降（前の更新の行・基線の行・旧の節）は `docs/CURRENT_書庫.md〔削除済み・git の履歴にある〕` へ移した（中身と並びは元のまま）。新しい合流は最終更新の行を最上段に置き、前の更新の行は最新の 1 本だけ残し、他は書庫の先頭へ移す（2026-12-01 (1487)）。

# 1. ★ ソース

| ★ 項目 | ⚠ 値 | ★ 出典 |
|---|---|---|
| ★ **最終更新（main へ合流済み）** | ⚠ **2026-12-19（(2060) 合流（波302・上書き 31 の 2 波目）＝挙動の線 c302tx〔(2057) 州が移る時に市場の月の帳を 0 に戻さない・nationgood_s の outputSum を消した〕を採った＝新しい基線 m2060・恒等の線 c302ia〔(2058) A112 の旗 InvadeSparesAlly を旗ごと消した〕と c302fw〔(2059) T3 の飢えの死の照合を国ごとの同じ日へ締めた・試験だけ〕を入れた）**。⓪ は合わせた木 6269aed95 で 1 回（4252 緑・FullLength 6・savetest・leakhunt）。腕 Z m2060z は木 A 402d4a32a で段 2〈判定: 恒等〉。M と S11 の止める線 0・空洞化 1/10 未満 0 件。基線 m2060＝成績表 M b10_20261219_m2060_ins 232.1 秒・素 b5_20261219_m2060 233.1 秒（余り約 15.4 秒）・S11 b10s11_20261219_m2060_ins 233.3 秒（readS11 は measurements/m2060_20261219/readS11）・NG ng2060_20261219（タグ m2060M・118）・INSRAW D:/PoB_work/keep_2060/base_ins・a11 E:/PoB_work/keep_2060/a11・ident.cfg は試験 4252＋FullLength 6（BASE_COMMIT と STAGE_BASE 6269aed95・腕 Z は --added-tables prodguard_s,opening_s,openmk_s,popyear_s と --rewritten-tables prodcap_s@scripts/instruments/c299sr/prodcap_check.py を宣言）。読み手の雛形 scripts/instruments/m2060/read_m2060.sh。詳細は実装ログ (2060)。 |
| 前の更新（(2056)） | ⚠ **2026-12-19（(2056) 合流（波301・上書き 31 の 1 波目）＝挙動の線 0 本（c301tr〔(2052) 州が移る時に作った分を残す〕は門 2 の赤で担当が止め、c301cw〔(2053) 建設の工賃を量×Lb で立てる〕は機構の試験 U5・G_F の赤＝2 本とも保留）・恒等の線 c301rd〔(2055) A112 の旗 ReturnedDominanceFull を旗ごと消した〕と c301py〔(2054) 人口の年ごとの表 popyear_s〕を入れた）**。⓪ は合わせた木 4f850d824 で 1 回（4251 緑・FullLength 6・savetest・leakhunt）。腕 Z m2056z は段 2〈判定: 恒等〉。M・S11・素は回していない。基線は m2025 のまま＝成績表 M b10_20261218_m2025_ins 230.1 秒・素 b5_20261218_m2025 229.7 秒（余り約 18.8 秒）・S11 b10s11_20261218_m2025_ins 230.8 秒（readS11 は measurements/m2034_20261218/readS11）・INSRAW D:/PoB_work/keep_2025/base_ins・a11 E:/PoB_work/keep_2034/a11・ident.cfg は試験 4251＋FullLength 6（BASE_COMMIT 979e89102・STAGE_BASE 4f850d824・腕 Z は --added-tables prodguard_s,opening_s,openmk_s,popyear_s と --rewritten-tables prodcap_s@scripts/instruments/c299sr/prodcap_check.py を宣言）。詳細は実装ログ (2056)。 |
