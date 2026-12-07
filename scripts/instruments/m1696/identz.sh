#!/usr/bin/env bash
# (1696) 合流の腕 Z（m1692/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0〕・木は予言・tk・fl を合わせ ud を入れない使い捨ての木 wt_m1696z・作業は D:）。並列の線は無い＝POB_PAR* は立てない。
#   宣言：--tests-delta -5（tk 0・fl −5）・--saveleak --ng --stage2。--cost-allow・--grown-ok・--added-tables なし（tk・fl の報告の宣言）。ud（+11・旗 UnificationPeaceAnnex）は腕 Z の外。
#   [CallerLineNumber] の鍵：tk は試験だけ＝SimCore 0 行＝ずれ 0。fl は Diplomacy.cs・Simulation.cs の行数を保った・Territory.cs・InstrumentsLabelTier・係数の部品の行が減るが後に鍵の呼び口なし（fl の事前登録と v の読み）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1696_work/identz.mark bash scripts/instruments/m1696/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0
W=D:/PoB_work/m1696_work
export TEMP=D:/PoB_work/m1696z_tmp TMP=D:/PoB_work/m1696z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1696z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1696z $(date '+%F %T')" > D:/PoB_work/heavy_m1696z.run
bash scripts/instruments/ident/ident.sh run m1696z --tree D:/PoB_work/wt_m1696z --work D:/PoB_work/ident_m1696z --saveleak --ng --save 20261207 --stage2 --tests-delta ${TD:--5}
RC=$?
rm -f D:/PoB_work/heavy_m1696z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
