<#
.SYNOPSIS
    Registers a nightly Windows Scheduled Task to back up the FitnessHome SQL Server Express database.
#>
[CmdletBinding()]
param(
    [string]$TaskName = 'FitnessHome-DailyDbBackup',
    [string]$AtTime = '02:00',
    [string]$SqlServerInstance = '.\SQLEXPRESS',
    [string]$DatabaseName = 'fitness-home',
    [string]$BackupRoot = 'C:\ProgramData\FitnessHome\backups',
    [int]$RetentionDays = 30,
    [string]$OffsiteCopyPath = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]$identity
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Register-BackupTask.ps1 must be run as Administrator."
}

$backupScript = (Resolve-Path (Join-Path $PSScriptRoot 'Backup-Database.ps1')).Path
$argList = @(
    '-NoProfile',
    '-ExecutionPolicy', 'Bypass',
    '-File', "`"$backupScript`"",
    '-SqlServerInstance', "`"$SqlServerInstance`"",
    '-DatabaseName', "`"$DatabaseName`"",
    '-BackupRoot', "`"$BackupRoot`"",
    '-RetentionDays', $RetentionDays
)

if (-not [string]::IsNullOrWhiteSpace($OffsiteCopyPath)) {
    $argList += @('-OffsiteCopyPath', "`"$OffsiteCopyPath`"")
}

$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument ($argList -join ' ')
$trigger = New-ScheduledTaskTrigger -Daily -At $AtTime
$taskPrincipal = New-ScheduledTaskPrincipal -UserId 'NT AUTHORITY\SYSTEM' -LogonType ServiceAccount -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet `
    -StartWhenAvailable `
    -ExecutionTimeLimit (New-TimeSpan -Minutes 30) `
    -RestartCount 2 `
    -RestartInterval (New-TimeSpan -Minutes 5)

Register-ScheduledTask `
    -TaskName $TaskName `
    -Action $action `
    -Trigger $trigger `
    -Principal $taskPrincipal `
    -Settings $settings `
    -Description 'Nightly verified backup of FitnessHome [fitness-home] SQL Server Express database.' `
    -Force | Out-Null

Write-Host "Registered scheduled task '$TaskName' running daily at $AtTime under SYSTEM." -ForegroundColor Green
