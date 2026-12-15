#!/usr/bin/env bash
B=/tmp/claude-0/s/651320953502/scratchpad/band3
R=$B/run_arm.sh
E="WageClampMin=1e-9;WageClampMax=1e12;PriceFactorMin=0"
$R E_1 "$E" 0 0 1 4 4
$R E1_1 "$E" 1 0 1 4 4
$R E_5 "$E" 0 0 5 4 4
$R E1_5 "$E" 1 0 5 4 4
$R E_9 "$E" 0 0 9 2 2 &
$R E1_9 "$E" 1 0 9 2 2 &
wait
echo EDONE > $B/E_done
$R C12a "WageClampMax=1e12;WageClampMin=1e-9" 0 0 1 4 4
$R C12b "WageClampMax=1e12;PriceFactorMin=0" 0 0 1 4 4
$R S1 "" 0 0 1 4 4
$R S2 "" 0 1 1 4 4
echo ALLDONE > $B/all_done
