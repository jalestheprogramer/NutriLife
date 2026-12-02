# NutriLife

Aplicação acadêmica de planejamento nutricional, Tópicos em Programação III, UNITINS. Exclusivamente dados fictícios; não é um sistema clínico para uso real.

## Arquitetura e execução

- .NET SDK 10 (global.json: 10.0.100, rollForward latestFeature), ASP.NET Core, Razor Pages e API REST.
- Domain: entidades e regras de cálculo. Data: EF Core, SQL Server e Identity. Web: controllers, integração HTTP e interface. Tests: xUnit.
- SQL Server Express local, instância `.\SQLEXPRESS`, autenticação integrada. Banco `NutriLifeDb`. Ajuste a string via `ConnectionStrings__DefaultConnection` se a instância for diferente. Nunca versione credenciais.

Na raiz do clone atualizado (branch integrada):

```powershell
dotnet --list-sdks
dotnet tool restore
dotnet restore
dotnet build
dotnet test
dotnet tool run dotnet-ef database update --project NutriLife.Data --startup-project NutriLife.Web
$cred = Get-Credential -UserName 'NutriLife' -Message 'Defina uma senha ficticia forte'
$env:DemoSeed__Password = $cred.GetNetworkCredential().Password
dotnet run --project NutriLife.Web
```

Não crie novas migrations ao clonar. As existentes devem estar versionadas. O seed somente roda em Development quando a variável de senha está preenchida; repetir não redefine senhas existentes. Use pelo menos 10 caracteres, maiúscula, minúscula, número e símbolo. Contas fictícias: `admin@nutrilife.test`, `nutri@nutrilife.test`, `paciente@nutrilife.test`. Após encerrar, `Remove-Item Env:DemoSeed__Password`.

- Interface: http://localhost:5180
- Swagger: http://localhost:5180/swagger
- Público: `GET /api/alimentos`.
- Autenticado: `GET /api/planos`, com cabeçalho `Authorization: Bearer <accessToken>`.
- Login: `POST /api/auth/login`, JSON `{"email":"nutri@nutrilife.test","senha":"<senha local>"}`.

## Documentação

- [Contrato consolidado da API e integração do front-end](docs/contrato-frontend.md)
- [Testes HTTP e roteiro de aceite](docs/aceite-integracao.md)
- [Banco de dados](docs/banco.md)
- [Planos](docs/planos-api.md) e [acompanhamento](docs/acompanhamento-api.md)
- [Open Food Facts API v2](https://openfoodfacts.github.io/documentation/docs/Product-Opener/v2/products/get-product-by-code/): consultar por código de barras, armazenar energia e proteína por 100 g, origem e data; exibir fonte. A v2 é usada por compatibilidade; v3 é recomendada para novas integrações. Dados comunitários: conferir rótulo.

## Autoria e entrega (preencher pela dupla)

| Integrante / perfil Git | Contribuições efetivas | Commits ou PRs |
|---|---|---|
| A preencher | Backend, conforme trabalho efetivamente realizado | A preencher |
| A preencher | Front-end, conforme trabalho efetivamente realizado | A preencher |

Registrar assistência de IA e coautoria de acordo com as regras da disciplina. Antes da entrega, completar escopo, diagramas, apresentação, acesso do professor e hash final (`git rev-parse HEAD`). Validar CI e fluxo completo pela interface em desktop e celular. Não declarar esses itens concluídos antes da verificação.
