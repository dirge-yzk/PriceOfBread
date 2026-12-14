# (1893) c263eb 突然変異の当て方（使い捨ての木のファイルをバイトで書き換える・改行を保つ）。
# 使い方: python -I -X utf8 mut_eb.py <木の根> <M1|M2|M3|M4|M6|M7|M8|M9|M10>
#   M1 外す線を FriendlyTensionMax に戻す（1 回目の形）・M2 外しを消す（main の形）・M3 ならしの条件を外す・M4 交戦中も外す・
#   M6 逆の向き（大 Id→小 Id）のならしの条項を消す・M7 計器：往復を数えない・M8 計器：旧の線の資格を新の線で数える・M9 計器：往復の間の月数に 1 を足す・M10 計器：ならしだけの形の長さを足さない。
import sys, os

root, m = sys.argv[1], sys.argv[2]
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'
INS = 'PriceOfBread.SimCore/Instruments/InstrumentsDipcool.cs'
RAMP = 'if (_tensionRamp.GetValueOrDefault(k) > 0 || _tensionRamp.GetValueOrDefault((lo << 32) | (uint)hi) > 0) continue;'
LINE = 'if (warKeys.Contains(k) || !(_tension.GetValueOrDefault(k) < c.RivalTensionThreshold)) continue;'
MUT = {
    'M1': (DIP, LINE, 'if (warKeys.Contains(k) || !(_tension.GetValueOrDefault(k) < c.FriendlyTensionMax)) continue;   // 突然変異 M1：旧の線へ戻す'),
    'M2': (DIP, '                _embargo.Remove(k);\r\n            }\r\n        }\r\n        if (embPre',
           '                // 突然変異 M2：外しを消す\r\n            }\r\n        }\r\n        if (embPre'),
    'M3': (DIP, RAMP, 'if (lo < 0 && hi < 0) continue;   // 突然変異 M3：ならしの条件を外す'),
    'M4': (DIP, LINE, 'if (warKeys.Count < 0 || !(_tension.GetValueOrDefault(k) < c.RivalTensionThreshold)) continue;   // 突然変異 M4：交戦中も外す'),
    'M6': (DIP, RAMP, 'if (_tensionRamp.GetValueOrDefault(k) > 0 || lo < 0) continue;   // 突然変異 M6：逆の向きのならしの条項を消す'),
    'M7': (INS, '{ a.EmbReraise++; a.EmbReraiseGap', '{ a.EmbReraise += 0; a.EmbReraiseGap'),
    'M8': (INS, 'if (tk < c.FriendlyTensionMax && !rampUp) a.EmbExitOld++;', 'if (tk < c.RivalTensionThreshold && !rampUp) a.EmbExitOld++;'),
    'M9': (INS, 'a.EmbReraiseGap += sk.EmbClock - r0;', 'a.EmbReraiseGap += sk.EmbClock - r0 + 1;'),
    'M10': (INS, 'a.EmbAltRampAge += sk.EmbClock - sk.EmbStart[k];', 'a.EmbAltRampAge += 0;'),
}
rel, old, new = MUT[m]
p = os.path.join(root, rel)
b = open(p, 'rb').read()
old, new = old.encode('utf-8'), new.encode('utf-8')
assert b.count(old) == 1, f'{m}: 当てる所が 1 か所でない（{b.count(old)}）'
open(p, 'wb').write(b.replace(old, new))
print(f'{m} を当てた（{rel}）')
