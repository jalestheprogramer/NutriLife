# NutriLife | Escopo e critérios de aceite

**UNITINS — Tópicos em Programação III (2026.2)**  
Cenário 06 — Planejamento nutricional.  
Integrantes: JalesJunior (nome completo a confirmar), GitHub `jalestheprogramer`; Luiz Eduardo Woicik, GitHub `luizeduardowoicik` (confirmar identificação e autoria). Entrega: 4/12/2026.

## Objetivo
Permitir que um nutricionista monte planos alimentares para pacientes fictícios, calcule valores nutricionais a partir de porções e acompanhe avaliações, metas e evolução corporal. Um paciente recupera seus próprios planos e registros. Administrador consulta os dados fictícios e gerencia catálogo. O público consulta o catálogo. A API REST oferece operações de negócio independentes da interface.

## Escopo implementado no backend
- Autenticação com ASP.NET Core Identity e tokens Bearer opacos. Três papéis e contas de seed.
- Catálogo de alimentos: listagem pública, consulta por ID e categorias; CRUD restrito ao nutricionista/administrador.
- Consulta e importação de produto da Open Food Facts pelo código de barras; energia em kcal e proteína em g por 100 g, origem e data.
- Busca de pacientes por nome ou ID, com paginação na API e filtro de pacientes vinculados no acompanhamento.
- Criação e consulta de planos com refeições e porções; cálculos no servidor; recuperação conforme papel e titularidade.
- Registro de avaliação, medidas corporais e meta de nutriente, após vínculo estabelecido por um plano.
- ASP.NET Core 10, EF Core, SQL Server, migrations, seed, Swagger, xUnit e GitHub Actions. Roteiro HTTP de integração separado.

## Regras de negócio
| Regra | Consequência |
|---|---|
| Porções de 0,01 a 10000 g, até quatro casas decimais | Fora do intervalo: 400 |
| Total de cada item = valor por 100 g × porção / 100 | Servidor calcula e agrega, não confia no cliente |
| Proteína desconhecida | null; não presumir zero |
| Código de barras único | duplicidade: 409 |
| Alimento vinculado a refeição | edição/exclusão bloqueada para preservar cálculo |
| Paciente só vê seus próprios planos e acompanhamento | outro titular: 404; escrita de plano: 403 |
| Nutricionista só vê planos próprios; acompanhamento exige plano criado pelo profissional | consulta fora de vínculo: 404 |
| Acesso protegido sem token | 401 |
| Importação exige dados nutricionais e base em massa confirmados | dados insuficientes: 422; falhas externas tratadas |
| Medição não futura, peso 1–500 kg, altura 20–250 cm | entrada inválida: 400 |

## Fora de escopo
Uso clínico real, pagamento, integração com prontuários, prescrição automática, cadastro de pacientes pela interface, edição/exclusão de planos e gerenciamento de contas pela interface. Não utilizar dados pessoais reais. Meta de proteína usa o nutriente do seed; unicidade em atualizações simultâneas de meta não é garantida. A interface do pacote 09 é uma base a validar/adaptar, não uma entrega aprovada automaticamente.

## Teste de aceite obrigatório
Partir de dados fictícios existentes. Na interface, autenticar nutricionista, consultar/importar produto externo, montar um plano com dois alimentos e suas porções, conferir os totais calculados pela API, salvar e recuperar os registros no SQL Server, sair e entrar como paciente titular, recuperar o mesmo plano. Demonstrar uma regra que impede operação inválida. Usar os valores efetivamente retornados pelo fornecedor. Controle de cálculo: arroz (130 kcal/100 g) × 150 g = 195 kcal; frango (165 kcal/100 g) × 100 g = 165 kcal; soma = 360 kcal. No teste com produto externo, substituir pelo valor real importado.

## Integração externa
Open Food Facts: https://openfoodfacts.github.io/documentation/docs/Product-Opener/v2/products/get-product-by-code/ . HttpClient injetado, DTO e tratamento de falhas. Consulta explícita por código, sem chamadas a cada tecla; não confundir ml e g. Dados comunitários: conferir rótulo. V2 empregada na aplicação; não depender de resposta ao vivo para recuperar plano previamente importado.

## Evidências e estado
41 testes xUnit passaram em 03/12/2026 após o pacote 12, conforme log. A importação em lote retornou dois HTTP 201, um 409 e um 422. Roteiro HTTP de integração aprovado conforme relato do responsável. Falta anexar resultados reais do CI e das telas desktop/celular, confirmar aceite pela interface, autoria, commit final e acesso do professor. Não inventar evidências nem marcar itens sem execução.
