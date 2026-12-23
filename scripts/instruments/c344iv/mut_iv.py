# (2227) c344iv 突然変異：使い捨ての木で字を 1 つずつ替え、赤になる試験を数える。用法: mut_iv.py <使い捨ての木> <線の頭> <着手前のコミット> <出力>
import subprocess, sys, re, os
tree, head, base, out = sys.argv[1:5]
V = '(0.7 + 0.3 * InterestGroups.FranchiseVoice({p}, w.Suffrage, w.Coef))'
I, PA, PL = 'PriceOfBread.SimCore/Ideology.cs', 'PriceOfBread.SimCore/PowerAffinity.cs', 'PriceOfBread.SimCore/Parliament.cs'
II, IU = 'PriceOfBread.SimCore/Instruments/InstrumentsIdeology.cs', 'PriceOfBread.SimCore/Instruments/InstrumentsUnif.cs'
T = 'PriceOfBread.Tests/NationalIdeologyWeightTests.cs'
W = 'double weight = p.Size * p.Consciousness;'
MUT = [
 ('mu0 対照（字を変えない）', '無し', []),
 ('mu1 国と兵の集計に声の倍（0.7＋0.3×票の声）を戻す', 'G1・G2・G5・政治資本③', [
   (I, 'Aggregate(w.AllPops(), out _)', 'Aggregate(w, w.AllPops(), out _)'), (I, 'Aggregate(SoldierPops(w), out totalWeight)', 'Aggregate(w, SoldierPops(w), out totalWeight)'),
   (I, 'Aggregate(IEnumerable<Pop> pops, out', 'Aggregate(World w, IEnumerable<Pop> pops, out'), (I, W, W[:-1] + ' * ' + V.format(p='p') + ';')]),
 ('mu2 PopWeight に声の倍を戻す', 'G3', [(PA, 'PopWeight(Pop p) => p.Size > 0 ? p.Size : 0;', 'PopWeight(Pop p, World w) => p.Size > 0 ? p.Size * ' + V.format(p='p') + ' : 0;'),
   (PA, 'double wt = PopWeight(p);', 'double wt = PopWeight(p, w);'), (T, 'PopWeight(noble)', 'PopWeight(noble, w)'), (T, 'PopWeight(peasant)', 'PopWeight(peasant, w)')]),
 ('mu3 得票の声を 1 に固定', 'G4', [(PL, None, None)]),
 ('mu4 ideology_s の写しだけ声の倍を戻す', 'G6・FactoryIdeology', [(II, W, W[:-1] + ' * ' + V.format(p='p') + ';')]),
 ('mu5 formation2_s の写しだけ声の倍を戻す', 'G6', [(IU, 'double wt = pp.Size * pp.Consciousness;', 'double wt = pp.Size * pp.Consciousness * ' + V.format(p='pp') + ';')]),
 ('mu6 集計の重みから意識を落とす', 'G1・G5', [(I, W, 'double weight = p.Size;')]),
 ('muold 着手前の木（何もしない実装・試験だけ足す）', 'G1・G2・G3・G5・G6', 'old'),
]
G = {'集計の重みは人数と意識だけ': 'G1', '参政権を替えても集計は動かない': 'G2', '権力の割合の重みは人数だけ': 'G3', '参政権を替えると得票は動く': 'G4', '兵の集計の重みも人数と意識だけ': 'G5',
     '計器の重みの和も人数と意識だけ': 'G6', '政治資本の最大量は': '政治資本③', 'FactoryIdeologyInstrumentTests': 'FactoryIdeology'}
FIL = '|'.join('FullyQualifiedName~' + x for x in ('NationalIdeologyWeight', 'FactoryIdeologyInstrumentTests', 'PolicyPoliticsTests.政治資本の最大量は'))


def git(*a): subprocess.run(['git', '-C', tree, *a], check=True, capture_output=True)


def rep(f, o, n):
    p = os.path.join(tree, f); b = open(p, 'rb').read()
    if o is None:   # 得票（ComputeVotes）の 1 か所だけ＝2 つ目の出現
        o = 'InterestGroups.SeatVoice(w, rg, p, eff)'.encode(); i = b.index(o, b.index(b'static void ComputeVotes')); b = b[:i] + b'1.0' + b[i + len(o):]
    else:
        assert b.count(o.encode()) == 1, (f, o, b.count(o.encode())); b = b.replace(o.encode(), n.encode())
    open(p, 'wb').write(b)


with open(out, 'w', encoding='utf-8', newline='\n') as fo:
    fo.write('突然変異\t予言の赤\t見た赤\t件数\t赤の文\n')
    for name, want, edits in MUT:
        git('checkout', '-q', '-f', base if edits == 'old' else head)
        if edits == 'old':
            b = subprocess.run(['git', '-C', tree, 'show', head + ':' + T], check=True, capture_output=True).stdout
            open(os.path.join(tree, T), 'wb').write(b.replace(b'PopWeight(noble)', b'PopWeight(noble, w)').replace(b'PopWeight(peasant)', b'PopWeight(peasant, w)'))
        else:
            for e in edits: rep(*e)
        r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--filter', FIL], cwd=tree, capture_output=True)
        t = r.stdout.decode('utf-8', 'replace')
        errs = re.findall(r'error CS[^\r\n]*', t)
        red = sorted({v for l in re.findall(r'^\s+(?:失敗|Failed) ([^\r\n]*)', t, re.M) for k, v in G.items() if k in l})
        nred = len(re.findall(r'^\s+(?:失敗|Failed) \S', t, re.M))
        tot = re.findall(r'(?:成功!|失敗!|Passed!|Failed!)[^\r\n]*', t)
        msg = [re.sub(r'\s+', ' ', m)[:110] for m in re.findall(r'(Assert\.\w+\(\) Failure.*?)(?=スタック|Stack)', t, re.S)]
        fo.write('\t'.join([name, want, ('ビルドの赤 ' + errs[0][:150]) if errs else '・'.join(red) or '無し', f'{nred} 本 ' + ' '.join(tot)[:120], ' ／ '.join(msg)[:700]]) + '\n'); fo.flush()
    git('checkout', '-q', '-f', head)
