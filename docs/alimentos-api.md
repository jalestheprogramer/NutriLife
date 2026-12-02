# NutriLife — catálogo de alimentos

## Contrato da API (JSON em camelCase)
Base local: http://localhost:5180/api/alimentos. GET `/`, `/{id}`, `/categorias` públicos; demais operações exigem Bearer accessToken de Nutricionista ou Administrador. Envie `Authorization: Bearer <accessToken>`.

- POST `/`: criar; 201 + objeto e Location.
- PUT `/{id}`: substituir os campos editáveis; 200 + objeto.
- DELETE `/{id}`: excluir; 204. Alimentos vinculados a refeições não podem ser editados/excluídos (409), para evitar alteração dos cálculos existentes. A checagem de edição não é garantia de concorrência transacional.
- GET `/openfoodfacts/{codigo}`: consulta externa sem gravar; 200 + prévia.
- POST `/importar/{codigo}`: consulta externa e gravação; sem body; 201 + objeto. Código de barras duplicado: 409.

Exemplo de corpo POST/PUT:
```json
{"nome":"Alimento de teste","energiaKcalPor100g":120,"proteinaGPor100g":5,"categoriaAlimentoId":1,"codigoBarras":null}
```
`proteinaGPor100g` opcional; null significa desconhecido, não zero. Categoria e código são opcionais. Resposta inclui `id`, `nome`, `energiaKcalPor100g`, `proteinaGPor100g`, `categoriaAlimentoId`, `codigoBarras`, `origem`, `importadoEmUtc`. O cadastro manual limpa a indicação de importação ao alterar dados. O seed anterior tem energia, mas não contém valores de proteína, portanto o GET retorna null nesse caso.

## Open Food Facts
Dados: Open Food Facts, https://world.openfoodfacts.org/ (ODbL; conferir condições de atribuição/reutilização: https://world.openfoodfacts.org/terms-of-use). Exibir a fonte na interface, inclusive na listagem/detalhe de itens importados. Dados comunitários podem estar incompletos ou incorretos; conferir rótulo. Uso acadêmico, sem prescrição clínica.

API v2 (compatibilidade, ainda suportada, depreciada): https://openfoodfacts.github.io/documentation/docs/Product-Opener/v2/products/get-product-by-code/ . A v3 é a recomendação atual do provedor para novas integrações; migração futura.

HttpClient injetado, User-Agent identificado, timeout 12 s, sem retentativas automáticas, limite de 12 consultas/minuto por processo. Consultas apenas mediante ação explícita; limite do provedor é compartilhado por IP. `energy-kcal_100g` em kcal, `proteins_100g` em g. O sufixo pode representar 100 ml em líquidos: aceitamos apenas unidade de quantidade g/kg e base nutricional 100g declaradas; rejeitamos dados ausentes ou incompatíveis (422). O código deve ter 8 a 14 dígitos; não verificamos dígito de controle. O identificador é mantido como string. Não há conversão de volume para massa.

Erros: 400 entrada inválida, 404 produto ausente, 409 conflito, 422 dados insuficientes, 429 limite local, 502 resposta inválida, 503 falha externa. Sem cache automático; persistimos a importação com data UTC e origem. Os dados persistidos podem ser usados sem internet, não equivalem a uma nova consulta. Para demonstrar, guardar evidência de consulta real, código e data (sem token). O exemplo `3017620422003` consta na documentação do provedor, mas o conteúdo ao vivo não foi verificado.

## Testes
`dotnet test` inclui seis casos de integração HTTP simulada (não consultam a internet) e os seis testes anteriores. No Swagger, testar GET público, autenticar nutricionista, CRUD de um novo alimento, consulta externa, importação, recuperação pelo id, importação repetida (409), código inválido (400) e acesso paciente (403). Para integração real, verificar no Swagger o retorno da consulta e a importação; ainda é necessário demonstrar o cálculo no plano na etapa seguinte.
