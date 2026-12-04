# Somente banco de integracao ficticio. Nao executar contra dados de producao.
[CmdletBinding()]
param([switch]$ConfirmarBancoDeTeste)
$ErrorActionPreference = 'Stop'
if (-not $ConfirmarBancoDeTeste) { throw 'Inicie NutriLifeIntegrationDb na porta 5181 e confirme.' }
$base = 'http://localhost:5181'
$cred = Get-Credential -UserName 'admin@nutrilife.test' -Message 'Senha das contas ficticias do banco de integracao'
$senha = $cred.GetNetworkCredential().Password
$tag = [Guid]::NewGuid().ToString('N').Substring(0,12)
$pass = 'Teste@9-' + $tag
$pass2 = 'Alterada@9-' + $tag
function Request($method,$path,$token,$body,[int]$expected) {
    $argsWeb = @{ Uri="$base$path"; Method=$method; UseBasicParsing=$true; ErrorAction='Stop'; TimeoutSec=30 }
    if ($token) { $argsWeb.Headers = @{ Authorization="Bearer $token" } }
    if ($null -ne $body) { $argsWeb.ContentType='application/json'; $argsWeb.Body=ConvertTo-Json -InputObject $body -Depth 12 -Compress }
    $data=$null
    try { $r=Invoke-WebRequest @argsWeb; $status=[int]$r.StatusCode; if ($r.Content) { $data=ConvertFrom-Json $r.Content } }
    catch { if ($null -eq $_.Exception.Response) { throw }; $status=[int]$_.Exception.Response.StatusCode; $detail=$_.ErrorDetails.Message; if ($status -ne $expected -and $detail) { Write-Warning $detail } }
    if ($status -ne $expected) { throw "$method $path : esperado $expected, recebido $status" }
    Write-Host "OK $method $path : $status" -ForegroundColor Green
    return $data
}
function Login($email,$password) { (Request 'POST' '/api/auth/login' $null @{email=$email;senha=$password} 200).accessToken }
$admin=Login 'admin@nutrilife.test' $senha
$nutri=Login 'nutri@nutrilife.test' $senha
$p1=$null; $n2=$null; $pl=$null
try {
    $pacBody=@{nome="Paciente teste $tag";email="p-$tag@nutrilife.test";senha=$pass;nascimento='2000-01-01';perfil='Administrador'}
    $null=Request 'POST' '/api/contas/cadastro' $null @{nome='Teste';email="bad-$tag@nutrilife.test";senha='fraca';nascimento='2000-01-01'} 400
    $null=Request 'POST' '/api/contas/cadastro' $null @{nome='Teste';email="bad-$tag@nutrilife.test";senha=$pass;nascimento='2999-01-01'} 400
    $p1=Request 'POST' '/api/contas/cadastro' $null $pacBody 201
    if ($p1.perfil -ne 'Paciente') { throw 'Cadastro publico permitiu outro perfil.' }
    if ($p1.ativo -ne $false) { throw 'Paciente novo deveria estar pendente.' }
    $null=Request 'POST' '/api/auth/login' $null @{email=$pacBody.email;senha=$pass} 403
    $null=Request 'POST' '/api/contas/cadastro' $null $pacBody 409
    $null=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $null @{ativo=$true} 401
    $null=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $nutri @{ativo=$true} 403
    $null=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $admin @{} 400
    $activated=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $admin @{ativo=$true} 200
    if ($activated.ativo -ne $true) { throw 'Ativacao nao persistiu.' }
    $pac=Login $pacBody.email $pass
    $null=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $pac @{ativo=$false} 403
    $null=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $admin @{ativo=$false} 200
    $null=Request 'GET' '/api/auth/me' $pac $null 401
    $null=Request 'POST' '/api/auth/login' $null @{email=$pacBody.email;senha=$pass} 403
    $null=Request 'PATCH' "/api/contas/$($p1.id)/ativacao" $admin @{ativo=$true} 200
    $pac=Login $pacBody.email $pass
    $null=Request 'GET' '/api/contas' $pac $null 403
    $null=Request 'POST' '/api/contas' $nutri @{nome='Nutri teste';email="negado-$tag@nutrilife.test";senha=$pass;perfil='Nutricionista';registroProfissional='FICTICIO'} 403
    $nBody=@{nome="Nutricionista teste $tag";email="n-$tag@nutrilife.test";senha=$pass;perfil='Nutricionista';registroProfissional='FICTICIO'}
    $n2=Request 'POST' '/api/contas' $admin $nBody 201
    if ($n2.ativo -ne $true) { throw 'Nutricionista criado pelo admin deveria estar ativo.' }
    $outro=Login $nBody.email $pass
    $null=Request 'GET' '/api/contas' $admin $null 200
    $foods=@(Request 'GET' '/api/alimentos' $null $null 200)
    $body=@{pacienteId=$p1.pessoaId;titulo="Teste $tag";inicio=(Get-Date -Format yyyy-MM-dd);refeicoes=@(@{nome='Teste';itens=@(@{alimentoId=$foods[0].id;gramas=100},@{alimentoId=$foods[1].id;gramas=50})})}
    $pl=Request 'POST' '/api/planos' $nutri $body 201
    $path="/api/planos/$($pl.id)"
    $null=Request 'PUT' $path $outro $body 404
    $null=Request 'DELETE' $path $outro $null 404
    $null=Request 'PUT' $path $pac $body 403
    $null=Request 'DELETE' $path $pac $null 403
    $body.titulo="Alterado $tag"; $body.refeicoes[0].itens[0].gramas=150
    $edited=Request 'PUT' $path $nutri $body 200
    if ($edited.titulo -ne $body.titulo -or $edited.refeicoes[0].itens[0].gramas -ne 150) { throw 'Edicao nao persistiu.' }
    $read=Request 'GET' $path $pac $null 200
    if ($read.titulo -ne $edited.titulo) { throw 'Paciente nao recuperou plano atualizado.' }
    $body.nutricionistaId=$n2.pessoaId
    $null=Request 'PUT' $path $admin $body 200
    $null=Request 'GET' $path $nutri $null 404
    $null=Request 'GET' $path $outro $null 200
    $null=Request 'DELETE' $path $admin $null 204
    $null=Request 'GET' $path $pac $null 404
    $pl=$null
    $nBody.nome="Nutri editado $tag"; $nBody.senha=$pass2
    $null=Request 'PUT' "/api/contas/$($n2.id)" $admin $nBody 200
    $null=Request 'GET' '/api/auth/me' $outro $null 401
    $outro=Login $nBody.email $pass2
    $null=Request 'DELETE' "/api/contas/$($n2.id)" $admin $null 204
    $null=Request 'GET' '/api/auth/me' $outro $null 401
    $n2=$null
    $null=Request 'DELETE' "/api/contas/$($p1.id)" $admin $null 204
    $null=Request 'GET' '/api/auth/me' $pac $null 401
    $p1=$null
    Write-Host 'Fluxos de cadastro, permissao, edicao e exclusao aprovados.' -ForegroundColor Green
} finally {
    if ($pl) { try { $null=Request 'DELETE' "/api/planos/$($pl.id)" $admin $null 204 } catch { Write-Warning 'Confira plano de teste remanescente.' } }
    foreach ($u in @($p1,$n2)) { if ($u) { try { $null=Request 'DELETE' "/api/contas/$($u.id)" $admin $null 204 } catch { Write-Warning 'Confira conta de teste remanescente.' } } }
    Remove-Variable senha,pass,pass2,cred,admin,nutri,pac,outro -ErrorAction SilentlyContinue
}
