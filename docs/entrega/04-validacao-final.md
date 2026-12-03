# Validação final — 04/12/2026

## Ordem recomendada
1. Atualizar `develop` e desligar instâncias do NutriLife/depurador. Conferir Git limpo antes de extrair o ZIP 11.
2. Executar `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Verificar-Entrega.ps1` na raiz. Guardar o resultado TRX (pasta temporária exibida no final). Confirmar manualmente que a auditoria NuGet não encontrou vulnerabilidades.
3. Confirmar a instância SQL Server Express. Restaurar ferramentas e aplicar as migrations já versionadas (não gerar novas). Remover a variável de conexão de testes antes de iniciar a demonstração.
4. Executar a bateria HTTP existente num banco de integração separado conforme `docs/aceite-integracao.md`. A opção `-ConsultaExterna` comprova a consulta real e o uso do produto importado; se o fornecedor falhar, registrar a falha e repetir somente a bateria sem consulta externa. Não interpretar o teste simulado como integração real.
5. Executar o roteiro visual abaixo no banco de demonstração, sem gravar dados reais. Guardar capturas sem tokens, senhas, e-mails privados ou cabeçalhos Authorization.
6. Completar README, escopo, autoria e acesso do professor; revisar e integrar o ZIP 11. Confirmar CI verde no commit final da main e reexecutar a verificação com `-ExigirGitLimpo`.

## Aceite pela interface — execução manual indispensável

| Passo | Ação | Resultado esperado | Evidência a coletar |
|---|---|---|---|
| 1 | Abrir `/Painel`, consultar catálogo público | Lista de alimentos, sem login | Captura do catálogo |
| 2 | Login nutricionista; consultar código 3017620422003 | Nome, energia kcal/100 g, proteína g/100 g, origem e data; 200 se disponível | Captura da prévia, sem token |
| 3 | Confirmar importação (se ainda não houver) | Produto aparece no catálogo; se já existe, usar registro importado existente | Catálogo com origem |
| 4 | Criar plano com título único `Aceite final AAAA-MM-DD HHmm`, paciente fictício, refeição e dois alimentos distintos | Ex.: arroz 150 g + produto externo 20 g; 201 e ID do plano na mensagem | Tela de confirmação com ID e totais |
| 5 | Conferir energia de cada alimento | valor por 100 g × porção / 100; somar sem arredondar intermediários | Comparação numérica |
| 6 | Executar `05-consulta-aceite.sql` no SSMS com o ID | Duas linhas de itens e total calculado, origem/data do produto | Captura do resultado |
| 7 | Sair e entrar como paciente titular | Abrir Planos alimentares, Ver refeições, recuperar mesmo título, itens, porções e total | Captura da visão do paciente |
| 8 | Nutricionista: avaliação, duas medições fictícias e meta; paciente: consultar | Dados recuperados; gráfico após duas medições | Capturas |
| 9 | Swagger: GET /api/alimentos sem token; GET /api/planos sem token e com token; POST /api/planos como paciente | 200 / 401 / 200 / 403 | Registrar somente método, rota e status |
| 10 | Nutricionista: POST /api/planos com porção zero; consulta externa com código 123 | 400; mensagem de erro tratada | Captura sem cabeçalho Authorization |
| 11 | Interface em desktop e celular (F12, Ctrl+Shift+M no Chromium) | Formulários e navegação legíveis, tabela rolável, sem corte crítico | 1366×768 e 390×844 ou equivalentes |
| 12 | Consultar produto externo durante a apresentação | Mostrar sucesso ou falha tratada; se falhar, apresentar evidência anterior real e usar registro já importado | Evidência datada |

## Controle de entrega (preencher somente após confirmar)
- [ ] Nome completo e perfil Git de cada integrante registrados no README e no escopo.
- [ ] Contribuições efetivas e hashes/PRs de ambos, inclusive revisão, testes e assistência de IA conforme regras da disciplina.
- [ ] Convite do professor aceito ou acesso confirmado (jhoseju@gmail.com).
- [ ] Diagrama de casos de uso e DER revisados; apresentação com nomes preenchidos.
- [ ] Build, mínimo 41 testes, auditoria NuGet e CI da main conferidos.
- [ ] Clone/instalação e seed repetido sem duplicação no computador usado na apresentação.
- [ ] Teste de aceite completo, cálculo e SQL, consulta externa real e falha tratada, responsividade.
- [ ] Hash completo de entrega obtido depois do último merge (`git rev-parse origin/main`). Enviar esse hash separadamente ao professor, não gravar o hash no próprio commit que ele identifica.

## Registro de evidências
| Evidência | Data/commit | Resultado observado / arquivo |
|---|---|---|
| Build + TRX | preencher | preencher |
| CI (link da execução) | preencher | preencher |
| Consulta externa real (código, data, base) | preencher | preencher |
| Plano pela interface (ID) e SQL | preencher | preencher |
| Paciente, autorizações e erro tratado | preencher | preencher |
| Desktop e celular | preencher | preencher |
| Acesso e autoria | preencher | preencher |

Não confundir presença de arquivos com teste aprovado. Os 41 testes foram comprovados anteriormente, mas devem ser repetidos na versão de entrega.
