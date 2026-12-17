# (2012) c290sb：注と機能の台帳の 2 行を今の実態へ直す（バイトで読み書き・各置き換えは 1 回だけ当たることを確かめる）
import sys
def rep(path, pairs):
    b = open(path, 'rb').read()
    for old, new in pairs:
        o = old.encode('utf-8'); n = new.encode('utf-8')
        c = b.count(o)
        if c != 1: sys.exit(f'{path}: 当たり {c} 件: {old[:60]}')
        b = b.replace(o, n)
    open(path, 'wb').write(b)
root = sys.argv[1]
rep(root + '/PriceOfBread.SimCore/World.cs', [(
 '// 秘密投票法（現在値・1934拡張E5）。発言権の鎮静効果を選挙の実在で変調（紙の参政権是正）。',
 '// 秘密投票法（現在値・1934拡張E5）。読み手は法の段・前提・AI の手・好みの票と議題だけ（声の項は (1984) で消した＝世界の量を動かす読み手は無い・根の式は法の作り直し A093 の材料）。')])
rep(root + '/docs/機能の台帳.md', [
 ('| S14-H012 | S14 | 秘密投票と紙の参政権 |', '| S14-H012 | S14 | 秘密投票と紙の参政権〔声の項は消した〕 |'),
 ('| Politics.cs:80:OpenBallotReality;Politics.cs:81:PaperFranchiseReality | Politics.cs | 頻度 | 23aa9d11a | 働く（3 つの枝が全て出る） |',
  '| —（OpenBallotReality・PaperFranchiseReality・EffectiveVoice は消した＝(1984) c285m2） | Politics.cs | 頻度 | 23aa9d11a | 消した |'),
 (';Politics.cs:80:c.OpenBallotReality | Government.cs Politics.cs | 両側の門 | 101d4329 | 働く |',
  ' | Government.cs | 両側の門 | 101d4329 | 働く |'),
 ('発言権の効き（S14-H012）は確かめない |',
  '発言権の効き（S14-H012）は (1984) c285m2 が消した＝(2012) c290sb の読み：秘密投票を読んで世界の量を動かす道は 0（法の段・前提・AI の手・好みの票と議題だけ）・史実では大きい（英 1872・普の公開投票・智 1958）＝消さず、根の式（公開の投票で頼る層の票が動く）は法の作り直し（A093＝ver2.0 の後）の材料 |'),
])
print('ok')
