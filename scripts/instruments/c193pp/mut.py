import sys
tree,mu=sys.argv[1],sys.argv[2]
p=tree+'/PriceOfBread.SimCore/BilateralMarket.cs'
b=open(p,'rb').read().decode('utf-8')
def r(a,c):
    global b
    assert b.count(a)==1,(mu,a[:70]); b=b.replace(a,c)
if mu=='mu1':
    r('PrepNations(nations, BudgetOf); void BudgetOf(int i) { for (int t2 = rowOff[i]; t2 < rowOff[i + 1]; t2++)','PrepRegions(tc, BudgetOf); void BudgetOf(int t2) { if (t2 >= 0)')
elif mu=='mu2':
    r('if (oi != i) usesA.Add((i, oi, r));','if (oi != i) lock (transitUses) transitUses.Add((i, oi, r));')
elif mu=='mu3':
    r('var usesN = PrepUseLists(nn);','var usesN = PrepUseLists(nn); int[] mu3 = [0];')
    r('tr[tcA++] = (i, r,','tr[System.Threading.Interlocked.Increment(ref mu3[0]) - 1] = (i, r,')
elif mu=='mu5':   # 事前登録の後に足した b4 の突然変異（DropRows の変わっていない行に変わった列を塗らない）
    r('if (isChg[a]) Array.Fill(tab, -1.0, o, n); else for (int q = 0; q < nc; q++) tab[o + chg[q]] = -1.0;','if (isChg[a]) Array.Fill(tab, -1.0, o, n);')
elif mu=='mu6':   # 同上（geo の変わった列の st を 0 にしない）
    r('if (isGeo[a]) Array.Clear(st, o, n); else for (int q = 0; q < ng; q++) st[o + gch[q]] = 0;','if (isGeo[a]) Array.Clear(st, o, n);')
elif mu=='mu4':
    r('[System.ThreadStatic] private static int[]? _a1Cur;','private static int[]? _a1Cur;')
open(p,'wb').write(b.encode('utf-8'))
print(mu,'ok')
