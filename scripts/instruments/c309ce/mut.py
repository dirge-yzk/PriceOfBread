# (2088) c309ce 突然変異：Instruments.cs の AddSpendClassBill を壊して AbsRentInstrumentTests の赤を確かめる。使い方：python -I -X utf8 mut.py <木の根> <出力>
# μ1 所得の側の足しを外す／μ2 所得を別の階級（Noble）へ足す／μ3 所得へ 2 倍で足す。終わったら元の形へ戻す（バイトで）。
import subprocess, sys
root, out = sys.argv[1], sys.argv[2]
P = root + '/PriceOfBread.SimCore/Instruments/Instruments.cs'
orig = open(P, 'rb').read()
OLD = b'st.ClsPaid[c] += bill; st.ClsEarn[c] += bill;'
assert orig.count(OLD) == 1
muts = {
    'mu1_所得の足しを外す': b'st.ClsPaid[c] += bill;',
    'mu2_別の階級へ足す': b'st.ClsPaid[c] += bill; st.ClsEarn[PopClass.Noble] += bill;',
    'mu3_2倍で足す': b'st.ClsPaid[c] += bill; st.ClsEarn[c] += 2 * bill;',
}
res = []
try:
    for name, new in muts.items():
        open(P, 'wb').write(orig.replace(OLD, new))
        r = subprocess.run(['dotnet', 'test', root + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c309ce_art', '--filter', 'FullyQualifiedName~AbsRentInstrumentTests', '--logger', 'console;verbosity=normal'], capture_output=True, text=True, encoding='utf-8', errors='replace')
        txt = r.stdout
        failed = [l.strip() for l in txt.splitlines() if l.strip().startswith('失敗 ') or l.strip().startswith('Failed ')]
        tail = [l for l in txt.splitlines() if '合計:' in l or 'Total tests' in l]
        res.append((name, r.returncode, failed, tail))
finally:
    open(P, 'wb').write(orig)
with open(out, 'wb') as f:
    f.write('(2088) c309ce 突然変異の結果（AbsRentInstrumentTests T1・T2・T3）\n'.encode('utf-8'))
    for name, rc, failed, tail in res:
        f.write(('%s：終了コード %d\n' % (name, rc)).encode('utf-8'))
        for l in failed: f.write(('  赤：%s\n' % l[:160]).encode('utf-8'))
        for l in tail: f.write(('  %s\n' % l.strip()).encode('utf-8'))
print('done')
