# (1865) c256si 突然変異の台本：使い捨ての木で Politics.RegionAvgSuffrageInclusion を壊し、門 SuffrageInclusionAlignTests のどれが赤かを数える。
# 使い方: python -I -X utf8 mut_si.py <使い捨ての木> <出力の道> <artifacts の道>
# 突然変異ごとに Politics.cs をバイトで置き換え（CR の数を保つ）、名指しの --filter で回し、trx から試験ごとの結果を読み、元に戻す。
import os, re, subprocess, sys

OLD = b"    { double inc = 0, size = 0; foreach (var p in r.Pops) if (!p.IsSoldier) { inc += InterestGroups.SuffrageInclusion(w, r, p) * p.Size; size += p.Size; } return size > 1e-9 ? inc / size : 1.0; }"
MUTS = [
    ('mu1', '旧の定義へ戻す', b"    { return w.MigrantNativeSuffrage == MigrantNativeSuffrageLaw.Granted ? 1.0 : AvgRegionCoreShare(r); }"),
    ('mu2', '兵を除かない', OLD.replace(b"if (!p.IsSoldier) ", b"")),
    ('mu3', '植民地格も移民の法を読む', OLD.replace(b"    { double inc = 0", b"    { if (w.MigrantNativeSuffrage == MigrantNativeSuffrageLaw.Granted) return 1.0; double inc = 0")),
]
GATES = ['G1_', 'G2_', 'G3a_', 'G3b_']


def main():
    tree, outp, art = sys.argv[1], sys.argv[2], sys.argv[3]
    src = os.path.join(tree, 'PriceOfBread.SimCore', 'Politics.cs')
    orig = open(src, 'rb').read()
    assert orig.count(OLD) == 1, '元の行が 1 つでない'
    lines = ['# (1865) c256si 突然変異の結果（使い捨ての木 ' + tree + '・filter FullyQualifiedName~SuffrageInclusionAlignTests）']
    try:
        for key, name, new in [('mu0', '変異なし（対照）', OLD)] + MUTS:
            assert new == OLD or new != OLD
            open(src, 'wb').write(orig.replace(OLD, new))
            trx = os.path.join(art, f'{key}.trx')
            if os.path.exists(trx):
                os.remove(trx)
            p = subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests'), '-c', 'Release', '--artifacts-path', art,
                                '--filter', 'FullyQualifiedName~SuffrageInclusionAlignTests', '--logger', f'trx;LogFileName={trx}'],
                               capture_output=True)
            res = {}
            if os.path.exists(trx):
                t = open(trx, 'rb').read().decode('utf-8', 'replace')
                for m in re.finditer(r'testName="[^"]*\.(G[0-9a-z]+_[^"]*)"[^>]*outcome="(\w+)"', t):
                    res[m.group(1)] = m.group(2)
            row = []
            for g in GATES:
                hit = [v for k, v in res.items() if k.startswith(g)]
                row.append(f'{g.rstrip("_")}={"赤" if hit and hit[0] != "Passed" else ("緑" if hit else "無し")}')
            diff = new.decode('utf-8') if new != OLD else '（元の形）'
            lines.append(f'{key}\t{name}\trc={p.returncode}\t' + '\t'.join(row))
            lines.append(f'  置き換え後の行: {diff.strip()}')
    finally:
        open(src, 'wb').write(orig)
    open(outp, 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
    return 0


if __name__ == '__main__':
    sys.exit(main())
