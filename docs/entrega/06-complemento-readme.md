# Complemento para o README (copiar e preencher, sem substituir contribuições existentes)

## Interface e demonstração
- Página principal de trabalho: http://localhost:5180/Painel
- Swagger: http://localhost:5180/swagger
- Contas fictícias: admin@nutrilife.test, nutri@nutrilife.test, paciente@nutrilife.test. A senha inicial é definida localmente por `DemoSeed__Password`; não publicar senha nem token.
- Dados do seed: arroz cozido (130 kcal/100 g), frango (165 kcal/100 g), categorias Cereais/Carnes e proteína (g). A importação externa é feita por código de barras. O plano com 150 g de arroz e 100 g de frango deve totalizar 360 kcal. Se usar produto externo, calcular com os dados reais recuperados.
- Roteiro: login nutricionista → consultar/importar produto → criar plano com dois alimentos → verificar cálculo → comprovar SQL → login paciente → recuperar plano → demonstrar permissões e interface mobile/desktop.
- [Validação final](docs/entrega/04-validacao-final.md) e [consulta SQL](docs/entrega/05-consulta-aceite.sql).
- [Diagrama de casos de uso](docs/entrega/07-casos-de-uso.svg).

## Autoria

| Nome completo e perfil GitHub | Participação | Commits / PRs |
|---|---|---|
| Jales Lima da Silveira Junior ([jalestheprogramer](https://github.com/jalestheprogramer)) | Backend, banco de dados, API, testes e integração | `cc347d8`, `a72f39c`, `fec3f81`, `0aa4a57`, `8bc396a`, `c93bdc4`, `e9bc3db`, `bbdc3bc` |
| Luiz Eduardo Woicik ([luizeduardowoicik](https://github.com/luizeduardowoicik)) | Front-end e integração | `2e3f2ad`, `ee924cd`, PR #7 |

Os hashes acima foram observados nos logs da conversa, não verificados diretamente no repositório privado. Confiram `git shortlog -sn origin/main` e `git show -s --format=fuller <hash>` antes de entregar. Registrem assistência de IA e participação real conforme orientação da disciplina. Não atribuam autoria de código não realizado.
