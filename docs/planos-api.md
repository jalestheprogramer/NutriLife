# NutriLife — planos alimentares

## Rotas
- GET `/api/pacientes` — catálogo mínimo de pacientes fictícios; nutricionista ou administrador.
- POST `/api/planos` — somente nutricionista. Cria plano, refeições e porções em uma única gravação. 201 com Location e plano.
- GET `/api/planos` — nutricionista vê seus planos; paciente vê somente os próprios; administrador lê todos.
- GET `/api/planos/{id}` — mesma regra; 404 para plano inexistente ou fora do escopo. Sem token: 401; perfil não autorizado: 403.

Autenticação: `POST /api/auth/login` com `email` e `senha`; enviar `Authorization: Bearer <accessToken>`. Nunca enviar tokens ao Git.

Exemplo (substituir o ID do paciente e o ID do produto importado pelos valores reais dos GETs):
```json
{"pacienteId":3,"titulo":"Plano demonstrativo","inicio":"2026-12-02","refeicoes":[{"nome":"Lanche","itens":[{"alimentoId":1,"gramas":150},{"alimentoId":3,"gramas":20}]}]}
```
Use `GET /api/alimentos` para selecionar um alimento importado da Open Food Facts e confirmar os valores por 100 g. `GET /api/pacientes` fornece IDs reais. Para o exemplo, energia esperada = 195 + energia do alimento importado por 100 g × 0,2. O total não é aceito do cliente; é recalculado a partir dos itens persistidos. O retorno inclui `id`, `pacienteId`, `paciente`, `nutricionistaId`, `nutricionista`, `titulo`, `inicio`, `energiaKcal`, `proteinaG`, `refeicoes` (cada uma com os próprios totais e `itens`). Cada item inclui alimento, gramas, totais, origem e data de importação. `proteinaG: null` significa que pelo menos um alimento não tem valor de proteína informado; não significa zero. Os alimentos de seed têm somente energia. Para demonstrar proteínas completas, cadastrar previamente proteína verificada em um alimento local, ou utilizar dois alimentos com proteína conhecida. Valores não arredondados no backend; interface pode formatar para duas casas decimais.

Validações: 1–20 refeições, 1–50 itens por refeição, porção 0,01–10000 g com até 4 casas decimais, paciente e alimentos existentes, título e nomes obrigatórios. A API não permite indicar um nutricionista diferente no corpo. Plano criado é imediatamente visível ao paciente; neste MVP não há edição ou exclusão do plano. Os alimentos usados em planos são protegidos contra alteração/exclusão pelo CRUD (checagem de edição não transacional, limitação de concorrência já documentada). Dados exclusivamente fictícios.

## Demonstração
1. Login nutricionista; listar pacientes e alimentos; consultar/importar um produto externo, se ainda não houver um cadastrado.
2. Criar plano com dois alimentos, um importado, verificando total proporcional e origem. Repetir com porção zero (400).
3. Login paciente; listar planos e recuperar o ID criado (200); tentar criar plano (403).
4. Consultar no SQL Server `SELECT * FROM Planos; SELECT * FROM Refeicoes; SELECT * FROM ItensRefeicao;` e repetir GET após reiniciar.
5. Sem token, GET planos deve retornar 401. Validar também acesso a plano de outro paciente com uma segunda conta fictícia quando disponível.
6. A interface deverá implementar este fluxo para atender integralmente ao aceite.

Sem mudanças de schema. `dotnet test` inclui oito novos casos unitários de cálculo. Não substituem testes HTTP/SQL reais. Não há paginação neste MVP acadêmico.
