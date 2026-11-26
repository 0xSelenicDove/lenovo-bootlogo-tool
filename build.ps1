# Builds BootLogoTool.exe with the C# compiler that ships with Windows (no SDK needed).
# The exe must be 32-bit (/platform:x86) because Lenovo's AIToolAPI.dll is 32-bit.
$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x86 /optimize+ /win32manifest:app.manifest `
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
  /out:BootLogoTool.exe BootLogoTool.cs
if ($LASTEXITCODE -eq 0) { "Built BootLogoTool.exe. Put Lenovo's AIToolAPI.dll (the newer one that exports SetLogDIYCheck) next to it." }
