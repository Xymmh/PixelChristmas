# 用 Windows 自带的 .NET Framework 编译器构建，不需要安装任何东西
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
$out = 'dist\PixelChristmas.exe'
$a = '/nologo', '/codepage:65001', '/target:winexe', '/optimize+', '/unsafe', '/platform:x64', "/out:$out", '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/win32manifest:src\app.manifest', 'src\*.cs'
& $csc $a; if ($LASTEXITCODE) { exit 1 }
# 图标由程序自己画出来，再嵌回 exe
Start-Process -Wait "$PSScriptRoot\$out" -ArgumentList '--icon', "`"$PSScriptRoot\src\app.ico`""
& $csc ($a + '/win32icon:src\app.ico'); if ($LASTEXITCODE) { exit 1 }
"OK $out $((Get-Item $out).Length) bytes"
