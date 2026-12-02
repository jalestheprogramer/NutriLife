# Roteiro de apresentação e entrega

Sugestão de divisão, a adaptar à duração definida pelo professor. Não alegar contribuição que não foi realizada.

| Ordem | Tema | Evidência |
|---|---|---|
| 1 | Problema, cenário e atores | Objetivo, escopo, perfis fictícios |
| 2 | Arquitetura | 4 csproj; Domain, Data, Web, Tests |
| 3 | Modelagem | 16 entidades concretas; TPH, 1:1, 1:N e N:N |
| 4 | Integração real | Buscar/importar produto, explicar origem, unidades e tratamento de falhas |
| 5 | Fluxo obrigatório | Criar plano com dois alimentos pela interface, explicar cálculo, recuperar no SQL Server e como paciente |
| 6 | Segurança e API | Swagger: operação pública, 401, 403 e 200 autenticado; validação de porções |
| 7 | Interface responsiva | Desktop e celular, estados de erro/carregamento/vazio |
| 8 | Qualidade | Resultado de 41 testes locais (reexecutar), integração e CI; mostrar commits reais de cada integrante |

## Roteiro de demonstração (executar de verdade)
1. Abrir versão integrada do GitHub; confirmar SDK e SQL Server. Aplicar migrations versionadas e iniciar com seed fictício. Não criar migration nova no dia.
2. Abrir a interface e consultar catálogo sem login. Entrar como nutricionista, consultar/importar produto externo. Mostrar fonte, data e unidades. Se indisponível, mostrar falha tratada e evidência anterior de consulta real; usar alimento importado previamente no mesmo banco, se disponível.
3. Montar plano com dois alimentos, sendo um importado, porções em gramas. Mostrar total do servidor e cálculo manual de controle. Anotar ID do plano.
4. No SSMS, executar a consulta abaixo, substituindo o ID. Voltar ao sistema e sair.
5. Entrar como paciente e recuperar exatamente o mesmo plano; mostrar acompanhamento. Demonstrar acesso de administrador se houver tempo.
6. No Swagger, mostrar uma rota pública sem token; depois rota protegida sem token (401), e com token de paciente tentando criar plano (403). Demonstrar porção inválida ou alimento vinculado (400/409). Não mostrar tokens em capturas.
7. Mostrar tela em largura mobile e desktop. Cada integrante explica mudança própria, motivação, código, testes e efeito.

```sql
USE NutriLifeDb;
DECLARE @PlanoId int = 1; -- substitua pelo ID criado
SELECT p.Id, p.Titulo, r.Nome AS Refeicao, a.Nome AS Alimento, i.Gramas,
       a.EnergiaKcalPor100g,
       CAST(i.Gramas * a.EnergiaKcalPor100g / 100 AS decimal(18,4)) AS EnergiaCalculada
FROM Planos p
JOIN Refeicoes r ON r.PlanoAlimentarId = p.Id
JOIN ItensRefeicao i ON i.RefeicaoId = r.Id
JOIN Alimentos a ON a.Id = i.AlimentoId
WHERE p.Id = @PlanoId;
```

## Checklist final (não marcar antecipadamente)
- [ ] Repositório e acesso do professor `jhoseju@gmail.com` confirmados.
- [ ] Nomes e perfis Git dos integrantes; contribuições reais e hashes/PRs no README.
- [ ] Documento de escopo e diagramas conferidos com código final.
- [ ] Clone limpo em outro computador; SDK, migrations, seed e aplicação funcionam.
- [ ] `dotnet build`, `dotnet test`, auditoria de pacotes e CI aprovados.
- [ ] Teste de aceite real na interface e SQL Server; integração externa e falha tratada.
- [ ] Celular e desktop verificados.
- [ ] Apresentação final preparada a partir das evidências reais.
- [ ] PR de `develop` para `main` revisado e integrado.
- [ ] Hash final obtido por `git rev-parse HEAD` depois do merge e entregue ao professor.

## Defesa: perguntas úteis
- Por que separar Domain, Data, Web e Tests? Onde fica a regra de cálculo?
- Como a herança TPH reduz tabelas físicas sem eliminar tipos do domínio?
- Como EF Core representa a associação Alimento/Nutriente? Por que o índice do código de barras é único?
- Por que ordenar antes de projetar DTOs? Como a cultura invariável resolve a validação decimal?
- Como o token e o ID de pessoa impedem acesso indevido? Qual diferença entre 401, 403 e 404?
- Como o HttpClient e DTO lidam com a API externa e unidades?
- Como o seed evita duplicação? Por que testes HTTP usam banco separado?
- Qual mudança cada integrante realmente implementou e como foi testada?
