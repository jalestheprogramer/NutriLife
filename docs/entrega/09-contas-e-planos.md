# Extensão de contas e planos

## Permissões

| Operação | Visitante | Paciente | Nutricionista | Administrador |
|---|---|---|---|---|
| Cadastro público de paciente | Sim | — | — | Sim |
| Criar contas de qualquer perfil, editar e excluir contas | Não | Não | Não | Sim |
| Consultar planos | Não | Próprios | Próprios como profissional | Todos |
| Criar, editar e excluir planos | Não | Não | Próprios como profissional | Todos |
| Gerenciar alimentos | Não | Não | Sim | Sim |
| Consultar acompanhamento | Não | Próprio | Pacientes vinculados | Todos |
| Registrar acompanhamento | Não | Não | Pacientes vinculados | Todos |
| Editar e excluir registros de acompanhamento | Não | Não | Não | Sim |

A criação de nutricionista ou administrador é restrita ao administrador. O cadastro público nunca aceita um perfil privilegiado. A conta não pode mudar de perfil após criada, pois o tipo de Pessoa é parte do modelo TPH. O administrador pode alterar nome, e-mail, dados do perfil e senha. A exclusão remove a credencial Identity e conserva a Pessoa para não quebrar referências históricas. O e-mail histórico fica reservado; não há recuperação de conta excluída nesta versão. Não se permite excluir a própria conta. Tokens de contas removidas ou editadas são invalidados por conferência do security stamp. O seed não recria contas a cada inicialização. Em uma base acadêmica vazia, continua criando os três usuários iniciais quando configurado.

O administrador escolhe o nutricionista responsável ao criar um plano ou avaliação. A edição de plano substitui refeições e itens em uma transação, mantendo o identificador do plano e recalculando os valores. A exclusão remove os itens, refeições e plano, mas não os alimentos nem os registros de acompanhamento. Se o último plano do nutricionista com o paciente for removido, o vínculo de acompanhamento desse profissional deixa de existir conforme a regra anterior.

## Rotas

- `POST /api/contas/cadastro` (público; somente Paciente): nome, email, senha, nascimento.
- `GET /api/contas?termo=&pagina=1&tamanho=25` (administrador).
- `GET /api/contas/nutricionistas` (administrador; seleciona responsável).
- `POST /api/contas` (administrador; acrescentar perfil e dados específicos, registroProfissional para nutricionista e setor opcional para administrador).
- `PUT /api/contas/{id}` (administrador; id do Identity; senha opcional, perfil imutável).
- `DELETE /api/contas/{id}` (administrador; 204, não remove a Pessoa).
- `PUT /api/planos/{id}` (nutricionista proprietário ou administrador; mesmo corpo do POST).
- `DELETE /api/planos/{id}` (nutricionista proprietário ou administrador).
- `POST /api/planos` (administrador também pode criar, com nutricionistaId).
- `POST /api/pacientes/{pacienteId}/acompanhamento/{avaliacoes|medicoes|metas}` (administrador também pode registrar; para avaliação, informar nutricionistaId).
- `PUT` e `DELETE /api/pacientes/{pacienteId}/acompanhamento/{avaliacoes|medicoes|metas}/{id}` (administrador).

## Validação

Nenhuma migration nova. Execute build e xUnit; depois execute os testes HTTP anteriores e `scripts/Testar-ContasPlanos.ps1 -ConfirmarBancoDeTeste` com o servidor apontando para NutriLifeIntegrationDb na porta 5181. O script cria contas fictícias e um plano descartável; as Pessoas históricas podem permanecer. Não execute em dados reais. Valide manualmente os formulários, as permissões e a persistência SQL. Não considere o novo pacote aprovado antes desses testes.

Limitações acadêmicas: não inclui confirmação de e-mail, recuperação de senha, auditoria de alterações, consentimento ou gestão de todas as entidades internas. Não utilizar dados reais. O cadastro público e a busca de pacientes requereriam proteções adicionais antes de produção.

## Ativação manual após pagamento

- Novas contas de pacientes começam pendentes (`Ativo=false`), inclusive quando cadastradas pelo administrador. Contas antigas e novas contas administrativas/profissionais permanecem ativas.
- O administrador verifica o pagamento fora do sistema e usa **Usuários → Ativar**. Não existe gateway nem verificação automática de pagamento.
- Login com credenciais corretas de paciente pendente retorna 403. Suspender revoga tokens anteriores e bloqueia novos logins; reativar exige novo login.
- `PATCH /api/contas/{id}/ativacao`, com `{"ativo":true}` ou `{"ativo":false}`, exige perfil Administrador e só altera pacientes.
- Antes de executar a aplicação, aplique a migration `AddAtivacaoConta`. Ela preserva as contas existentes como ativas. Não reverta a migration enquanto estiver executando a nova versão.
- Execute `Testar-ContasPlanos.ps1` somente com o banco de integração na porta 5181. O script verifica rejeição de senha e nascimento inválidos, duplicidade, ativação, suspensão, permissões e CRUD de planos.
