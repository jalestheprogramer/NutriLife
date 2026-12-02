# Testes de integração e aceite

`dotnet test` executa a suíte xUnit já existente (41 casos confirmados pelo desenvolvedor). O script `scripts/Testar-Integracao.ps1` complementa esses testes com HTTP real e persistência em SQL Server. Não é executado pelo GitHub Actions nem pelo xUnit; o CI existente roda build/test. O roteiro não usa mocks no backend. Usar banco fictício separado e porta 5181; o script cria planos, avaliações, medições e metas, sem apagá-los. Não rodar contra dados reais.

## Terminal 1, na raiz

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=.\SQLEXPRESS;Database=NutriLifeIntegrationDb;Trusted_Connection=True;TrustServerCertificate=True;'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef database update --project NutriLife.Data --startup-project NutriLife.Web
$cred = Get-Credential -UserName 'NutriLife' -Message 'Senha ficticia do banco de integracao'
$env:DemoSeed__Password = $cred.GetNetworkCredential().Password
dotnet run --project NutriLife.Web --no-launch-profile --urls http://localhost:5181
```

Use uma senha forte, igual nas três contas seed. Se já houver banco de integração, informe a senha original. O seed não altera senhas existentes. Verificar que a porta 5181 está ativa antes de testar.

## Terminal 2, na raiz

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Testar-Integracao.ps1 -ConfirmarBancoDeTeste
```

Para testar consulta externa real adicional, adicionar `-ConsultaExterna`. Se a API externa estiver indisponível, apresentar falha tratada e evidência anterior legítima da consulta. O script básico não faz chamada externa válida; apenas testa código inválido. A versão opcional pode falhar por indisponibilidade, limite ou alteração do produto. As chamadas e asserções param na primeira falha; não compartilhar token ou senha em logs.

Após encerrar o servidor, remova as variáveis do terminal 1:

```powershell
Remove-Item Env:ConnectionStrings__DefaultConnection,Env:DemoSeed__Password,Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
```

## Aceite da apresentação (banco de demonstração)

1. Executar versão identificada pelo hash Git. Entrar como nutricionista pela interface.
2. Consultar produto pelo código de barras; apresentar fonte, unidade e data. Importar se ainda não cadastrado. Demonstrar erro 400 com código inválido.
3. Criar plano pela interface com dois alimentos (um importado), porções positivas. Calcular manualmente a energia esperada: soma de energia por 100g × gramas / 100; comparar retorno. Mostrar que porção zero é rejeitada.
4. Consultar no SQL Server `SELECT * FROM Planos; SELECT * FROM Refeicoes; SELECT * FROM ItensRefeicao;` e identificar o ID criado. Reiniciar e recuperar plano se desejado.
5. Entrar como paciente; visualizar o mesmo plano. Mostrar 403 para tentativa de criar e 401 sem token. Mostrar rota pública de alimentos.
6. Registrar avaliação, medições e meta fictícias e exibir na área do paciente. Mostrar interface em duas larguras.
7. Cada integrante explica contribuições próprias e os commits/PRs correspondentes. Confirmar documentação e acesso do professor. Script não substitui demonstração pela interface ou inspeção do SQL Server.

Limitações do MVP: sem edição de planos, sem paginação, sem cadastro de novas contas pela API, checagens de atualização de alimentos/metas não garantem proteção de concorrência em todos os cenários. Não usar com dados clínicos reais.
