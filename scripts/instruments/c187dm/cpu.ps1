# (1618) c187dm の CPU 秒の比べ：selfplay-batch 1 種（種 1・668 四半期・計器なし）を A・B の順に回し、プロセスの CPU 秒と壁の秒を書く（記録だけ）。
# 呼び方：powershell -NoProfile -File scripts/instruments/c187dm/cpu.ps1 <A の Runner.dll> <A の木> <B の Runner.dll> <B の木> <出力.tsv>
param([string]$AD, [string]$AT, [string]$BD, [string]$BT, [string]$Out)
"腕`tCPU秒`t壁の秒`t他のdotnetの数" | Out-File -FilePath $Out -Encoding utf8
foreach ($arm in @('A', 'B')) {
    if ($arm -eq 'A') { $d = $AD; $t = $AT } else { $d = $BD; $t = $BT }
    $nd = @(Get-Process -Name dotnet -ErrorAction SilentlyContinue).Count
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process -FilePath dotnet -ArgumentList @($d, 'selfplay-batch', '1', '-', '0', '1') -WorkingDirectory $t -PassThru -NoNewWindow -RedirectStandardOutput "$Out.$arm.txt"
    $h = $p.Handle
    $p.WaitForExit()
    $sw.Stop()
    "{0}`t{1:F1}`t{2:F1}`t{3}" -f $arm, $p.TotalProcessorTime.TotalSeconds, $sw.Elapsed.TotalSeconds, $nd | Out-File -FilePath $Out -Append -Encoding utf8
}
Get-Content $Out
