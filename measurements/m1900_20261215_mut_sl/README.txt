M1 = monRent の条件を TeaId から SaltId へ（茶の枝を外す）→ ProductionDiagTests4.独占レントの度合は… が赤（Expected 0.15 Actual 0）
M2 = 塩の枝を戻す（gi == SaltId || gi == TeaId）→ 同じ試験が赤（塩のレント Expected 0 Actual 0.15）
SimCore は git checkout で元に戻した。M2.txt は警告行が混じる（先頭 6 行の grep）。
