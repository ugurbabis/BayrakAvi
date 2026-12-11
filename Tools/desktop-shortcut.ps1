# Creates or refreshes the "Bayrak Avı" shortcut on the Desktop. Called after every Windows build.
param([Parameter(Mandatory)][string]$Target)

$link = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Bayrak Avı.lnk'
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
$shortcut.TargetPath = $Target
$shortcut.WorkingDirectory = Split-Path $Target
# Icon from logo.ico next to the exe: a file of its own, so Windows does not keep showing an old icon
# it cached for the exe.
$icon = Join-Path (Split-Path $Target) 'logo.ico'
$shortcut.IconLocation = if (Test-Path $icon) { "$icon,0" } else { "$Target,0" }
$shortcut.Save()
Write-Host "Desktop shortcut -> $Target"
