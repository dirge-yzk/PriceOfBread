# (2164) 線 c331ep（人のいない層の題 (1)：公売の買い手に〈人数が 1e-12 を超える〉）の紙の台本。
# 使い方: python -I -X utf8 read_ep.py <基線の生> [<腕の生>] [--seeds 1-10]
#   生は計器つきの出力（cpop_s<種>.tsv・absrent_s<種>.tsv・landsale_s<種>.tsv がある所）。腕を渡さなければ基線だけを数える。
# 読む物（エンジンの関数を呼ばない・生の表だけを読む）:
#   cpop_s：人口の欄 popK が 0 の行（空の層×四半期）。地代 landRentSettlePerQuarter が正の行を、その州×四半期の absrent_s の nAbsProducers が正か（不在地主の州）で分ける。
#           出ていくお金の一番大きい行き先 outOtherTop1Route が LandSale.cs で始まる行（＝空の層が公売の払いをした行）。
#   landsale_s：公売の件数・払い・資本家の未払い・買い手なしで止まった未払い・写しとの差の最大（salePaidCopyMaxRelDiff）。
# 門（事前登録 m2164 の G1・G2）:
#   G1（機構）: 腕で〈popK 0 かつ行き先が LandSale.cs〉の行が 0。基線（＝何もしない実装）では正＝落ちる。
#     （追記・腕の前の反証役の中の指摘）G1 に当たった行を、同じ層（国・州・popIndex）の直前の四半期の popK で分ける。
#     直前も 0（または直前の行が無い）＝本物の空の買い（emptyLandSaleTopGenuine）・直前が正＝四半期の途中で空になった（emptyLandSaleTopMidQ・記録）。
#     G1 は本物の空の買いの方だけで 0 を求める。cpop_s は植民地の州の層だけを書く＝G1 は植民地の州だけを見る（本国は単体の L1〜L3 と T11）。
#   G2（写し）: 腕で salePaidCopyMaxRelDiff の最大が 1e-9 以下（計器の買い手の写しがエンジンと同じ規則）。
#   他は記録（予言 2 の上限 7,311 は基線の数で置き直す・予言 3 は国の数を読まない）。
import sys, os, csv

csv.field_size_limit(1 << 30)
sys.stdout.reconfigure(newline='\n')   # measurements/ は LF


def seeds_of(arg):
    a, b = arg.split('-') if '-' in arg else (arg, arg)
    return list(range(int(a), int(b) + 1))


def rows(path):
    with open(path, 'r', encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd)
        ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            yield ix, r


def g(ix, r, k):
    i = ix.get(k)
    return r[i] if i is not None and i < len(r) else ''


def fnum(s):
    try:
        return float(s)
    except ValueError:
        return 0.0


def count(d, seeds):
    t = dict(rowsAll=0, empty=0, emptyRentPos=0, emptyRentPosAbs=0, emptyRentPosLocal=0, emptyRentPosNoAbs=0,
             rentLocalSum=0.0, rentAbsSum=0.0, rentNoAbsSum=0.0, emptyLandSaleTop=0, emptyLandSaleTopSum=0.0, emptyLandSaleTopGenuine=0, emptyLandSaleTopMidQ=0,
             saleEvents=0.0, salePaid=0.0, unpaidCap=0.0, blockNoBuyer=0.0, emptyClaimMonths=0.0, copyMaxRel=0.0, seedsWithEmptyBuy=0)
    per = {}
    for s in seeds:
        abs_ = {}
        for ix, r in rows(os.path.join(d, f'absrent_s{s}.tsv')):
            abs_[(g(ix, r, 'quarter'), g(ix, r, 'nation'), g(ix, r, 'region'))] = fnum(g(ix, r, 'nAbsProducers'))
        nbuy = 0
        last = {}   # (国, 州, popIndex) -> (直前の行の四半期, popK)
        for ix, r in rows(os.path.join(d, f'cpop_s{s}.tsv')):
            t['rowsAll'] += 1
            lk = (g(ix, r, 'nation'), g(ix, r, 'region'), g(ix, r, 'popIndex'))
            q = int(fnum(g(ix, r, 'quarter'))); pk = fnum(g(ix, r, 'popK'))
            prev = last.get(lk); last[lk] = (q, pk)
            if pk != 0.0:
                continue
            t['empty'] += 1
            rent = fnum(g(ix, r, 'landRentSettlePerQuarter'))
            if rent > 0:
                t['emptyRentPos'] += 1
                k = (g(ix, r, 'quarter'), g(ix, r, 'nation'), g(ix, r, 'region'))
                if k not in abs_:
                    t['emptyRentPosNoAbs'] += 1; t['rentNoAbsSum'] += rent
                elif abs_[k] > 0:
                    t['emptyRentPosAbs'] += 1; t['rentAbsSum'] += rent
                else:
                    t['emptyRentPosLocal'] += 1; t['rentLocalSum'] += rent
            if g(ix, r, 'outOtherTop1Route').startswith('LandSale.cs'):
                t['emptyLandSaleTop'] += 1; t['emptyLandSaleTopSum'] += fnum(g(ix, r, 'outOtherTop1PerQuarter')); nbuy += 1
                if prev is not None and prev[0] == q - 1 and prev[1] != 0.0:
                    t['emptyLandSaleTopMidQ'] += 1
                else:
                    t['emptyLandSaleTopGenuine'] += 1
        if nbuy > 0:
            t['seedsWithEmptyBuy'] += 1
        for ix, r in rows(os.path.join(d, f'landsale_s{s}.tsv')):
            t['saleEvents'] += fnum(g(ix, r, 'saleEventCount')); t['salePaid'] += fnum(g(ix, r, 'saleActualPaidPerQuarter'))
            t['unpaidCap'] += fnum(g(ix, r, 'unpaidLandCapitalistPerQuarter')); t['blockNoBuyer'] += fnum(g(ix, r, 'saleBlockedNoBuyerPerQuarter'))
            t['emptyClaimMonths'] += fnum(g(ix, r, 'emptyLandClaimPopMonths'))
            t['copyMaxRel'] = max(t['copyMaxRel'], fnum(g(ix, r, 'salePaidCopyMaxRelDiff')))
        per[s] = nbuy
    return t, per


def main():
    args = [a for a in sys.argv[1:]]
    seeds = list(range(1, 11))
    if '--seeds' in args:
        i = args.index('--seeds'); seeds = seeds_of(args[i + 1]); del args[i:i + 2]
    base = args[0]; arm = args[1] if len(args) > 1 else None
    tb, pb = count(base, seeds)
    print(f'seeds\t{seeds[0]}-{seeds[-1]}')
    keys = list(tb.keys())
    if arm is None:
        for k in keys: print(f'base\t{k}\t{tb[k]!r}')
        print('base_perSeed_emptyLandSaleTop\t' + ' '.join(f'{s}:{pb[s]}' for s in seeds))
        g1 = 'PASS' if tb['emptyLandSaleTopGenuine'] == 0 else 'FAIL'
        print(f'G1_on_base(=flag0)\t{g1}\tgenuine={tb["emptyLandSaleTopGenuine"]}\tmidQ={tb["emptyLandSaleTopMidQ"]}')
        return
    ta, pa = count(arm, seeds)
    for k in keys: print(f'{k}\tbase={tb[k]!r}\tarm={ta[k]!r}')
    print('arm_perSeed_emptyLandSaleTop\t' + ' '.join(f'{s}:{pa[s]}' for s in seeds))
    g1 = ta['emptyLandSaleTopGenuine'] == 0
    g2 = ta['copyMaxRel'] <= 1e-9
    drop = tb['emptyRentPos'] - ta['emptyRentPos']
    print(f'G1\t{"PASS" if g1 else "FAIL"}\tarmGenuine={ta["emptyLandSaleTopGenuine"]}\tarmMidQ(rec)={ta["emptyLandSaleTopMidQ"]}\tbaseGenuine={tb["emptyLandSaleTopGenuine"]}\tbaseMidQ={tb["emptyLandSaleTopMidQ"]}')
    print(f'G2\t{"PASS" if g2 else "FAIL"}\tarmMax={ta["copyMaxRel"]!r}')
    print(f'rec_pred2_emptyRentPosDrop\t{drop}\tlimit(baseLocal+NoAbs)={tb["emptyRentPosLocal"] + tb["emptyRentPosNoAbs"]}')
    print(f'rec_rare\temptyLandSaleBuy\tarm {ta["seedsWithEmptyBuy"]}/{len(seeds)}\tbase {tb["seedsWithEmptyBuy"]}/{len(seeds)}')
    print(f'VERDICT\t{"PASS" if (g1 and g2) else "STOP"}')


if __name__ == '__main__':
    main()
