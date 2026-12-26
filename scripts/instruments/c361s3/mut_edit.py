import sys
k,S=sys.argv[1],sys.argv[2]
def e(f,a,b,n=1):
    s=open(S+f,'rb').read().decode('utf-8'); assert s.count(a)==n,(f,a,s.count(a)); open(S+f,'wb').write(s.replace(a,b).encode('utf-8'))
D,M='Diplomacy.cs','MultiNationSim.cs'
L='            if (hostile > 1e-9) sunk[i] = Math.Min(1, c.NavalAttritionRatePerMonth.Value * hostile);'
if k=='m1': e(D,L,'            if (hostile > 1e-9) { sunk[i] = Math.Min(1, c.NavalAttritionRatePerMonth.Value * hostile); p.FleetGauge *= 1 - sunk[i]; }')
elif k=='m2': e(M,'* Calendar.QuartersPerYear + Nations[0].World.Quarter - 1 : 0;   // 今日の清算','* Calendar.QuartersPerYear + Nations[0].World.Quarter - 2 : 0;   // 今日の清算')
elif k=='m3': e(M,'Market.Step(Nations, _coef, clearingQuarter, firstClearingOfQuarter: false)','Market.Step(Nations, _coef, Nations[0].World.Year * Calendar.QuartersPerYear + Nations[0].World.Quarter - 2, firstClearingOfQuarter: false)')
elif k=='m4': e(M,'        _lastEpiYear = Nations.Count > 0 ? Nations[0].World.Year : 0;\n','')
elif k=='m5': e(M,'if (src[k] = Nations[k].World.EpidemicActiveYears > 0) Nations[k].World.EpidemicActiveYears--;','src[k] = Nations[k].World.EpidemicActiveYears-- > 0;')
elif k=='m6': e('Simulation.cs','            double epiRoll = EpidemicRng.NextDouble();','            if (World.EpidemicActiveYears > 0) World.EpidemicActiveYears--;\n            double epiRoll = EpidemicRng.NextDouble();')
elif k=='m7': e(D,L,'            sunk[i] = Math.Min(1, c.NavalAttritionRatePerMonth.Value * (hostile > 1e-9 ? hostile : 1));')
else: sys.exit('名が無い')
