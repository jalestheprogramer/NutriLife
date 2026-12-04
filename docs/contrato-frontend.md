# Contrato consolidado para o front-end

Base local `http://localhost:5180`; em Razor use caminhos relativos `/api/...` (mesma origem, sem CORS adicional). JSON camelCase. Usar dados fictícios. Senha e token não devem aparecer no console, código fonte ou Git. Tokens opacos (não JWT), validade 1 hora; manter em memória se possível, refazer login ao receber 401. Não há endpoint de refresh implementado. Sair = descartar token no cliente. HTTP local apenas, HTTPS para qualquer implantação real.

## Autenticação e papéis

| Método / caminho | Corpo / resposta | Permissão |
|---|---|---|
| POST /api/auth/login | `{email,senha}` → `{tokenType,accessToken,expiresIn,refreshToken}` | Público |
| GET /api/auth/me | `{id,nome,email,perfis}` | Autenticado |
| GET /api/auth/verificar-nutricionista | `{autorizado:true}` | Nutricionista |

`id` de `/me` é o ID da pessoa. Papéis: `Nutricionista`, `Paciente`, `Administrador`. Controle real de acesso no servidor. Ocultar botões não substitui autorização.

## Alimentos

| Método / caminho | Acesso |
|---|---|
| GET /api/alimentos | Público |
| GET /api/alimentos/{id} | Público |
| GET /api/alimentos/categorias | Público |
| POST /api/alimentos | Nutricionista/Admin |
| PUT /api/alimentos/{id} | Nutricionista/Admin |
| DELETE /api/alimentos/{id} | Nutricionista/Admin |
| GET /api/alimentos/openfoodfacts/{codigo} | Nutricionista/Admin |
| POST /api/alimentos/importar/{codigo} | Nutricionista/Admin |

POST/PUT: `{"nome":"Alimento fictício","energiaKcalPor100g":120,"proteinaGPor100g":5,"categoriaAlimentoId":1,"codigoBarras":null}`. Energia obrigatória (0–1000); proteína opcional (0–100), null = desconhecido. Categoria e código opcionais. Resposta de alimento: `id,nome,energiaKcalPor100g,proteinaGPor100g,categoriaAlimentoId,codigoBarras,origem,importadoEmUtc`. Categorias retornam `id,nome`. Importação sem body. Prévia externa: `codigoBarras,nome,energiaKcalPor100g,proteinaGPor100g,unidadeEnergia,unidadeProteina,baseNutricional,origem,consultadoEmUtc`. Exibir atribuição Open Food Facts, data e unidade; nunca interpretar null como 0. Consulta explícita (não por tecla), timeout e limite local. Unidade de embalagem em massa deve ser confirmada (g/kg ou quantidade textual compatível) e base nutricional 100g; não convertemos ml para g.

## Planos

- GET `/api/pacientes`: nutricionista/admin; array `{id,nome}` (compatibilidade).
- GET `/api/pacientes/pesquisa?termo=nome&pagina=1&tamanho=25&somenteComPlano=false`: nutricionista/admin; retorna `{pagina,tamanho,temMais,itens:[{id,nome}]}`. Nome parcial ou ID, páginas de até 50. Para acompanhamento, `somenteComPlano=true` limita o nutricionista aos pacientes com planos próprios. A autorização das operações continua independente da pesquisa.
- POST `/api/planos`: nutricionista, 201. Corpo exemplo (IDs ilustrativos, obter da API):

```json
{"pacienteId":3,"titulo":"Plano de demonstração","inicio":"2026-12-02","refeicoes":[{"nome":"Lanche","itens":[{"alimentoId":1,"gramas":150},{"alimentoId":3,"gramas":20}]}]}
```

- GET `/api/planos` e GET `/api/planos/{id}`: paciente titular, nutricionista autor ou administrador. Retorno: `id,pacienteId,paciente,nutricionistaId,nutricionista,titulo,inicio,energiaKcal,proteinaG,refeicoes`. Refeição: `id,nome,energiaKcal,proteinaG,itens`. Item: `id,alimentoId,nome,gramas,energiaKcal,proteinaG,origem,importadoEmUtc`.
- Plano: 1–20 refeições, 1–50 itens por refeição, gramas 0,01–10000 com até 4 casas decimais. Use números JSON, não strings formatadas com vírgulas. O servidor calcula totais; exibir os valores da resposta. Não há edição/exclusão de plano no MVP. Proteína total null se algum valor for desconhecido.

## Acompanhamento

Base `/api/pacientes/{pacienteId}/acompanhamento`. Nutricionista deve ter criado plano para esse paciente. Paciente só lê os próprios dados, admin lê todos.

| Método e sufixo | Corpo | Acesso |
|---|---|---|
| GET base | — | Titular/nutricionista vinculado/admin |
| POST /avaliacoes | `{observacoes:"Texto fictício"}` | Nutricionista vinculado |
| POST /medicoes | `{data:"2026-12-01",pesoKg:75.5,alturaCm:175}` | Nutricionista vinculado |
| POST /metas | `{nutrienteId:1,valorDiario:80}` | Nutricionista vinculado |

GET retorna `pacienteId,avaliacoes,medicoes,metas`. Avaliação: `id,consultaId,dataUtc,nutricionistaId,observacoes`; medição: `id,data,pesoKg,alturaCm`; meta: `id,nutrienteId,nutriente,unidade,valorDiario`. Nutriente 1 = proteína em g (seed). Meta retorna 201 ou 200 em atualização. Não há cadastro de novos pacientes pelo front nesta versão; perfis de demonstração são criados por seed.

## Integração JS

```js
let token = null;
async function api(path, method = 'GET', body) {
  const headers = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const r = await fetch(path, {method, headers, body: body === undefined ? undefined : JSON.stringify(body)});
  const content = r.status === 204 ? null : await r.json().catch(() => null);
  if (!r.ok) {
    if (r.status === 401) token = null;
    throw new Error(content?.mensagem || content?.title || `HTTP ${r.status}`);
  }
  return content;
}
// Dentro do evento de submit do formulário:
// token = (await api('/api/auth/login','POST',{email,senha})).accessToken;
// const perfil = await api('/api/auth/me');
```

Usar `textContent` ao renderizar texto recebido, não interpolar dados de usuários em HTML. Mostrar estados carregando, vazio, sucesso, falha. 400 validação; 401 autenticação; 403 permissão; 404 ausente/fora do escopo; 409 conflito; 422 dado externo incompleto; 429 limite; 502/503 falha externa. Mensagens de validação podem vir em `errors` (ProblemDetails).

## Entrega mínima da interface

Login; painel conforme perfil; catálogo com CRUD e consulta/importação explícita; editor de plano selecionando paciente, refeições e dois alimentos com porções; mostrar total e origem; área do paciente com plano e acompanhamento; admin com consultas e catálogo. Responsividade em celular e desktop. A implementação das telas e testes de interface continua sendo contribuição do responsável pelo front-end.
