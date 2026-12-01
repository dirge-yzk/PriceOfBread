import re
p='docs/機能の台帳.md'
B={'S17-H014':'〔(1522) 96f392c3d のソース：Politics.cs:48 SchoolingConversion は世代の入れ替わりの混ぜ（Pop.GenerationalMix・1 四半期ぶん）で就学のストック SchoolingConvStock を進めて返す（ストックが負なら今の値で置く）・呼び手は Politics.cs:153 の 1 か所・注の外の行 SimCore 2・Tests 1・App・Runner・Display 0。生の頻度は測っていない〕',
'S20-H024':'〔(1522) 96f392c3d のソース：SelfPlay.cs:668 RelieveOpulence は国庫が潤沢の線（OpulenceLineOf）を超えた時だけ、所得税・人頭税・地税・累進税・関税の 5 本の目標へ同じ倍率 max(0.25, 線÷国庫) を掛ける・呼び手は SelfPlay.cs:1150 の 1 か所・注の外の行 SimCore 2・Tests 2・App・Runner・Display 0。生の頻度は測っていない〕'}
L=open(p,'rb').read().decode('utf-8').split('\n'); n=0
for i,l in enumerate(L):
    m=re.match(r'^\| (S\d\d-\w+) \|',l)
    if not m or m.group(1) not in B: continue
    raw=l.split('|'); assert len(raw)==14 and raw[7].strip()=='—'
    raw[7]=' 読み手の数え '; raw[10]=raw[10].rstrip()+B[m.group(1)]+' '
    L[i]='|'.join(raw); n+=1
open(p,'wb').write('\n'.join(L).encode('utf-8')); print(n)
