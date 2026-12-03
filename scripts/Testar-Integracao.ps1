# Testes HTTP reais, somente para o banco ficticio de integracao.
[CmdletBinding()]
param([switch]$ConfirmarBancoDeTeste, [switch]$ConsultaExterna)
$ErrorActionPreference = 'Stop'
if (-not $ConfirmarBancoDeTeste) { throw 'Inicie o servidor com NutriLifeIntegrationDb na porta 5181 e confirme com -ConfirmarBancoDeTeste.' }
$base = 'http://localhost:5181'
$cred = Get-Credential -UserName 'nutri@nutrilife.test' -Message 'Senha comum das contas ficticias do banco de integracao'
$senha = $cred.GetNetworkCredential().Password
$script:total = 0
$tag = 'Integracao-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
function Request($method, $path, $token, $body, [int]$expected) {
    $argsWeb = @{ Uri = "$base$path"; Method = $method; UseBasicParsing = $true; ErrorAction = 'Stop'; TimeoutSec = 30 }
    if ($token) { $argsWeb.Headers = @{ Authorization = "Bearer $token" } }
    if ($null -ne $body) { $argsWeb.ContentType = 'application/json'; $argsWeb.Body = ConvertTo-Json -InputObject $body -Depth 10 -Compress }
    $data = $null
    try { $r = Invoke-WebRequest @argsWeb; $status = [int]$r.StatusCode; if ($r.Content) { $data = ConvertFrom-Json -InputObject $r.Content } }
    catch { if ($null -eq $_.Exception.Response) { throw "Falha de conexao em $method $path. Verifique o servidor." }; $status = [int]$_.Exception.Response.StatusCode }
    if ($status -ne $expected) { throw "$method $path : esperado $expected, recebido $status" }
    $script:total++
    Write-Host "OK $method $path : $status" -ForegroundColor Green
    return @{ Body = $data; Status = $status }
}
function Assert($condition, $message) {
    if (-not $condition) { throw $message }
    $script:total++
    Write-Host "OK $message" -ForegroundColor Green
}
try {
    $catalogo = @( (Request 'GET' '/api/alimentos' $null $null 200).Body )
    Assert ($catalogo.Count -ge 2) 'Catalogo inicial tem pelo menos dois alimentos'
    $null = Request 'GET' "/api/alimentos/$($catalogo[0].id)" $null $null 200
    $null = Request 'GET' '/api/alimentos/categorias' $null $null 200
    $null = Request 'GET' '/api/planos' $null $null 401
    $nutri = (Request 'POST' '/api/auth/login' $null @{ email='nutri@nutrilife.test'; senha=$senha } 200).Body.accessToken
    $pac = (Request 'POST' '/api/auth/login' $null @{ email='paciente@nutrilife.test'; senha=$senha } 200).Body.accessToken
    $admin = (Request 'POST' '/api/auth/login' $null @{ email='admin@nutrilife.test'; senha=$senha } 200).Body.accessToken
    Assert ($nutri -and $pac -and $admin) 'Tres tokens recebidos (nao exibidos)'
    $null = Request 'GET' '/api/auth/verificar-nutricionista' $nutri $null 200
    $null = Request 'GET' '/api/auth/verificar-nutricionista' $pac $null 403
    $me = (Request 'GET' '/api/auth/me' $pac $null 200).Body
    $null = Request 'GET' '/api/pacientes' $nutri $null 200
    $null = Request 'GET' '/api/pacientes' $pac $null 403
    $null = Request 'GET' '/api/pacientes/pesquisa' $null $null 401
    $null = Request 'GET' '/api/pacientes/pesquisa' $pac $null 403
    $null = Request 'GET' '/api/pacientes/pesquisa?pagina=0' $nutri $null 400
    $null = Request 'GET' '/api/pacientes/pesquisa?tamanho=51' $nutri $null 400
    $porId = (Request 'GET' "/api/pacientes/pesquisa?termo=$($me.id)&pagina=1&tamanho=1" $nutri $null 200).Body
    Assert ($porId.pagina -eq 1 -and $porId.tamanho -eq 1 -and @($porId.itens | Where-Object { $_.id -eq $me.id }).Count -eq 1) 'Pesquisa por ID e tamanho da pagina'
    $termo = [Uri]::EscapeDataString([string]$me.nome)
    $porNome = (Request 'GET' "/api/pacientes/pesquisa?termo=$termo" $admin $null 200).Body
    Assert (@($porNome.itens | Where-Object { $_.id -eq $me.id }).Count -eq 1) 'Pesquisa por nome do paciente'
    $vazio = (Request 'GET' "/api/pacientes/pesquisa?termo=$tag" $nutri $null 200).Body
    Assert (@($vazio.itens).Count -eq 0 -and -not $vazio.temMais) 'Pesquisa sem correspondencia'
    $food = @{ nome=$tag; energiaKcalPor100g=120; proteinaGPor100g=5; categoriaAlimentoId=$null; codigoBarras=$null }
    $null = Request 'POST' '/api/alimentos' $pac $food 403
    $novo = (Request 'POST' '/api/alimentos' $nutri $food 201).Body
    $food.energiaKcalPor100g = 140
    $editado = (Request 'PUT' "/api/alimentos/$($novo.id)" $nutri $food 200).Body
    Assert ([decimal]$editado.energiaKcalPor100g -eq 140) 'CRUD: energia atualizada'
    $null = Request 'DELETE' "/api/alimentos/$($novo.id)" $nutri $null 204
    $null = Request 'GET' "/api/alimentos/$($novo.id)" $null $null 404
    $null = Request 'GET' '/api/alimentos/openfoodfacts/123' $nutri $null 400
    $a = $catalogo[0]; $b = $catalogo[1]
    if ($ConsultaExterna) {
        $codigo = '3017620422003'
        $externo = (Request 'GET' "/api/alimentos/openfoodfacts/$codigo" $nutri $null 200).Body
        Assert ($externo.baseNutricional -eq '100 g' -and $externo.unidadeEnergia -eq 'kcal') 'Consulta externa real: base e unidade confirmadas'
        $b = @($catalogo | Where-Object { $_.codigoBarras -eq $codigo }) | Select-Object -First 1
        if ($null -eq $b) { $b = (Request 'POST' "/api/alimentos/importar/$codigo" $nutri $null 201).Body }
        $null = Request 'POST' "/api/alimentos/importar/$codigo" $nutri $null 409
        Assert ($b.origem -eq 'Open Food Facts') 'Produto de origem externa persistido'
        $a = @($catalogo | Where-Object { $_.id -ne $b.id }) | Select-Object -First 1
        Write-Host ('Consulta real em ' + $externo.consultadoEmUtc + '; codigo ' + $codigo)
    }
    $plano = @{ pacienteId=$me.id; titulo=$tag; inicio=(Get-Date -Format 'yyyy-MM-dd'); refeicoes=@(@{ nome='Teste'; itens=@(@{ alimentoId=$a.id; gramas=0 },@{ alimentoId=$b.id; gramas=20 }) }) }
    $null = Request 'POST' '/api/planos' $nutri $plano 400
    $plano.refeicoes[0].itens[0].gramas = 150
    $null = Request 'POST' '/api/planos' $pac $plano 403
    $criado = (Request 'POST' '/api/planos' $nutri $plano 201).Body
    $esperado = [decimal]$a.energiaKcalPor100g * [decimal]1.5 + [decimal]$b.energiaKcalPor100g * [decimal]0.2
    Assert ([Math]::Abs([decimal]$criado.energiaKcal - [decimal]$esperado) -lt 0.0001) 'Calculo proporcional da energia correto'
    $vinculados = (Request 'GET' "/api/pacientes/pesquisa?termo=$($me.id)&somenteComPlano=true" $nutri $null 200).Body
    Assert (@($vinculados.itens | Where-Object { $_.id -eq $me.id }).Count -eq 1) 'Pesquisa de acompanhamento inclui paciente vinculado'
    $recuperado = (Request 'GET' "/api/planos/$($criado.id)" $pac $null 200).Body
    Assert ($recuperado.id -eq $criado.id -and $recuperado.pacienteId -eq $me.id -and @($recuperado.refeicoes[0].itens).Count -eq 2) 'Paciente recuperou plano persistido com dois itens'
    Assert ([decimal]$recuperado.energiaKcal -eq [decimal]$criado.energiaKcal) 'Total recuperado confere com a criacao'
    $null = Request 'GET' "/api/planos/$($criado.id)" $admin $null 200
    $null = Request 'DELETE' "/api/alimentos/$($a.id)" $nutri $null 409
    $url = "/api/pacientes/$($me.id)/acompanhamento"
    $null = Request 'POST' "$url/avaliacoes" $pac @{observacoes=$tag} 403
    $null = Request 'POST' "$url/avaliacoes" $nutri @{observacoes=$tag} 201
    $null = Request 'POST' "$url/medicoes" $nutri @{data=(Get-Date -Format 'yyyy-MM-dd'); pesoKg=75.5; alturaCm=175} 201
    # A meta do seed pode ter sido criada por uma execucao anterior.
    $antes = (Request 'GET' $url $nutri $null 200).Body
    $metaExiste = @($antes.metas | Where-Object { $_.nutrienteId -eq 1 }).Count -gt 0
    $statusMeta = if ($metaExiste) { 200 } else { 201 }
    $null = Request 'POST' "$url/metas" $nutri @{nutrienteId=1; valorDiario=80} $statusMeta
    $acomp = (Request 'GET' $url $pac $null 200).Body
    Assert (@($acomp.avaliacoes | Where-Object { $_.observacoes -eq $tag }).Count -eq 1) 'Paciente recuperou avaliacao criada'
    Assert (@($acomp.metas | Where-Object { $_.nutrienteId -eq 1 -and $_.valorDiario -eq 80 }).Count -ge 1) 'Paciente recuperou meta'
    Write-Host "SUCESSO: $script:total verificacoes HTTP e de dados. Plano de teste ID: $($criado.id)." -ForegroundColor Green
    if (-not $ConsultaExterna) { Write-Host 'Consulta real externa nao executada (opcional -ConsultaExterna).' }
} finally { Remove-Variable senha,cred,nutri,pac,admin -ErrorAction SilentlyContinue }
