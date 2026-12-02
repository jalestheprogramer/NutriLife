# Acompanhamento de pacientes (dados fictícios)

Todas as rotas exigem bearer token. Base: `/api/pacientes/{pacienteId}/acompanhamento`.

- GET: paciente titular, nutricionista com plano criado para esse paciente, administrador. Retorna `pacienteId`, `avaliacoes`, `medicoes` em ordem cronológica e `metas` com unidade.
- POST `/avaliacoes`: nutricionista vinculado por plano. Exemplo `{"observacoes":"Avaliação fictícia de acompanhamento"}`. Cria consulta e avaliação em uma gravação. Retorna 201.
- POST `/medicoes`: nutricionista vinculado. Exemplo `{"data":"2026-12-01","pesoKg":72.5,"alturaCm":175}`. Retorna 201.
- POST `/metas`: nutricionista vinculado. Exemplo `{"nutrienteId":1,"valorDiario":80}` (proteína em g no seed). Retorna 201 para nova meta ou 200 ao atualizar a existente. A meta é apenas dado fictício, não prescrição automática. A atualização não é proteção de unicidade concorrente.

Nutricionista precisa criar um plano antes de acompanhar o paciente. Medições e metas são compartilhadas entre nutricionistas vinculados; avaliações são visíveis ao autor, paciente e administrador. Paciente e administrador não escrevem nestas rotas. Sem token: 401; papel sem permissão de escrita: 403; paciente inexistente ou sem vínculo: 404; entrada inválida: 400. O sistema não cria novos usuários nesta etapa.

Nenhuma migration nova. O front-end pode usar o ID de paciente da resposta de GET `/api/auth/me` (confira o contrato) ou dos planos recuperados.
