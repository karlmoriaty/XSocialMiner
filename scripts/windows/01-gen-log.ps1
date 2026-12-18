# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
<#
.SYNOPSIS
    生成模拟访问日志（Windows 侧执行）
.EXAMPLE
    .\01-gen-log.ps1 -Days 3 -RowsPerDay 35000 -Start 2026-12-15
#>
param(
    [int]$Days = 3,
    [int]$RowsPerDay = 35000,
    [string]$Start = '2026-12-15',
    [int]$Sessions = 2500,
    [string]$Task = 'KM-0239',
    [string]$Out = 'data'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'tools\XSocialMiner.LogGen\XSocialMiner.LogGen.csproj'
$dll = Join-Path $root 'tools\XSocialMiner.LogGen\bin\Release\net10.0\XSocialMiner.LogGen.dll'
$outPath = Join-Path $root $Out

dotnet build $project -c Release --nologo | Out-Null
dotnet $dll --days $Days --rows-per-day $RowsPerDay --start $Start --sessions $Sessions --task $Task --out $outPath

$total = (Get-ChildItem $outPath -Filter '*.log' | Get-Content | Measure-Object -Line).Lines
Write-Output "生成完成：$total 行，目录 $outPath"
