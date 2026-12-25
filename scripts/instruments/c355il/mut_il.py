# (2283) c355il の突然変異：使い捨ての木で 1 つずつ字を変え、事前登録の表の試験のクラスだけを回す
# python -I -X utf8 mut_il.py <使い捨ての木> <着手前のコミット> <出力>
import subprocess,sys,re
T,BASE,OUT=sys.argv[1:4]; S=T+'/PriceOfBread.SimCore/'
IL=['InlandPort']; GEO=['GeographyCoverageTests']; ALL=IL+GEO+['TransitTests']
FILES=['BilateralMarket.cs','MultiNationSim.cs','Discovery.cs','Instruments/InstrumentsPortch.cs','landmass.json','places.json']
KS='k switch { 0 => (TransitPortName, TransitLandKm), 1 => (TransitPort2Name, TransitLand2Km), _ => (NearestPortName, PortLandKm) }'
M=[('mu0 対照（字を変えない）',ALL,'無し',[]),
('mu1 近さを比べない',IL,'遠ければ借りない',[('MultiNationSim.cs','if (!(km < ownKm)) continue;','')]),
('mu2 交戦中も借りる',IL,'交戦中は借りない',[('BilateralMarket.cs','&& dT.IsAtWar(spT, opT)) continue;','&& dT.IsAtWar(spT, opT) && k > 9) continue;')]),
('mu3 自国の港を先に読む',IL,'クイアバ・交戦中・計器',[('Model.cs',KS,KS.replace('0 => (T','2 => (T'))]),
('mu4 減衰を自国の港で測る',IL,'クイアバ',[('BilateralMarket.cs','InlandRailAfterDecay(railToPort, landKm);','InlandRailAfterDecay(railToPort, r.NearestPortDistanceKm);')]),
('mu5 機関車の費用が自国の港だけを読む（旧の形）',IL,'機関車の必要性',[('Discovery.cs','horseUnit * m0 * r.PortHaulKm;','horseUnit * m0 * r.PortLandKm;')]),
('mu6 計器が自国の港を書く（旧の形）',IL,'計器',[('Instruments/InstrumentsPortch.cs','r.PortLink(r.TransitPortName.Length > 0 ? 0 : 2)','r.PortLink(2)')]),
('mu7 中央メキシコの座標と札を旧へ戻す',GEO,'全ての地点・中央メキシコ',[('landmass.json','"lat": 19.2, "lon": -96.13, "landmass": "north-america", "coastal": true','"lat": 19.4, "lon": -99.1, "landmass": "north-america", "coastal": false')]),
('mu8 着手前の SimCore（何もしない実装・Region の読み口だけ残す）',ALL,'クイアバ・交戦中・2 州だけ・機関車・計器／座標 4 件／候補 1 本','BASE')]
g=lambda *a:subprocess.run(['git','-C',T,*a],capture_output=True)
out=open(OUT,'w',encoding='utf-8',newline='\n'); det=[]
def w(s): out.write(s+'\n'); out.flush(); print(s,flush=True)
w('木 '+g('rev-parse','HEAD').stdout.decode().strip()+'・着手前 '+BASE); w('突然変異\t回した試験\t予言の赤\t見た赤\t件数の行')
for n,cl,exp,ed in M:
    fs=FILES if ed=='BASE' else [e[0] for e in ed]; keep={f:open(S+f,'rb').read() for f in fs}
    try:
        if ed=='BASE':
            for f in fs: open(S+f,'wb').write(g('show',f'{BASE}:PriceOfBread.SimCore/{f}').stdout)
        else:
            for f,o,r in ed:
                x=open(S+f,'rb').read().decode('utf-8'); assert x.count(o)==1,(n,f,x.count(o)); open(S+f,'wb').write(x.replace(o,r).encode('utf-8'))
        r=subprocess.run(['dotnet','test',T+'/PriceOfBread.Tests','-c','Release','--logger','console;verbosity=normal','--filter','|'.join('FullyQualifiedName~'+c for c in cl)],capture_output=True)
        t=r.stdout.decode('utf-8','replace'); L=t.splitlines()
        red=[re.sub(r' \[.*','',l.strip()[len('失敗 '):]).split('.')[-1] if '(' not in l else re.sub(r' \[[^\]]*\]$','',l.strip()[len('失敗 '):]).split('Tests.')[-1] for l in L if re.match(r'\s+失敗 ',l)]
        err=[l for l in L if ' error ' in l][:2]
        w(f'{n}\t{" ".join(cl)}\t{exp}\t{len(red)}：{"｜".join(red) or "無し"}{" ビルドの誤り "+err[0] if err else ""}\t'+' '.join(l.strip() for l in L if re.search(r'^(テストの合計数|\s+(合格|失敗|成功|スキップ):)',l)))
        for i,l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n[:4]+' '+' '.join(x.strip() for x in L[i+1:i+5])[:260])
    finally:
        for f,b in keep.items(): open(S+f,'wb').write(b)
w('\n赤の文'); [w(d) for d in det]
w('木の後始末 '+(g('status','--short').stdout.decode() or '変更 0'))
