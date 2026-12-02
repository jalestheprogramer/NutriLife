# NutriLife — guia independente do front-end

## Objetivo e ponto de partida
Pacote 09: base funcional assistida de interface Razor + JavaScript nativo + CSS, sem dependências novas. O backend já foi compilado e os 41 testes xUnit e o roteiro de integração HTTP foram aprovados no computador do responsável pelo backend, conforme seu relato. Este pacote não altera controllers, entidades, migrations, Program.cs ou arquivos da página inicial do colega. A nova página é `/Painel`. A integração real precisa ser testada no Windows com SQL Server.

## 1. Git: incorporar primeiro o backend
O responsável pelo backend deve registrar o pacote 08 e integrar `feature/backend-planos` à `develop` pelo Pull Request, com CI aprovado. O front-end deve começar somente depois desse merge.

No computador do front-end, se o clone já existir:

```powershell
cd C:\NutriLife
git status
git switch feature/frontend-layout
git fetch origin
git merge origin/develop
```

Antes de trocar de branch ou fazer merge, revise e registre suas mudanças locais em commits próprios, ou guarde-as em stash. Se a branch só existir remotamente, use `git switch --track origin/feature/frontend-layout`. Não execute merge ou extração se houver conflitos; resolva-os primeiro. Se ainda não existir clone: `git clone -b feature/frontend-layout https://github.com/jalestheprogramer/NutriLife.git C:\NutriLife` e faça o merge indicado. Confirme a autoria com `git config user.name` e `git config user.email`.

## 2. Instalar a atualização e executar
Baixe `09-Frontend-Completo.zip` para Downloads. Na raiz do projeto:

```powershell
Expand-Archive -Path "$HOME\Downloads\09-Frontend-Completo.zip" -DestinationPath "C:\NutriLife" -Force
dotnet --list-sdks
Get-Service -Name '*MSSQL*'
dotnet tool restore
dotnet restore
dotnet build
dotnet test
dotnet tool run dotnet-ef database update --project NutriLife.Data --startup-project NutriLife.Web
$cred = Get-Credential -UserName 'NutriLife' -Message 'Escolha uma senha ficticia forte'
$env:DemoSeed__Password = $cred.GetNetworkCredential().Password
Remove-Item Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
dotnet run --project NutriLife.Web
```

Use .NET SDK 10, SQL Server Express local (`.\SQLEXPRESS`, autenticação integrada). Caso a instância seja diferente, ajuste a variável de conexão antes da migration e mantenha-a para executar a aplicação. O seed usa uma senha com pelo menos 10 caracteres, maiúscula, minúscula, número e símbolo. Não redefine senhas de usuários existentes. Não grave senha em código. Não crie migrations novas; use as migrations do Git. Se um comando falhar, pare e examine o erro antes do próximo. Se o SQL Server não estiver instalado, instale o SQL Server Express e inicie o serviço antes da migration.

Abra http://localhost:5180/Painel. Swagger: http://localhost:5180/swagger. Contas: `nutri@nutrilife.test`, `paciente@nutrilife.test`, `admin@nutrilife.test`. Use a senha que você configurou localmente. Ao parar a aplicação, execute `Remove-Item Env:DemoSeed__Password -ErrorAction SilentlyContinue`.

## 3. Arquivos da interface
- `NutriLife.Web/Pages/Painel.cshtml`: página independente de login e painel.
- `NutriLife.Web/wwwroot/css/painel.css`: estilos, responsividade e acessibilidade básica.
- `NutriLife.Web/wwwroot/js/painel.js`: cliente da API, autenticação em memória, catálogo/CRUD, importação, planos, acompanhamento e gráfico.
- `docs/contrato-frontend.md` (já no backend): endpoints, campos e regras.

A interface usa URLs relativas e o token Bearer opaco em memória; recarregar a página requer novo login. O servidor decide as permissões e calcula os valores oficiais. A prévia no editor é apenas informativa. A edição e exclusão de planos e o cadastro de pacientes não foram implementados no backend, portanto não aparecem como operações falsas. Dados fictícios apenas.

## 4. Contribuições do responsável pelo front-end
A base foi gerada com assistência de IA; não atribua autoria integral a quem apenas extrair o ZIP. O colega deve revisar o código, adaptá-lo, testá-lo e registrar as próprias mudanças e a assistência usada de acordo com a disciplina. Sugestões concretas:
1. Integre o acesso ao painel na página inicial que você já criou (`Pages/Index.cshtml`): adicione `<a href="/Painel">Acessar NutriLife</a>` com estilo consistente; mantenha seu layout e não substitua a página sem necessidade.
2. Personalize a identidade visual em `painel.css` para combinar com a landing page. Revise contraste, foco, estados de erros e leitura em telas pequenas.
3. Aprimore a UX do editor de planos: por exemplo, adicionar busca de alimentos ou avisos de porções inválidas, sem mudar o contrato do backend.
4. Teste o fluxo real e registre evidências, corrigindo falhas que encontrar. Documente sua contribuição no README e na defesa.

## 5. Checklist de validação real
- [ ] Visitante abre catálogo sem login; sem botões de edição.
- [ ] Login inválido apresenta mensagem sem revelar detalhes internos; login válido mostra o perfil correto.
- [ ] Nutricionista cria, altera e exclui um alimento fictício que não esteja vinculado a plano.
- [ ] Consulta código `3017620422003` e confirma importação; exibe energia, proteína, origem e data. Se já existir, não reimporte; demonstre conflito 409. Código inválido ou serviço indisponível apresenta erro tratado. Guarde evidência da consulta real.
- [ ] Nutricionista cria um plano com dois alimentos, um deles importado; compare o cálculo usando os valores reais por 100 g. Exemplo controle: arroz 150 g (195 kcal) + frango 100 g (165 kcal) = 360 kcal.
- [ ] Em Planos, abre refeições e confere dados persistidos. No SSMS, consulte Planos, Refeicoes, ItensRefeicao. Anote ID criado.
- [ ] Sai e entra como paciente, recupera o mesmo plano e não vê botão de criação. Confirme autorização também no Swagger (403 e 401), não apenas botões ocultos.
- [ ] Nutricionista registra avaliação, duas medições fictícias em datas não futuras e meta de proteína; paciente lê os registros e gráfico.
- [ ] Admin consulta os planos e acompanhamento e pode gerenciar alimentos, sem criar planos.
- [ ] Em DevTools, simule 390 px e desktop 1280 px; navegue, preencha formulário e confira a tabela sem corte inacessível.
- [ ] `dotnet build`, `dotnet test`, `dotnet list package --vulnerable --include-transitive` e CI aprovados. Não inclua senhas, tokens ou dados reais em capturas.

A verificação de sintaxe JavaScript (`node --check`) foi realizada antes do empacotamento. O teste de navegador automatizado neste ambiente não pôde ser concluído; não há SDK .NET/SQL Server aqui. Portanto os testes reais acima são necessários.

## 6. Enviar ao GitHub
Revise `git status` e `git diff`. Registre somente mudanças efetivas e use mensagens correspondentes ao que realizou. Exemplo, após incorporar e adaptar a base:

```powershell
git add NutriLife.Web/Pages/Painel.cshtml NutriLife.Web/wwwroot/css/painel.css NutriLife.Web/wwwroot/js/painel.js docs/GUIA-FRONTEND.md
git commit -m "feat: integrar painel nutricional com a API"
```

Registre separadamente as mudanças reais na landing page, UX, testes e documentação quando realizadas. Depois: `git push -u origin feature/frontend-layout`. Abra PR para `develop`; faça a revisão com o parceiro e confira o CI. Não faça push forçado, não fabrique commits e não envie a senha. Para problemas, envie o erro (sem Authorization, senhas e tokens) junto da branch e hash atual (`git branch --show-current`, `git rev-parse --short HEAD`).
