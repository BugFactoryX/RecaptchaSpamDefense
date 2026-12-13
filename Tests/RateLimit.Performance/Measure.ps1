param(
  [ValidateRange(1, 15)][int]$Repetitions = 3,
  [ValidateRange(1, 16)][int]$Workers = [Math]::Min(8, [Environment]::ProcessorCount),
  [string]$OutputDirectory = [System.IO.Path]::GetTempPath(),
  [string]$PackageSource
)

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$spamPath = 'Package/RecaptchaSpamDefense.Core/Infrastructure/Spam'
$revision = 'eeca549973aebe550efa2190351660655019601e'
$originalLines = git -C $repository show "${revision}:$spamPath/InMemoryRateLimitStore.cs"
if ($LASTEXITCODE -ne 0) { throw "Original benchmark baseline is unavailable at $revision." }
$originalEntry = git -C $repository show "${revision}:$spamPath/Entry.cs"
if ($LASTEXITCODE -ne 0) { throw "Original benchmark entry type is unavailable at $revision." }

$parent = (Resolve-Path -LiteralPath $OutputDirectory).Path
$run = Join-Path $parent ('rl' + [Guid]::NewGuid().ToString('N').Substring(0, 5))
New-Item -ItemType Directory -Path $run | Out-Null
$artifacts = Join-Path $run 'a'
$project = Join-Path $run 'RateLimitPerformance.csproj'

function Write-Baseline([string]$Source, [string]$ClassName) {
  $imports = @'
using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using RecaptchaSpamDefense.Core.Infrastructure.Spam;
using RecaptchaSpamDefense.Core.Options;

'@
  $sourceWithoutFriendAssembly = $Source.TrimStart([char]0xFEFF) -replace '(?m)^\[assembly: InternalsVisibleTo.*\]\r?\n', ''
  $renamed = $sourceWithoutFriendAssembly.Replace('namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;', 'namespace RateLimitPerformance.Baselines;')
  $renamed = $renamed.Replace('InMemoryRateLimitStore', $ClassName)
  Set-Content -LiteralPath (Join-Path $run "$ClassName.cs") -Value ($imports + $renamed) -Encoding utf8
}

Write-Baseline ($originalLines -join [Environment]::NewLine) 'OriginalStore'
Write-Baseline ($originalEntry -join [Environment]::NewLine) 'Entry'
Write-Baseline (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Etap1Store.cs.txt') -Raw) 'Etap1Store'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Program.cs') -Destination $run

$coreProject = Join-Path $repository 'Package/RecaptchaSpamDefense.Core/RecaptchaSpamDefense.Core.csproj'
$reference = [Security.SecurityElement]::Escape($coreProject)
Set-Content -LiteralPath $project -Encoding utf8 -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TieredCompilation>false</TieredCompilation>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$reference" />
  </ItemGroup>
</Project>
"@

$buildArguments = @($project, '-c', 'Release', '--artifacts-path', $artifacts, '-m:1', '-nr:false', '-p:UseSharedCompilation=false', '-v:minimal')
if ($PackageSource) {
  $buildArguments += @('--source', $PackageSource, '-p:NuGetAudit=false')
}

Write-Output "Benchmark artifacts: $run"
dotnet build @buildArguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet run --project $project -c Release --artifacts-path $artifacts --no-build --no-restore -- $Repetitions $Workers
exit $LASTEXITCODE
