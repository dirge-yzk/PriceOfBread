# (2098) c312dr 突然変異を使い捨ての木に当てる（直しの後の木＝枝の実装のコミットから作った木に当てる）。事前登録 measurements/m2098_20261220_prereg_dr.txt の 6.。
#   呼び方：python -I -X utf8 apply_dr.py <木> <形>
#   形：new（直しのまま＝何もしない）・noop（何もしない実装＝今の main の 6 か所と例外 2 つへ全て戻す）・
#       m549_9・m549_12・m203_9・m203_12・m174_9・m174_12・m63_9・m63_12・m2319_12・m2319_9・m294_9・m294_12・mgot・mret
#   先に木を直しのコミットの形へ戻す（git checkout -- の代わりに、枝の実装のコミットの blob をバイトで書き戻す）。
import sys, os, subprocess
tree, form = sys.argv[1], sys.argv[2]
S = 'PriceOfBread.SimCore/'
FILES = [S + 'World.cs', S + 'Model.cs', S + 'InternationalMarket.cs', S + 'Simulation.cs', S + 'Instruments/InstrumentsLandsale.cs']
for f in FILES:
    blob = subprocess.run(['git', '-C', tree, 'show', 'HEAD:' + f], capture_output=True, check=True).stdout
    open(os.path.join(tree, f), 'wb').write(blob)
GOT = b' if (!double.IsFinite(got)) throw new InvariantViolationException("\xe7\xa7\xbb\xe3\x81\x97\xe6\x96\xb9\xe3\x81\xae1\xe6\x9c\xac\xef\xbc\x9a'
E = {
 'm549': (S + 'World.cs', b'if (tp.Count == 0 || !(tw > 0)) return 0;', b'if (tp.Count == 0 || !(tw > {x})) return 0;'),
 'm203': (S + 'Model.cs', b'if (!(take > 0)) return 0;', b'if (!(take > 0) || !(held > {x})) return 0;'),
 'm174': (S + 'Model.cs', b'if (!(total > 0)) return amount;', b'if (!(total > {x})) return amount;'),
 'm63': (S + 'InternationalMarket.cs', b'if (totalOut > 0)', b'if (totalOut > {x})'),
 'm2319': (S + 'Simulation.cs', b'double impShare = totOut > 0 ?', b'double impShare = totOut > {x} ?'),
 'm294': (S + 'Instruments/InstrumentsLandsale.cs', b'if (sj > 0 && amt > floor) copy += amt;', b'if (sj > {x} && amt > floor) copy += amt;'),
}
def sub(f, a, b):
    p = os.path.join(tree, f); s = open(p, 'rb').read()
    if s.count(a) != 1: sys.exit(f'当たりが 1 つでない {f} {a[:70]!r} {s.count(a)}')
    open(p, 'wb').write(s.replace(a, b)); print('ok', form, f, a[:50])
def cut_got():
    p = os.path.join(tree, S + 'World.cs'); s = open(p, 'rb').read()
    i = s.find(GOT)
    if i < 0 or s.count(GOT) != 1: sys.exit('mgot: 当たりが 1 つでない')
    j = s.index(b');', i) + 2
    open(p, 'wb').write(s[:i] + s[j:]); print('ok mgot')
RET_A = b'{ if (Pop.Distribute(rp, got, to.Weights, income, toTotal) != 0) throw new InvariantViolationException('
def cut_ret():
    p = os.path.join(tree, S + 'World.cs'); s = open(p, 'rb').read()
    i = s.find(RET_A)
    if i < 0 or s.count(RET_A) != 1: sys.exit('mret: 当たりが 1 つでない')
    j = s.index(b'); }', i) + 4
    open(p, 'wb').write(s[:i] + b'Pop.Distribute(rp, got, to.Weights, income, toTotal);' + s[j:]); print('ok mret')
if form == 'new':
    pass
elif form == 'noop':
    for k, x in (('m549', b'1e-9'), ('m203', b'1e-9'), ('m174', b'1e-9'), ('m63', b'1e-9'), ('m2319', b'1e-12'), ('m294', b'1e-9')):
        f, a, b = E[k]; sub(f, a, b.replace(b'{x}', x))
    cut_got(); cut_ret()
elif form == 'mgot': cut_got()
elif form == 'mret': cut_ret()
else:
    k, x = form.rsplit('_', 1)
    f, a, b = E[k]; sub(f, a, b.replace(b'{x}', {'9': b'1e-9', '12': b'1e-12'}[x]))
