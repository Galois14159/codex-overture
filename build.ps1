[CmdletBinding()]
param([switch]$Test, [switch]$Package)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The .NET Framework x64 compiler is unavailable.'
}
$sources = Join-Path $PSScriptRoot 'src'
$pageDir = Join-Path $sources 'page'
$pageScripts = @()
if (Test-Path -LiteralPath $pageDir) {
    $pageScripts = @(Get-ChildItem -LiteralPath $pageDir -Filter '*.js' -File | Sort-Object Name)
}

function Invoke-Compiler([string]$target, [string]$output, [string[]]$extraSources, [string]$main) {
    $compilerArgs = @('/nologo', ('/target:' + $target), '/platform:x64', '/optimize+', '/codepage:65001',
        ('/win32manifest:' + (Join-Path $sources 'app.manifest')), ('/out:' + $output))
    if ($main) { $compilerArgs += '/main:' + $main }
    $icon = Join-Path $sources 'app.ico'
    if (Test-Path -LiteralPath $icon) { $compilerArgs += '/win32icon:' + $icon }
    $compilerArgs += @('System.dll', 'System.Core.dll', 'System.Runtime.Serialization.dll', 'System.Xaml.dll',
        'System.Web.Extensions.dll') | ForEach-Object { '/reference:' + $_ }
    $compilerArgs += @('WindowsBase.dll', 'PresentationCore.dll', 'PresentationFramework.dll') |
        ForEach-Object { '/reference:' + (Join-Path $framework ('WPF\' + $_)) }
    $compilerArgs += $pageScripts | ForEach-Object { '/resource:' + $_.FullName + ',CodexOverture.page.' + $_.Name }
    $compilerArgs += Get-ChildItem -LiteralPath $sources -Filter '*.cs' -File |
        Sort-Object Name | Select-Object -ExpandProperty FullName
    $compilerArgs += $extraSources
    & $compiler @compilerArgs
    if ($LASTEXITCODE -ne 0) { throw ('Compilation of ' + $output + ' failed.') }
}

if ($Test) {
    $testDir = Join-Path $PSScriptRoot 'tests\bin'
    New-Item -ItemType Directory -Force -Path $testDir | Out-Null
    $testExe = Join-Path $testDir 'CodexOverture.Tests.exe'
    $testSources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tests') -Filter '*.cs' -File |
        Sort-Object Name | Select-Object -ExpandProperty FullName)
    Invoke-Compiler 'exe' $testExe $testSources 'CodexOverture.Tests.TestRunner'
    $node = Get-Command node -ErrorAction SilentlyContinue
    if ($node) {
        foreach ($script in $pageScripts) {
            & $node.Source --check $script.FullName
            if ($LASTEXITCODE -ne 0) { throw ('Syntax error in ' + $script.Name) }
        }
    } else {
        Write-Warning 'node is not installed; page script syntax was not checked.'
    }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    # The menu, run for real in Edge (Codex's engine). Skipped where Edge or node is missing.
    $edge = @(${env:ProgramFiles(x86)}, $env:ProgramFiles) | Where-Object { $_ } |
        ForEach-Object { Join-Path $_ 'Microsoft\Edge\Application\msedge.exe' } |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($node -and $edge) {
        & $node.Source (Join-Path $PSScriptRoot 'tests\menu-smoke.js') (Join-Path $pageDir 'menu.js') $edge
        if ($LASTEXITCODE -ne 0) { throw 'Menu smoke test failed.' }
    } else {
        Write-Warning 'Edge or node is missing; the menu smoke test was skipped.'
    }
    return
}

$output = Join-Path $PSScriptRoot 'Codex Overture.exe'
Invoke-Compiler 'winexe' $output @() $null
Write-Output $output

if ($Package) {
    $dist = Join-Path $PSScriptRoot 'dist'
    $stage = Join-Path $dist 'Codex Overture'
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    # Program files only. No "data" folder: unpacking an update over an old copy keeps the
    # user's settings and imported files.
    New-Item -ItemType Directory -Force -Path $stage | Out-Null
    Copy-Item -LiteralPath $output -Destination $stage
    foreach ($name in @('LICENSE', 'THIRD_PARTY_NOTICES.txt')) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $stage
    }
    Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'package') -File | Copy-Item -Destination $stage
    $zip = Join-Path $dist 'Codex Overture.zip'
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    Compress-Archive -LiteralPath $stage -DestinationPath $zip
    Get-Item -LiteralPath $zip | Select-Object FullName, Length
}
