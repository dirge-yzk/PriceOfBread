# (2019) c291uf 突然変異の置き換え（バイトで読み書き・元が 1 箇所でなければ止める）
# 使い方: python -I -X utf8 mut_repl.py <木> <M0|M2|M4|M5|M6>
#  M2＝押しの項を外す（Territory.cs）・M4＝NeedFill を 1 に固定（Model.cs:93＝世界全体）
#  M5＝失業のある層（UnemploymentRate>0）だけ NeedFill を 1 に固定＝失業者の稼ぎ→充足の道だけを切り、工場停止の物価と品不足の道は残す
#  M6＝失業の無い層だけ NeedFill を 1 に固定＝工場停止の物価と品不足の道（失業者以外）だけを切り、失業者の道は残す
# 〈失業者の稼ぎを保つ〉は清算の中（EconomyStep.cs:2049 の賃金は工場ごとの付加価値から払う）で対照の賃金の額が木に無いため置けない＝M5 で代える
import sys
t, m = sys.argv[1], sys.argv[2]
ret = 'return r.ProductivityBonus * wagePull * land * Math.Max(OpportunityFactorFloor, pushPenalty) * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8')
nf = 'public double NeedFill => NeedTotal > 1e-9 ? PoliticalQuantities.Clamp01(NeedMet / NeedTotal) : 1.0;'.encode('utf-8')
jobs = {
    'M0': (None, []),
    'M2': ('PriceOfBread.SimCore/Territory.cs', [(ret, 'return r.ProductivityBonus * wagePull * land * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8'))]),
    'M4': ('PriceOfBread.SimCore/Model.cs', [(nf, 'public double NeedFill => 1.0;'.encode('utf-8'))]),
    'M5': ('PriceOfBread.SimCore/Model.cs', [(nf, 'public double NeedFill => UnemploymentRate.Value > 0 ? 1.0 : (NeedTotal > 1e-9 ? PoliticalQuantities.Clamp01(NeedMet / NeedTotal) : 1.0);'.encode('utf-8'))]),
    'M6': ('PriceOfBread.SimCore/Model.cs', [(nf, 'public double NeedFill => UnemploymentRate.Value > 0 ? (NeedTotal > 1e-9 ? PoliticalQuantities.Clamp01(NeedMet / NeedTotal) : 1.0) : 1.0;'.encode('utf-8'))]),
}
rel, pairs = jobs[m]
if rel:
    p = t + '/' + rel
    d = open(p, 'rb').read()
    for a, b in pairs:
        if d.count(a) != 1:
            sys.exit(f'置き換えの元が 1 箇所でない：{d.count(a)}')
        d = d.replace(a, b)
    open(p, 'wb').write(d)
print(f'{m} を入れた')
