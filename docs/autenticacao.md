# Autenticação de demonstração

A atualização 04 utiliza ASP.NET Core Identity com tokens bearer opacos do próprio Identity (não JWT). A API é consumida pelo front-end com `Authorization: Bearer <accessToken>`. O token de acesso expira em uma hora. Não há endpoint de refresh nesta etapa; faça login novamente. Não armazene tokens ou senhas no Git. Em produção, use HTTPS. A saída do cliente consiste em descartar seu token; não é revogação no servidor.

## Instalação

Na raiz da solução, depois de extrair o ZIP:

```powershell
dotnet add .\NutriLife.Data\NutriLife.Data.csproj package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 10.0.0
dotnet build
dotnet test
dotnet tool run dotnet-ef migrations add AddIdentity --project NutriLife.Data --startup-project NutriLife.Web --output-dir Migrations
dotnet tool run dotnet-ef database update --project NutriLife.Data --startup-project NutriLife.Web
```

Não recrie InitialDomain. O ZIP não substitui csproj nem migrations existentes.

## Seed local (somente Development)

```powershell
$cred = Get-Credential -UserName "NutriLife" -Message "Escolha uma senha fictícia forte para a demonstração"
$env:DemoSeed__Password = $cred.GetNetworkCredential().Password
dotnet run --project NutriLife.Web
```

Use uma senha de pelo menos 10 caracteres com maiúscula, minúscula, número e símbolo. O seed cria três contas fictícias com essa senha inicial e vincula cada uma ao seu perfil. Reexecutar não duplica nem redefine as senhas. O login por e-mail é case-insensitive via Identity. Não utilize contas reais. Após encerrar a aplicação, remova a variável: `Remove-Item Env:DemoSeed__Password`.

| E-mail | Perfil |
|---|---|
| admin@nutrilife.test | Administrador |
| nutri@nutrilife.test | Nutricionista |
| paciente@nutrilife.test | Paciente |

## Swagger

Acesse http://localhost:5180/swagger. POST /api/auth/login recebe `email` e `senha`. Copie o `accessToken` e cole em Authorize, sem o prefixo Bearer. GET /api/auth/me retorna o perfil. GET /api/auth/verificar-nutricionista retorna 200 para nutricionista, 401 sem token e 403 para paciente. Esta última rota é apenas diagnóstica e não conta para as operações de negócio do enunciado.

## Pendências

Interface de login e consumo da API serão implementados pelo front-end. Ainda faltam operações públicas e protegidas de negócio, testes de integração, fluxo de aceite e integração externa. Os seis testes unitários anteriores devem continuar passando; a compilação e as migrations desta atualização precisam ser verificadas localmente.
