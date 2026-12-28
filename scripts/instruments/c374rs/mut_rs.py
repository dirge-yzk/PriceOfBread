# (2374) c374rs 突然変異：使い捨ての写し（引数 1）の SelfPlay.cs を 1 つずつ書き換え、AiPolicyRateTests だけを回して赤の門を並べる（出力は引数 2）。
import subprocess,sys,re,os
M,OUT=sys.argv[1],sys.argv[2]; P=M+'/PriceOfBread.SimCore/SelfPlay.cs'; src=open(P,'rb').read()
LINE=[l for l in src.split(b'\n') if b'else p.InterestRateTarget = PolicyRateAtHeatLow' in l]; assert len(LINE)==1; LINE=LINE[0]
REC=b'        if (drawdown > RecessionDrawdownThreshold) p.InterestRateTarget = EasingInterestRate;\n'; assert src.count(REC)==1
FULL=LINE[LINE.index(b'PolicyRateAtHeatLow'):LINE.index(b';')]
HEAT=b'        double heat = w.FinancialHeat;\n'; assert src.count(HEAT)==1
r=lambda a,b:src.replace(a,b)
MUT=[('m0','壊さない（対照）','',src),
('m1','段の式へ戻す（着手前の式＝何もしない実装）','G1 G1g G2 G3 G4',r(LINE,b'        else p.InterestRateTarget = heat > 0.7 ? 0.45 : heat > 0.7 * 0.75 ? 0.32 : 0.22;')),
('m2','傾きを半分にする（0.525 の点は同じ）','G1 G1g G3',r(b'(heat - PolicyRateHeatLow) *',b'0.5 * (heat - PolicyRateHeatLow) *')),
('m3','過熱度の代わりに貸し残高を読む','G1 G1g G2 G3 G4',r(HEAT,b'        double heat = w.Bank?.Loans.Value ?? 0;\n')),
('m4','不況の枝を外す','G3',r(REC,b'        if (false) p.InterestRateTarget = EasingInterestRate;\n')),
('m5','目標を 0.5 で切る','G1 G2 G3',r(FULL,b'Math.Min(0.5, '+FULL+b')'))]
G=[('目標は過熱度に比例し','G1'),('貸しがほとんど無い国','G1g'),('境の両側で','G2'),('不況の間は','G3'),('信頼と上限が','G4')]
with open(OUT,'w',encoding='utf-8',newline='\n') as o:
    o.write('# (2374) 突然変異の表（使い捨ての写し・AiPolicyRateTests。門の番は事前登録 measurements/m2374_20261228_prereg_rs.txt の [5]）\n')
    for k,name,plan,b in MUT:
        assert k=='m0' or b!=src,k
        open(P,'wb').write(b)
        x=subprocess.run(['dotnet','test',M+'/PriceOfBread.Tests','-c','Release','--filter','FullyQualifiedName~AiPolicyRateTests','--logger','console;verbosity=normal'],capture_output=True); t=x.stdout.decode('utf-8','replace')
        open(OUT+'.'+k+'.log','w',encoding='utf-8').write(t)
        bad=re.findall(r'^\s+失敗 PriceOfBread\.Tests\.AiPolicyRateTests\.(.*?) \[',t,re.M)
        got={}
        for l in bad:
            for a,g in G:
                if l.startswith(a): got.setdefault(g,[]).append(re.sub(r'(\d\.\d{4})\d+',r'\1',l[l.find('(')+1:-1] if '(' in l else '1'))
        tot=re.search(r'テストの合計数: (\d+)',t)
        o.write(f"{k} {name}\t予定 {plan or '無し'}\t赤 {' '.join(sorted(got)) or '無し'}\t{'一致' if set(plan.split())==set(got) and tot else '不一致'}\t合計 {tot.group(1) if tot else '走っていない'}・赤 {len(bad)}\t{'／'.join(g+'['+'；'.join(v)+']' for g,v in sorted(got.items()))}\n"); o.flush()
open(P,'wb').write(src)
