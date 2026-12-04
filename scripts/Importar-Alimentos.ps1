[CmdletBinding()]
param(
    [string]$Csv,
    [ValidateSet('http://localhost:5180','http://localhost:5181')][string]$Base = 'http://localhost:5180',
    [ValidateRange(1,100)][int]$Maximo = 30,
    [switch]$ConfirmarImportacao
)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Csv)) {
    $Csv = Join-Path $PSScriptRoot '..\dados\alimentos-openfoodfacts.csv'
}
if (-not (Test-Path -LiteralPath $Csv)) { throw 'Arquivo CSV inexistente.' }
$rows = @(Import-Csv -LiteralPath $Csv -Encoding UTF8 -Delimiter ';')
if (-not $rows.Count -or -not ($rows[0].PSObject.Properties.Name -contains 'codigo')) { throw 'CSV vazio ou sem coluna codigo.' }
$codes = @($rows | ForEach-Object { ([string]$_.codigo).Trim() } | Where-Object { $_ -match '^[0-9]{8,14}$' } | Select-Object -Unique -First $Maximo)
if (-not $codes.Count) { throw 'Nenhum codigo valido (8 a 14 digitos).' }
Write-Host "Destino local: $Base. Codigos selecionados: $($codes.Count)."
if (-not $ConfirmarImportacao) { $codes; Write-Host 'Simulacao: nenhuma consulta ou gravacao. Use -ConfirmarImportacao para importar.'; return }
$cred = Get-Credential -UserName 'nutri@nutrilife.test' -Message 'Conta local de nutricionista ou administrador'
if ($null -eq $cred) { throw 'Login cancelado.' }
$login = Invoke-RestMethod -Method Post -Uri "$Base/api/auth/login" -ContentType 'application/json' -Body (@{email=$cred.UserName;senha=$cred.GetNetworkCredential().Password} | ConvertTo-Json -Compress)
if (-not $login.accessToken) { throw 'Login sem token.' }
$headers = @{Authorization="Bearer $($login.accessToken)"}
$report = New-Object 'System.Collections.Generic.List[object]'
$file = Join-Path ([System.IO.Path]::GetTempPath()) ("NutriLife-importacao-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.csv')
try {
    foreach ($code in $codes) {
        $status = 0; $nome = ''; $situacao = ''; $energia = $null; $proteina = $null; $stop = $false
        for ($attempt = 0; $attempt -lt 2; $attempt++) {
            try {
                $res = Invoke-WebRequest -UseBasicParsing -Uri "$Base/api/alimentos/importar/$code" -Method Post -Headers $headers -TimeoutSec 30
                $status = [int]$res.StatusCode
                $data = $res.Content | ConvertFrom-Json
                $nome = $data.nome; $energia = $data.energiaKcalPor100g; $proteina = $data.proteinaGPor100g
                $situacao = 'Importado'; break
            } catch {
                $status = 0
                if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
                if ($status -eq 429 -and $attempt -eq 0) { Write-Host 'Limite temporario atingido; aguardando 65 segundos.'; Start-Sleep -Seconds 65; continue }
                $situacao = switch ($status) {
                    409 { 'Conflito ou ja cadastrado' }
                    404 { 'Nao encontrado' }
                    422 { 'Dados insuficientes ou unidade incompatível' }
                    400 { 'Codigo invalido' }
                    429 { 'Limite atingido; reexecute mais tarde' }
                    401 { 'Sessao expirada ou login invalido' }
                    403 { 'Sem permissao' }
                    0 { 'Falha de conexao' }
                    default { "Falha HTTP $status" }
                }
                $stop = $status -in @(0,401,403,429,502,503,500)
                break
            }
        }
        $report.Add([pscustomobject]@{codigo=$code;http=$status;situacao=$situacao;nome=$nome;energiaKcalPor100g=$energia;proteinaGPor100g=$proteina})
        Write-Host "$code | $status | $situacao | $nome"
        if ($stop) { Write-Warning 'Lote interrompido por falha; corrija e execute novamente. Os importados permanecem no banco.'; break }
        # 10 tentativas/minuto no máximo, abaixo das 12 permissões/minuto locais.
        Start-Sleep -Seconds 6
    }
} finally {
    $report | Export-Csv -LiteralPath $file -Delimiter ';' -Encoding UTF8 -NoTypeInformation
    Remove-Variable login,headers,cred -ErrorAction SilentlyContinue
    Write-Host "Relatorio: $file"
}
$report | Group-Object situacao | Select-Object Count,Name | Format-Table -AutoSize
