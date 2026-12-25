# (2289) 突然変異の台本：使い捨ての木で 1 か所ずつ替えて、赤になるはずの試験だけを回す。呼び方：python -I -X utf8 mut_bg.py <使い捨ての木> <出力> <着手前> <直した木のコミット> [名 ...]
import subprocess,sys,re,os
T,OUT,BASE,HEAD=sys.argv[1:5];only=sys.argv[5:]
M='PriceOfBread.SimCore/MultiNationSim.cs';C='PriceOfBread.SimCore/Instruments/InstrumentsCpeace.cs';S='PriceOfBread.SimCore/SelfPlay.cs'
AN='if (annex) for (int j; (j = annexations.FindIndex(x => x.Winner == loser && !absorbing.Contains(x.Loser))) >= 0;) AbsorbPending(true, j, peaceful, absorbing);'
RE='else for (int j; (j = reintegrations.FindIndex(x => x.Parent == loser && !absorbing.Contains(x.Rebel))) >= 0;) AbsorbPending(false, j, peaceful, absorbing);'
G=[(' && !absorbing.Contains(x.Loser)',''),(' && !absorbing.Contains(x.Rebel)','')]
REM='        if (annex) annexations.Remove((winner, loser)); else reintegrations.Remove((winner, loser, rebelWon, polity));\n'
EARLY=[(REM,''),('        absorbing.Add(winner);\n','        if (annex) annexations.RemoveAt(k); else reintegrations.RemoveAt(k);\n        absorbing.Add(winner);\n')]
mech='FullyQualifiedName~UnificationPeaceAnnexTests|FullyQualifiedName~WarAftermathTests'
muts=[
 ('m0','何も変えない対照',None,[],mech+'|FullyQualifiedName~CpeaceColumnsTests|FullyQualifiedName~MatchTallyTests'),
 ('m1','負け手が吸う分を先に溶かさない',M,[(AN,''),(RE,'')],mech),
 ('m9','併合で消える親の再併合も先に溶かす（前半の形＝反乱国の州が第三国へ渡る）',M,[(RE,RE[5:])],mech),
 ('m2','輪の守りを外す（予約は頭で外す）',M,G+EARLY,mech),
 ('m2x','輪の守りだけを外す',M,G,'FullyQualifiedName~T13_'),
 ('m3','ReleaseSecedingSeat を呼ばない',M,[('if (pi >= 0) Diplomacy.ReleaseSecedingSeat(winner);','if (pi >= 0) { }')],mech),
 ('m4','ConfirmIndependence を呼ばない',M,[(' Diplomacy.ConfirmIndependence(winner, loser, _coef);',' { }')],mech),
 ('m5','平和的な復帰でも独立を確定する',M,[('else if (ri >= 0 && !(peaceful?.Contains(loser) ?? false))','else if (ri >= 0)')],mech),
 ('m6','予約を頭で外す（輪の守りは残す）',M,EARLY,mech),
 ('m7','等分の割る数を数えながらの数へ戻す',C,[('if (r.Collapsed) { nCol++; wsum','if (r.Collapsed) { wsum'),('if (!r.Collapsed) nOth++;','if (r.Collapsed) nCol++; else nOth++;')],'FullyQualifiedName~CpeaceColumnsTests'),
 ('m8','金建ての換算を外す',S,[('double outGold = outQ * w.FxRate;','double outGold = outQ;')],'FullyQualifiedName~MatchTallyTests'),
 ('z0','着手前のソース（SimCore・Display・App）','BASE',[],mech+'|FullyQualifiedName~CpeaceColumnsTests|FullyQualifiedName~MatchTallyTests'),
]
def run(a,**k): return subprocess.run(a,cwd=T,capture_output=True,text=True,encoding='utf-8',errors='replace',**k)
def git(*a):
    r=run(['git',*a]); assert r.returncode==0,r.stderr; return r.stdout
def test(proj,flt):
    r=run(['dotnet','test',proj,'-c','Release','--nologo','-v','q','--filter',flt,'--logger','console;verbosity=normal'])
    o=r.stdout+r.stderr
    red=sorted(set(re.findall(r'(?:Failed|失敗しました|失敗)\s+(PriceOfBread\S+?(?:\(.*?\))?)\s+\[',o)))
    tail=[l.strip() for l in o.splitlines() if re.search(r'合格\W*[:：]|error CS|Stack overflow|中止|aborted|クラッシュ|テストの合計数|失敗\s*[:：]',l)]
    return r.returncode,red,list(dict.fromkeys(tail))[:6],o
git('checkout','-q','--detach',HEAD)
with open(OUT,'a',encoding='utf-8',newline='\n') as f:
    for name,what,path,reps,flt in muts:
        if only and name not in only: continue
        if path=='BASE': git('checkout','-q',BASE,'--','PriceOfBread.SimCore','PriceOfBread.Display','PriceOfBread.App')
        elif path:
            p=os.path.join(T,path);s=open(p,'rb').read().decode('utf-8')
            for a,b in reps:
                assert s.count(a)==1,(name,s.count(a),a); s=s.replace(a,b)
            open(p,'wb').write(s.encode('utf-8'))
        rc,red,tail,o=test('PriceOfBread.Tests',flt)
        open(OUT+'.'+name+'.log','w',encoding='utf-8').write(o)
        f.write(f'[{name}] {what}  rc={rc}  赤 {len(red)}\n'+''.join(f'    赤 {x}\n' for x in red)+''.join(f'    . {x[:200]}\n' for x in tail));f.flush()
        if name=='z0':
            rc,red,tail,o=test('PriceOfBread.Tests.Ui','FullyQualifiedName~ViewReattachSaveTests|FullyQualifiedName~FiscalPopDiscoveryTablesTests')
            open(OUT+'.z0ui.log','w',encoding='utf-8').write(o)
            f.write(f'[z0 画面] rc={rc}  赤 {len(red)}\n'+''.join(f'    赤 {x}\n' for x in red)+''.join(f'    . {x[:200]}\n' for x in tail));f.flush()
        git('reset','-q','--hard',HEAD)
