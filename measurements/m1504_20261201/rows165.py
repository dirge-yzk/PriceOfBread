# 台帳の 4 行（S16-20・23・24・36）の欄をバイトで直す（行は消さない・12 列のまま）
import sys
p = sys.argv[1]
t = open(p, 'rb').read().decode('utf-8'); L = t.split('\n')
def row(i):
    k = [n for n, l in enumerate(L) if l.startswith('| %s |' % i)]; assert len(k) == 1, i
    return k[0]
def setc(i, col, old, new):
    n = row(i); c = L[n].split('|'); assert len(c) == 14, (i, len(c))
    assert c[col].strip() == old or old in c[col], (i, col, c[col])
    c[col] = c[col].replace(old, new) if old != c[col].strip() else ' ' + new + ' '
    assert '|' not in new
    L[n] = '|'.join(c)
setc('S16-20', 4, '×(変異なら 2) で 1 へ寄る（L2917）', ' で 1 へ寄る（L2917・変異の ×2 は (1413)・(1492) で消えた）')
setc('S16-23', 3, '拒否の累積が変異の引き金', '拒否の累積〔変異の引き金は消した〕')
setc('S16-23', 4, '拒否の累計×0.5 を危機と max で合わせる（L2927）', '旧の形＝拒否の累計×0.5 を危機と max で合わせて変異の引き金にする（L2927）。今の木に変異は無い＝拒否の累計を読むのは蜂起の怨嗟の項 RevoltGrievanceWeight×min(1, 0.5×累計) だけ')
setc('S16-23', 5, 'Factions.cs:50:c.FactionRejectionMutation * st.Rejections;Politics.cs:549:best.Rejections += 1', 'Politics.cs:501:c.FactionRejectionMutation * f.Rejections;Politics.cs:527:best.Rejections += 1')
setc('S16-23', 8, '11db605f', 'eadf860bc')
setc('S16-23', 9, '働く', '働かない')
setc('S16-23', 10, 'ソース。拒否の書き手 4 本（Politics.cs:967・:1052〔受け入れで 0〕・:1060・Factions.cs:126）。危機と拒否のどちらで変異したかの列は計器に無い', 'ソース（木 eadf860bc・(1504) c165zd）。拒否の書き手 4 本（Politics.cs:527・:568〔受け入れで 0〕・:576・Factions.cs:77〔合流で大きい方〕）。読み手は Politics.cs:501 の 1 本で、重み RevoltGrievanceWeight の既定が 0.0＝項は常に 0。変異の引き金の読み手（旧 Factions.cs:50）は変異のさいころ (1413) と欄 (1492) と一緒に消えた。旧の判定〈働く〉は木 11db605f のソースの読み')
setc('S16-23', 12, '—', '残す：休眠の器（RevoltGrievanceWeight 0.0・DormantIdentityTests.cs の DormantZeroFields に名がある）の入力＝読み手 1。係数の名 FactionRejectionMutation は変異が消えた後の名のまま')
setc('S16-24', 4, '同じ束・同じ思想・同じ変異の状態で 800km 以内なら大きい方が吸収（L2922）', '同じ束・同じ思想で 800km 以内の別の州の運動は大きい方が吸収（L2922・〈同じ変異の状態〉の条件は (1492) で消えた）')
setc('S16-24', 5, 'Factions.cs:92:c.FactionMergeRangeKm) continue;Factions.cs:94:FactionMergeCohesionGain;Factions.cs:95:big.Rejections = System.Math.Max(big.Rejections, small.Rejections)', 'Factions.cs:74:c.FactionMergeRangeKm) continue;Factions.cs:76:FactionMergeCohesionGain;Factions.cs:77:big.Rejections = System.Math.Max(big.Rejections, small.Rejections)')
setc('S16-36', 4, '有産のブロックが思想の距離 0.5 を超える反乱に義勇軍を組み、異端（変異）なら倍（L2977）', '有産のブロックが思想の距離 0.5 を超える反乱に義勇軍を組む（L2977・異端〔変異〕の倍は (1492) で消えた）')
setc('S16-36', 5, 'Politics.cs:698:militia', 'Politics.cs:663:militia')
setc('S16-36', 10, 'InstrumentsDiscontent.cs:106', 'InstrumentsDiscontent.cs:85')
open(p, 'wb').write('\n'.join(L).encode('utf-8')); print('ok')
