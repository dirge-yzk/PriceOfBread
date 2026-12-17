import sys
src, dst, m = sys.argv[1:4]
t = open(src, 'rb').read().decode('utf-8')
a = '(?:★赤|緑|黄|赤|合格|未達|✗|○|〇|×|△|⚠) '
assert a in t
t = {'M1': lambda: t.replace("t = re.sub(r'^" + a + "', '', t)", 'pass'),
     'M2': lambda: t.replace('★赤|', ''),
     'M3': lambda: t.replace('合格|未達|', ''),
     'M4': lambda: t.replace("t = re.sub(r'^" + a + "', '', t)", "t = ''")}[m]()
open(dst, 'wb').write(t.encode('utf-8'))
