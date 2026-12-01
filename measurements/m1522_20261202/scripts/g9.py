# 使い捨て：門 9 の 6 行の 12 列目の末尾に読み手の数を足す（数は readers.py の出力から）
import re,sys
p='docs/機能の台帳.md'
R={}
for l in open(sys.argv[1],encoding='utf-8').read().split('\n')[1:]:
    if l: x=l.split('\t'); R[x[0]]=x[1:]
ROWS={'S27-H001':['DominanceIntegralSpeed'],'S27-H015':['ProjectionRuleMin','ProjectionUsesLand'],
 'S27-H058':['UnificationCandidate','UnificationV1','UnificationV1Only','UnificationNatioShare','UnificationRule','DeclareUnificationWarOn','CanUnificationWar'],
 'S22-H014':['ExchangeRateCeil','ExchangeRateFloor','ExchangeRateSpeed','ExchangeTradeAdjust'],
 'S22-H017':['HoardPanicWeight','CurrencyHoldingRatio','HoardRatioMax'],'S22-H023':['GoldCoverCreditRestraint','GoldCoverCreditFloor']}
L=open(p,'rb').read().decode('utf-8').split('\n'); n=0
for i,l in enumerate(L):
    m=re.match(r'^\| (S\d\d-\w+) \|',l)
    if not m or m.group(1) not in ROWS: continue
    raw=l.split('|'); assert len(raw)==14
    s='；'.join(f'{k}＝読み手 SimCore {R[k][0]}・App {R[k][1]}・Runner {R[k][2]}・Display {R[k][3]}・Tests {R[k][4]}' for k in ROWS[m.group(1)])
    raw[12]=raw[12].rstrip()+f'〔(1522) 96f392c3d で数えた注の外の行（宣言を含む・scripts/instruments/c169zg/readers.py）：{s}〕 '
    L[i]='|'.join(raw); n+=1
open(p,'wb').write('\n'.join(L).encode('utf-8')); print(n)
