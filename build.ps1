param([ValidateSet('x64','x86')][string]$arch='x64',[switch]$Tests)
$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
  $target=if($arch -eq 'x64'){'x86_64-pc-windows-msvc'}else{'i686-pc-windows-msvc'}
  $net="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
  if(!(Test-Path $net)){$net="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319"}
  if(Test-Path $arch){throw 'Use a clean build directory.'}
  [void](New-Item -ItemType Directory -Path $arch)
  $rust=@('--edition=2021',"--target=$target",'-C','target-feature=+crt-static','-C','opt-level=s','-C','strip=symbols','--remap-path-prefix',"$PWD=.")
  if($Tests){
    & rustc core/lib.rs @rust --test -o "$arch\unit.exe"
    if($LASTEXITCODE){throw 'Rust test compile'}
    & ".\$arch\unit.exe"
    if($LASTEXITCODE){throw 'Rust tests'}
  }
  & rustc core/lib.rs @rust --crate-type staticlib -C panic=abort -C lto -C codegen-units=1 -o "$arch\core.lib"
  if($LASTEXITCODE){throw 'Rust core'}
  & rc.exe /nologo /fo "$arch\app.res" app.rc
  if($LASTEXITCODE){throw 'Resources'}
  $flags=@('/nologo','/codepage:65001','/target:module','/platform:anycpu','/optimize+',"/lib:$net\WPF",'/r:System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Management.dll,Microsoft.CSharp.dll')
  $src=@(Get-ChildItem desktop -File -Recurse -Filter '*.cs' | Sort-Object FullName | ForEach-Object { $_.FullName })
  $exports=@('abi','idle','select','role','pressure','plan','drop','tick','open','apply','restore','close')|ForEach-Object {"/export:live_$_"}
  function Build-App($name,$entry,$subsystem,$sources){
    & "$net\csc.exe" @flags "/out:$arch\$name.netmodule" @sources
    if($LASTEXITCODE){throw 'C# module'}
    & link.exe /nologo /ltcg /opt:ref,icf /clrimagetype:ijw /clrthreadattribute:sta /dynamicbase /nxcompat /manifest:no /assemblyresource:LICENSE,GXLicense "/machine:$arch" "/subsystem:$subsystem" "/entry:$entry.Main" "/out:$arch\$name.exe" "$arch\$name.netmodule" "$arch\app.res" "$arch\core.lib" @exports mscoree.lib kernel32.lib ntdll.lib userenv.lib ws2_32.lib dbghelp.lib synchronization.lib libcmt.lib libvcruntime.lib libucrt.lib
    if($LASTEXITCODE){throw 'Link'}
  }
  Build-App "LiveOptimizer-$arch" Studio windows $src
  Rename-Item -LiteralPath "$arch\LiveOptimizer-$arch.exe" -NewName "直播优化助手-$arch.exe"
  if($Tests){Build-App 'Check' Checks console ($src+@('tests\Checks.cs'))}
} finally {Pop-Location}

