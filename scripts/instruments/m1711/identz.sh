#!/usr/bin/env bash
# (1711) 合流の腕 Z（m1707/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言＋fo＋fe を合わせ ma を入れない使い捨ての木 wt_m1711z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta 2（fo 0・fe +2＝3692→3694・線の報告と反証役 v の読み〔fe の事前登録 [4] の〈3 本〉は誤記〕）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（fo・fe の事前登録と報告）。ma（+8・旗 MediationSparesAlly・--grown-ok dipcool_s）は腕 Z の外。
#   [CallerLineNumber] の鍵：fo は注と台本だけ・fe は Runner だけ＝SimCore の行は動かない（ずれ 0 の見込み）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1711_work/identz.mark bash scripts/instruments/m1711/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1711_work
export TEMP=D:/PoB_work/m1711z_tmp TMP=D:/PoB_work/m1711z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1711z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1711z $(date '+%F %T')" > D:/PoB_work/heavy_m1711z.run
bash scripts/instruments/ident/ident.sh run m1711z --tree D:/PoB_work/wt_m1711z --work D:/PoB_work/ident_m1711z --saveleak --ng --save 20261208 --stage2 --tests-delta ${TD:-2}
RC=$?
rm -f D:/PoB_work/heavy_m1711z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
