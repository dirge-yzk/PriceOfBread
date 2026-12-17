# (1985) c285fo 突然変異を使い捨ての木の SelfPlay.cs に掛ける。使い方：python -I -X utf8 mutate.py <木> <mu1|mu2|mu0>
# mu1＝本線の掛けを戻す・mu2＝上流の口の掛けを戻す・mu0＝両方（旧の形の相当）。バイトで読み書きする。
import sys, os
tree, mu = sys.argv[1], sys.argv[2]
p = os.path.join(tree, 'PriceOfBread.SimCore', 'SelfPlay.cs')
b = open(p, 'rb').read()
main_old = 'return new(score, eff, worldOpened, sig);'.encode('utf-8')
main_new = 'if (score > 0 && FactoryEquipment.SeesVacancy(w.Coef, rg)) score *= FactoryEquipment.FillOf(pr); return new(score, eff, worldOpened, sig);'.encode('utf-8')
up_old = 'Consider(ri, starved, us);'.encode('utf-8')
up_new = 'if (vac) us *= FactoryEquipment.FillOf(upstream); Consider(ri, starved, us);'.encode('utf-8')
if mu in ('mu1', 'mu0'):
    assert b.count(main_old) == 1; b = b.replace(main_old, main_new)
if mu in ('mu2', 'mu0'):
    assert b.count(up_old) == 1; b = b.replace(up_old, up_new)
open(p, 'wb').write(b)
print('applied', mu, p)
