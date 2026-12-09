# Creates or refreshes the "Bayrak Avı" shortcut on the Desktop. Called after every Windows build.
param([Parameter(Mandatory)][string]$Target)

$link = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Bayrak Avı.lnk'
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
$shortcut.TargetPath = $Target
$shortcut.WorkingDirectory = Split-Path $Target
$shortcut.IconLocation = "$Target,0"
$shortcut.Save()
Write-Host "Desktop shortcut -> $Target"
