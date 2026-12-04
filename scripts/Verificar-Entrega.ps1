# Executar na raiz do repositorio, com a aplicacao desligada.
[CmdletBinding()]
param([switch]$ExigirGitLimpo)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
$reportDir = Join-Path ([IO.Path]::GetTempPath()) ('NutriLife-auditoria-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
function Run-Native([string]$exe, [string[]]$arguments) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "$exe falhou com codigo $LASTEXITCODE" }
}
try {
    Write-Host '=== Git e SDK ===' -ForegroundColor Cyan
    Run-Native 'git' @('log','-1','--format=%H %s')
    Run-Native 'git' @('status','--short','--branch')
    $dirty = @(git status --porcelain)
    if ($LASTEXITCODE -ne 0) { throw 'Nao foi possivel verificar o Git.' }
    if ($dirty.Count -gt 0) {
        if ($ExigirGitLimpo) { throw 'Ha alteracoes locais. Revise e registre antes de validar o commit final.' }
        Write-Warning 'Arvore local modificada: o resultado nao comprova um commit limpo.'
    }
    Run-Native 'dotnet' @('--version')
    Write-Host '=== Arquivos esperados ===' -ForegroundColor Cyan
    $required = @('NutriLife.sln','NutriLife.Domain/NutriLife.Domain.csproj','NutriLife.Data/NutriLife.Data.csproj','NutriLife.Web/NutriLife.Web.csproj','NutriLife.Tests/NutriLife.Tests.csproj','NutriLife.Web/Controllers/AlimentosController.cs','NutriLife.Web/Controllers/PlanosController.cs','NutriLife.Web/Controllers/AcompanhamentoController.cs','NutriLife.Web/Controllers/PacientesController.cs','NutriLife.Web/Controllers/AuthController.cs','NutriLife.Web/Services/OpenFoodFactsService.cs','NutriLife.Web/Security/IdentitySeed.cs','NutriLife.Web/Pages/Painel.cshtml','NutriLife.Web/wwwroot/js/painel.js','NutriLife.Web/wwwroot/css/painel.css','scripts/Testar-Integracao.ps1','docs/contrato-frontend.md','docs/entrega/01-escopo.md','docs/entrega/02-diagramas.md','README.md','.github/workflows/ci.yml')
    foreach ($file in $required) { if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Arquivo ausente: $file" } }
    $entities = @(Get-ChildItem 'NutriLife.Domain/Entities' -Filter '*.cs' | Where-Object { (Get-Content $_.FullName -Raw) -match '\bclass\s+' -and (Get-Content $_.FullName -Raw) -notmatch '\babstract\s+class\b' })
    Write-Host "Arquivos de entidades concretas: $($entities.Count) (conferir mapeamento no EF)"
    if ($entities.Count -lt 16) { throw 'Menos de 16 arquivos de entidades concretas.' }
    foreach ($name in @('InitialDomain','AddIdentity','AddFoodImportMetadata')) {
        if (-not @(Get-ChildItem 'NutriLife.Data/Migrations' -Filter "*_${name}.cs").Count) { throw "Migration ausente: $name" }
    }
    Write-Host '=== Compilacao e testes ===' -ForegroundColor Cyan
    Run-Native 'dotnet' @('tool','restore')
    Run-Native 'dotnet' @('restore','NutriLife.sln')
    Run-Native 'dotnet' @('build','NutriLife.sln','--no-restore')
    Run-Native 'dotnet' @('test','NutriLife.sln','--no-build','--logger','trx','--results-directory',$reportDir)
    $total = 0; $passed = 0; $failed = 0
    foreach ($file in Get-ChildItem $reportDir -Filter '*.trx' -Recurse) {
        [xml]$trx = Get-Content $file.FullName -Raw
        $counters = $trx.SelectSingleNode("//*[local-name()='ResultSummary']/*[local-name()='Counters']")
        if ($null -eq $counters) { throw 'TRX sem contadores.' }
        $total += [int]$counters.total; $passed += [int]$counters.passed; $failed += [int]$counters.failed
    }
    Write-Host "xUnit: total=$total aprovados=$passed falhas=$failed"
    if ($total -lt 41 -or $passed -ne $total -or $failed -ne 0) { throw 'Resultado diferente do minimo de 41 testes aprovados.' }
    Write-Host '=== Auditoria NuGet (leia o resultado; exit code sozinho nao prova ausencia de vulnerabilidades) ===' -ForegroundColor Cyan
    Run-Native 'dotnet' @('list','NutriLife.sln','package','--vulnerable','--include-transitive')
    Write-Host '=== Autoria (nao publique os emails sem necessidade) ===' -ForegroundColor Cyan
    Run-Native 'git' @('shortlog','-sn','HEAD')
    Write-Host "Relatorios TRX: $reportDir" -ForegroundColor Green
    Write-Host 'Verificacao local concluida. Ainda execute o aceite visual, CI, SQL e integracao externa.' -ForegroundColor Green
} finally { Pop-Location }
