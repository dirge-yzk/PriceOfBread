# (1889) c262eb 突然変異の当て方（使い捨ての木の Diplomacy.cs をバイトで書き換える・CRLF を保つ）。
# 使い方: python -I -X utf8 mut_eb.py <Diplomacy.cs の道> <M1|M2|M3|M4|M5>
#   M1 外しを消す（旧へ）・M2 ならしの条件を外す・M3 交戦中も外す・M4 線を無視して毎月外す（緊張の条件を外す）・M5 緩和の負のならしでも止める（前半の形）。
import sys

p, m = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
MUT = {
    'M1': ('                _embargo.Remove(k);\r\n            }\r\n        }\r\n        if (embPre',
           '                // 突然変異 M1：外しを消す\r\n            }\r\n        }\r\n        if (embPre'),
    'M2': ('if (_tensionRamp.GetValueOrDefault(k) > 0 || _tensionRamp.GetValueOrDefault((lo << 32) | (uint)hi) > 0) continue;',
           'if (lo < 0 && hi < 0) continue;   // 突然変異 M2：ならしの条件を外す'),
    'M5': ('if (_tensionRamp.GetValueOrDefault(k) > 0 || _tensionRamp.GetValueOrDefault((lo << 32) | (uint)hi) > 0) continue;',
           'if (_tensionRamp.ContainsKey(k) || _tensionRamp.ContainsKey((lo << 32) | (uint)hi)) continue;   // 突然変異 M5：緩和の負のならしでも止める（前半の形）'),
    'M3': ('if (warKeys.Contains(k) || !(_tension.GetValueOrDefault(k) < c.FriendlyTensionMax)) continue;',
           'if (warKeys.Count < 0 || !(_tension.GetValueOrDefault(k) < c.FriendlyTensionMax)) continue;   // 突然変異 M3：交戦中も外す'),
    'M4': ('if (warKeys.Contains(k) || !(_tension.GetValueOrDefault(k) < c.FriendlyTensionMax)) continue;',
           'if (warKeys.Contains(k)) continue;   // 突然変異 M4：線を無視する'),
}
old, new = (s.encode('utf-8') for s in MUT[m])
assert b.count(old) == 1, f'{m}: 当てる所が 1 か所でない（{b.count(old)}）'
open(p, 'wb').write(b.replace(old, new))
print(f'{m} を当てた')
