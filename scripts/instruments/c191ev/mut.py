# (1635) 使い捨て：突然変異を 1 つ当てる（木 $1・名 $2）。1 か所だけ当たることを確かめる。
import sys
T, M = sys.argv[1], sys.argv[2]
S = 'PriceOfBread.SimCore/'
MUT = {
 'M1': [(S+'EventRecord.cs', '"{Year} {Actor}×{Target} 開戦（緊張{0:F0}）"', '"{Year} {Actor}×{Target} 閉戦（緊張{0:F0}）"')],
 'M2': [(S+'EventRecord.cs', '"{Year} {Actor}×{Target} 開戦（緊張{0:F0}）"', '"{Year} {Target}×{Actor} 開戦（緊張{0:F0}）"')],
 'M2c': [(S+'Diplomacy.cs', 'Log.On?.Add(EventForm.WarDeclared, _year, [EventRef.Actor(a), EventRef.Target(b)], Tension(a, b));', 'Log.On?.Add(EventForm.WarDeclared, _year, [EventRef.Actor(b), EventRef.Target(a)], Tension(a, b));')],
 'M3': [(S+'EventRecord.cs', 'public readonly string? Name = name;', 'private readonly string? _name = name; public Power? P { get; init; } public string? Name => P is { } pp ? pp.Name : _name;'),
        (S+'EventRecord.cs', ': new(role, EventRefKind.Power, p.Id, p.Name);', ': new(role, EventRefKind.Power, p.Id, p.Name) { P = p };')],
 'M4': [(S+'World.cs', 'foreach (var r in PendingLog.Records) d.Log.Add(r);', 'foreach (var r in PendingLog.Records.Reverse()) d.Log.Add(r);')],
 'M5': [(S+'EventLogLine.cs', 'public EventLog? On => Enabled ? this : null;', 'public EventLog? On => this;')],
 'M6': [(S+'Diplomacy.cs', 'Log.On?.Add(EventForm.Submitted, _year, [EventRef.Actor(weak), EventRef.Target(strong)]);', 'Log.Add($"{_year} {weak.Name}が{strong.Name}に屈服（緊張緩和）");')],
 # (1639) c192evï¼0 ã®ãµãå¡ãè©¦é¨ã®çªç¶å¤ç°ï¼M2c ã¯ä¸ã®åãå·®åï¼
 'M7': [(S+'Politics.cs', '[EventRef.Actor(w.SelfPower), EventRef.Place(best.Region)]', '[EventRef.Place(best.Region), EventRef.Actor(w.SelfPower)]')],
 'M8': [(S+'Diplomacy.cs', 'Log.On?.Add(EventForm.Battle, _year, [EventRef.Actor(winner), EventRef.Target(loser)]', 'Log.On?.Add(EventForm.Battle, _year, [EventRef.Actor(loser), EventRef.Target(winner)]')],
 'M9': [(S+'Diplomacy.cs', '[EventRef.Actor(player), EventRef.Target(call.Caller)]', '[EventRef.Actor(call.Caller), EventRef.Target(player)]')],
}
for fn, old, new in MUT[M]:
    p = T + '/' + fn
    b = open(p, 'rb').read()
    assert b.count(old.encode()) == 1, (M, fn, b.count(old.encode()))
    open(p, 'wb').write(b.replace(old.encode(), new.encode()))
print('applied', M)
