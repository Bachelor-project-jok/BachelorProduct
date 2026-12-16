$ErrorActionPreference = "Stop"

$projectDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$outputDirectory = Join-Path $projectDirectory "build32"
$vsWhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"

if (-not (Test-Path $vsWhere))
{
    throw "Visual Studio installer was not found. Install Visual Studio with Desktop development with C++."
}

$visualStudioDirectory = & $vsWhere `
    -latest `
    -prerelease `
    -products * `
    -property installationPath

if ([string]::IsNullOrWhiteSpace($visualStudioDirectory))
{
    throw "A Visual Studio C++ installation was not found."
}

$developerCommandFile = Join-Path $visualStudioDirectory "Common7\Tools\VsDevCmd.bat"
$sourceFile = Join-Path $projectDirectory "fakedll.cpp"
$outputFile = Join-Path $outputDirectory "fakedll.dll"
$objectFile = Join-Path $outputDirectory "fakedll.obj"
$definitionFile = Join-Path $projectDirectory "fakedll.def"

New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null

$command = 'call "' + $developerCommandFile + '" -arch=x86 && cl.exe /nologo /LD /EHsc /std:c++14 "' +
    $sourceFile + '" /Fo:"' + $objectFile + '" /Fe:"' + $outputFile +
    '" /link /DEF:"' + $definitionFile + '"'

& $env:ComSpec /d /s /c $command

if ($LASTEXITCODE -ne 0)
{
    throw "The DLL build failed with exit code $LASTEXITCODE."
}

Write-Host "Built 32-bit DLL: $outputFile"