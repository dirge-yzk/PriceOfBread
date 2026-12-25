"""(2298) c358opm 突然変異の台本。python -I -X utf8 mut_opm.py <使い捨ての木（この枝の写し）> <着手前の木（277de08a9 の写し＋この枝の OpeningConsciousnessTests.cs）> <出力の表>
使い捨ての木の SimCore へ 1 つずつ入れ、OpeningConsciousnessTests を回して赤になった試験の名を書き、元へ戻す。
〈読み〉の行は使い捨ての木に置いた読みの試験 1 本（ProbeTmp.cs・枝には入れない）が書く＝四半期 0 と 1 の支持の差を門と同じ式で出す（無ければ空）。"""
import os,re,subprocess,sys
T,OLD,OUT=sys.argv[1:4]
PO,MN='PriceOfBread.SimCore/Politics.cs','PriceOfBread.SimCore/MultiNationSim.cs'
GATE={'助走の直後の意識は':'T1','四半期0の政治資本の上限は':'T2','助走の直後の政治資本の上限の欄は':'T3','政治の止まっている国の':'T4','助走なしの盤は':'T5'}
MUT=[('着手前の木（何もしない実装）','T1 T2 T3 T4',None),
 ('対照（字を変えない）','無し',[]),
 ('m1 OpenConsciousness の呼びを止める','T1 T2 T3 T4',[(MN,'Politics.OpenConsciousness(Nations.ConvertAll(n => n.World));','')]),
 ('m2 開幕の置きの速さ 1 を四半期の速さへ','T1',[(PO,'momentum: 0, k: 1.0)','momentum: 0, k: w.Coef.ConsciousnessSpeed)')]),
 ('m3 政治資本の上限の欄の置き直しを外す','T3',[(PO,'            w.PoliticalCapitalMax = PoliticalQuantities.PoliticalCapitalMax(w);','            ')]),
 ('m4 政治の止まった国を飛ばす行を外す','T4',[(PO,'            if (!w.PoliticsEnabled) continue;\r\n            foreach (var p in w.AllPops()) StepConsciousness','            foreach (var p in w.AllPops()) StepConsciousness')]),
 ('m5 四半期の歩の速さを 1 へ','T5',[(PO,'StepConsciousness(w, c, p, momentum, c.ConsciousnessSpeed);','StepConsciousness(w, c, p, momentum, 1.0);')])]
R=[]
for name,want,ed in MUT:
    tree=OLD if ed is None else T; keep={}
    for f,o,n in ed or []:
        p=f'{tree}/{f}'; b=open(p,'rb').read(); keep.setdefault(p,b); assert b.count(o.encode())==1,(name,b.count(o.encode())); open(p,'wb').write(b.replace(o.encode(),n.encode()))
    pr=OUT+'.probe'; open(pr,'w').close()
    try: r=subprocess.run(['dotnet','test',f'{tree}/PriceOfBread.Tests','-c','Release','--filter','FullyQualifiedName~OpeningConsciousnessTests'],capture_output=True,env={**os.environ,'OPM_PROBE':pr})
    finally:
        for p,b in keep.items(): open(p,'wb').write(b)
    s=r.stdout.decode('utf-8','replace'); red=sorted({g for l in s.splitlines() if re.match(r'\s*(失敗|Failed) ',l) for k,g in GATE.items() if k in l})
    tail=[l.strip() for l in s.splitlines() if '合計:' in l or 'error CS' in l][-1:]
    msg=[l.strip()[:160] for l in s.splitlines() if re.match(r'\s+(Expected:|Actual:|国ごとに違う|四半期 0 と 1)',l)]
    R+=[f'{name}\t予定 {want}\t赤 {" ".join(red) or "無し"}\t{"一致" if (" ".join(red) or "無し")==want else "予定の試験は赤（ほかにも赤）" if want!="無し" and set(want.split())<=set(red) else "予定が緑"}\t{tail[0] if tail else "?"}',*('    '+m for m in msg[:4]),'    読み：'+open(pr,encoding='utf-8').read()]
    open(OUT,'w',encoding='utf-8',newline='\n').write('\n'.join(R)+'\n')
