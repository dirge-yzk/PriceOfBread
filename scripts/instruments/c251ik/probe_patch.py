import sys
p=sys.argv[1]
b=open(p,'rb').read()
def rep(old,new):
    global b
    o=old.encode('utf-8'); n=new.encode('utf-8')
    assert b.count(o)==1,(old,b.count(o))
    b=b.replace(o,n)
rep("    private const int IdleHashLegacySlot = 125;","    private const int IdleHashLegacySlot = 125;\n    internal static int IkMode = 0;   // probe c251ik: 0=compat 1=g 2=name\n    internal static uint IkNameKey(string s) { uint h = 2166136261u; foreach (char ch in s) h = (h ^ ch) * 16777619u; return h; }")
rep("        uint idleQ = 0; uint[] idleKey = sc.IdleKey;","        uint idleQ = 0; uint[] idleKey = sc.IdleKey;\n        var ikGk = new uint[gc]; for (int q0 = 0; q0 < gc; q0++) ikGk[q0] = goodById[q0] is { } gk0 ? IkNameKey(gk0.Name) : 0u;")
rep("((uint)(g >= IdleHashLegacySlot ? g + 1 : g) * 0x9E3779B1u)","((IkMode == 0 ? (uint)(g >= IdleHashLegacySlot ? g + 1 : g) : IkMode == 1 ? (uint)g : ikGk[g]) * 0x9E3779B1u)")
open(p,'wb').write(b)
print("ok")
