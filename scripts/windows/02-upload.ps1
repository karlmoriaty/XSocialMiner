# Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
<#
.SYNOPSIS
    把生成的日志上传到 hadoop1 的采集目录
.EXAMPLE
    .\02-upload.ps1 -Host 192.168.30.11 -User root
#>
param(
    [string]$Host = '192.168.30.11',
    [string]$User = 'root',
    [string]$RemoteDir = '/export/data/weblog/2499041610239',
    [string]$Source = 'data'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$local = Join-Path $root $Source
$files = Get-ChildItem $local -Filter 'access-*.log'
if (-not $files) {
    throw "没有找到日志文件：$local"
}

ssh "$User@$Host" "mkdir -p $RemoteDir"
foreach ($f in $files) {
    Write-Output "上传 $($f.Name)"
    scp $f.FullName "$User@${Host}:$RemoteDir/"
}

ssh "$User@$Host" "ls -l $RemoteDir"
