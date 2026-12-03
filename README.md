# NutriLife

Aplicação acadêmica de planejamento nutricional, Tópicos em Programação III, UNITINS. Exclusivamente dados fictícios; não é um sistema clínico para uso real.

## Funcionalidades

- Nutricionista: catálogo, importação externa, busca paginada de pacientes, criação de planos e acompanhamento.
- Paciente: consulta dos próprios planos, avaliações, metas e evolução corporal.
- Administrador: catálogo, pacientes e consulta de planos e acompanhamento.
- Visitante: consulta pública do catálogo.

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

- Página inicial: http://localhost:5180
- Painel: http://localhost:5180/Painel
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

## Teste de aceite e dados fictícios

1. Entrar como nutricionista e consultar/importar um produto da Open Food Facts pelo código de barras.
2. Abrir Novo plano, pesquisar o paciente, escolher dois alimentos, informar as porções e salvar.
3. Conferir os totais retornados pela API: 150 g de arroz (130 kcal/100 g) e 100 g de frango (165 kcal/100 g) totalizam 360 kcal. Se usar o produto externo, recalcular com o valor real. Proteína desconhecida é representada por null.
4. Comprovar persistência usando [consulta SQL somente leitura](docs/entrega/05-consulta-aceite.sql).
5. Sair, entrar como paciente e visualizar o mesmo plano. Demonstrar falha tratada, rota pública, rota protegida com/sem token e interface em duas larguras.

### Exemplos HTTP

```powershell
$base = 'http://localhost:5180'
Invoke-RestMethod -Uri "$base/api/alimentos"
$cred = Get-Credential -UserName 'nutri@nutrilife.test' -Message 'Senha local de demonstracao'
$login = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" -ContentType 'application/json' -Body (@{email=$cred.UserName;senha=$cred.GetNetworkCredential().Password} | ConvertTo-Json)
$headers = @{Authorization="Bearer $($login.accessToken)"}
Invoke-RestMethod -Uri "$base/api/pacientes/pesquisa?pagina=1&tamanho=25" -Headers $headers
Invoke-RestMethod -Uri "$base/api/planos" -Headers $headers
Remove-Variable login,headers,cred
```

### Importação em lote (opcional)

Com o servidor local executando, revise `dados/alimentos-openfoodfacts.csv` e rode:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Importar-Alimentos.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Importar-Alimentos.ps1 -ConfirmarImportacao
```

A primeira execução apenas lista os códigos. A segunda autentica e chama a API NutriLife para cada código, sem inserir diretamente no SQL. A origem e a data são mantidas; duplicados, dados incompletos e unidades incompatíveis são tratados. A tabela inclui 16 códigos candidatos (4 originais e 12 adicionais, com fontes de identificação). O código de barras não comprova disponibilidade ou qualidade nutricional na Open Food Facts; confirme os rótulos. Valores por 100 g de produtos secos não correspondem necessariamente aos alimentos cozidos. O relatório CSV é gravado na pasta temporária. A Open Food Facts fornece dados comunitários sob ODbL; consulte [termos e licenças](https://world.openfoodfacts.org/terms-of-use) antes de redistribuir dados. Não utilize dados pessoais reais.

Para o ensaio com proteína total numérica, use dois alimentos com proteína conhecida (por exemplo, dois importados validados), ou um importado e um cadastro manual com dados de rótulo conferidos. Arroz e frango do seed não têm proteína cadastrada.

## Evidências e documentos de entrega

- [Escopo](docs/entrega/01-escopo.md), [diagramas e banco](docs/entrega/02-diagramas.md), [casos de uso](docs/entrega/07-casos-de-uso.svg).
- [Roteiro da apresentação](docs/entrega/03-roteiro-apresentacao.md) e [validação final](docs/entrega/04-validacao-final.md).
- `dotnet test`: 41 testes aprovados em 03/12/2026 também após o pacote 12. Repetir após alterações.
- `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Verificar-Entrega.ps1` para a auditoria local.
- CI em `.github/workflows`; confirmar execução na revisão final. A entrega informa separadamente o hash do commit avaliado (`git rev-parse HEAD`), sem tentativa de autorreferência no README.

## Autoria e entrega

| Integrante / perfil Git | Contribuições efetivas | Commits ou PRs |
|---|---|---|
| JalesJunior (nome completo a confirmar) / [jalestheprogramer](https://github.com/jalestheprogramer) | Backend, banco, integração da API, testes e revisão, conforme participação efetiva | `cc347d8`, `a72f39c`, `fec3f81`, `0aa4a57`, `8bc396a`, `c93bdc4`, `e9bc3db`, `bbdc3bc` |
| Luiz Eduardo Woicik / [luizeduardowoicik](https://github.com/luizeduardowoicik) | Interface inicial, integração do painel e testes, conforme participação efetiva | `2e3f2ad`, `ee924cd`, PR #7 |

O desenvolvimento utilizou assistência de IA na elaboração de código, testes e documentação; os integrantes devem confirmar suas contribuições reais e explicar as alterações que revisaram, adaptaram e validaram. Os hashes foram observados no histórico local e devem ser conferidos na versão final. Antes da entrega, completar escopo, diagramas, apresentação, acesso do professor e hash final (`git rev-parse HEAD`). Validar CI e fluxo completo pela interface em desktop e celular. Não declarar esses itens concluídos antes da verificação.
