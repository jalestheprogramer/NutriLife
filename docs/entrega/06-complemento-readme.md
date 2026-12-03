# Complemento para o README (copiar e preencher, sem substituir contribuições existentes)

## Interface e demonstração
- Página principal de trabalho: http://localhost:5180/Painel
- Swagger: http://localhost:5180/swagger
- Contas fictícias: admin@nutrilife.test, nutri@nutrilife.test, paciente@nutrilife.test. A senha inicial é definida localmente por `DemoSeed__Password`; não publicar senha nem token.
- Dados do seed: arroz cozido (130 kcal/100 g), frango (165 kcal/100 g), categorias Cereais/Carnes e proteína (g). A importação externa é feita por código de barras. O plano com 150 g de arroz e 100 g de frango deve totalizar 360 kcal. Se usar produto externo, calcular com os dados reais recuperados.
- Roteiro: login nutricionista → consultar/importar produto → criar plano com dois alimentos → verificar cálculo → comprovar SQL → login paciente → recuperar plano → demonstrar permissões e interface mobile/desktop.
- [Validação final](docs/entrega/04-validacao-final.md) e [consulta SQL](docs/entrega/05-consulta-aceite.sql).
- [Diagrama de casos de uso](docs/entrega/07-casos-de-uso.svg).

## Autoria (substituir a tabela anterior pelos dados reais)
| Nome completo e perfil GitHub | Participação efetiva | Commits / PRs |
|---|---|---|
| Preencher — jalestheprogramer | Revisão, integração, banco, API, testes e correções efetivamente realizados; ajustar conforme participação | Verificar commits cc347d8, a72f39c, fec3f81, 0aa4a57, 8bc396a, c93bdc4, e9bc3db, bbdc3bc |
| Preencher — perfil do colega | Interface, integração, revisão e testes efetivamente realizados; ajustar conforme participação | Verificar commits 2e3f2ad e ee924cd e PR #7 |

Os hashes acima foram observados nos logs da conversa, não verificados diretamente no repositório privado. Confiram `git shortlog -sn origin/main` e `git show -s --format=fuller <hash>` antes de entregar. Registrem assistência de IA e participação real conforme orientação da disciplina. Não atribuam autoria de código não realizado.
