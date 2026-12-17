p='PriceOfBread.SimCore/CapitalMarket.cs'
b=open(p,'rb').read().decode('utf-8')
crlf='\r\n' in b
nl='\r\n' if crlf else '\n'
def r(a,c):
    global b
    a=a.replace('\n',nl); c=c.replace('\n',nl)
    assert b.count(a)==1,a
    b=b.replace(a,c)
r(" intPaid += w[i].ForeignIntPaidThisQuarter; w[i].ForeignIntPaidThisQuarter = 0; }"," intPaid += w[i].ForeignIntPaidThisQuarter; }")
r("        if (intPool > 1e-9)\n","        if (intPool > 0)   // (1967) 塵も配る＝溜まりは配れると決まってから 0 へ戻す（名簿 367）\n")
r("""                    if (k > 0) { GiveGold(w[i], k); fx += k; }
                }
            }
        }
""","""                    if (k > 0) { GiveGold(w[i], k); fx += k; }
                }
            }
            else
            {   // 配る先が無い＝払った国の国庫へ返す（fx には載せない）
                for (int i = 0; i < n; i++) World.Transfer((null, null), (w[i], null, null), w[i].ForeignIntPaidThisQuarter, TreasuryCat.OtherIn);
            }
        }
        for (int i = 0; i < n; i++) w[i].ForeignIntPaidThisQuarter = 0;
""")
open(p,'wb').write(b.encode('utf-8'))
