# Diagramas de referência

Diagramas Mermaid renderizados no GitHub. A dupla deve conferir o modelo final e atualizar caso mude o código. O primeiro é uma representação textual/gráfica de atores e casos de uso (não uma notação UML formal completa); se o professor exigir UML estrita, desenhar a partir das mesmas associações.

## Casos de uso

```mermaid
flowchart LR
 V[Visitante]
 N[Nutricionista]
 P[Paciente]
 A[Administrador]
 E[Open Food Facts]
 subgraph S[NutriLife]
  UC1([Consultar catálogo])
  UC2([Autenticar])
  UC3([Gerenciar alimentos])
  UC4([Consultar e importar produto])
  UC5([Selecionar paciente])
  UC6([Criar plano alimentar])
  UC7([Calcular nutrientes])
  UC8([Consultar planos permitidos])
  UC9([Consultar acompanhamento])
  UC10([Registrar avaliação e medição])
  UC11([Definir meta])
 end
 V --> UC1
 N --> UC2 & UC1 & UC3 & UC4 & UC5 & UC6 & UC8 & UC9 & UC10 & UC11
 P --> UC2 & UC1 & UC8 & UC9
 A --> UC2 & UC1 & UC3 & UC4 & UC5 & UC8 & UC9
 UC4 --> E
 UC6 -. inclui .-> UC7
```

## Herança (modelo de domínio)

```mermaid
classDiagram
 Pessoa <|-- Paciente
 Pessoa <|-- Nutricionista
 Pessoa <|-- Administrador
 class Pessoa {
   <<abstract>>
   +int Id
   +string Nome
   +string Email
 }
```

Pessoa é abstrata; as três especializações são concretas. TPH: uma tabela Pessoas com discriminador. As 16 entidades concretas do domínio não incluem as tabelas do Identity.

## Diagrama entidade-relacionamento (tabelas físicas de domínio e usuário Identity)

```mermaid
erDiagram
 PESSOAS ||--o| ASPNETUSERS : vincula
 PESSOAS ||--o{ CONSULTAS : paciente
 PESSOAS ||--o{ CONSULTAS : nutricionista
 CONSULTAS ||--o| AVALIACOES : possui
 PESSOAS ||--o{ MEDICOES : paciente
 PESSOAS ||--o{ METAS : paciente
 NUTRIENTES ||--o{ METAS : define
 PESSOAS ||--o{ PLANOS : paciente
 PESSOAS ||--o{ PLANOS : nutricionista
 PLANOS ||--o{ REFEICOES : contem
 REFEICOES ||--o{ ITENSREFEICAO : contem
 ALIMENTOS ||--o{ ITENSREFEICAO : integra
 CATEGORIAS o|--o{ ALIMENTOS : classifica
 ALIMENTOS ||--o{ ALIMENTOSNUTRIENTES : contem
 NUTRIENTES ||--o{ ALIMENTOSNUTRIENTES : descreve
 PESSOAS ||--o{ PACIENTESRESTRICOES : paciente
 RESTRICOES ||--o{ PACIENTESRESTRICOES : associa
 PESSOAS {
  int Id PK
  string Nome
  string Email UK
  string Discriminator
 }
 ASPNETUSERS {
  string Id PK
  int PessoaId FK,UK
 }
 CONSULTAS {
  int Id PK
  int PacienteId FK
  int NutricionistaId FK
  datetime DataUtc
 }
 AVALIACOES {
  int Id PK
  int ConsultaId FK,UK
  string Observacoes
 }
 MEDICOES {
  int Id PK
  int PacienteId FK
  date Data
  decimal PesoKg
  decimal AlturaCm
 }
 METAS {
  int Id PK
  int PacienteId FK
  int NutrienteId FK
  decimal ValorDiario
 }
 PLANOS {
  int Id PK
  int PacienteId FK
  int NutricionistaId FK
  string Titulo
  date Inicio
 }
 REFEICOES {
  int Id PK
  int PlanoAlimentarId FK
  string Nome
 }
 ITENSREFEICAO {
  int Id PK
  int RefeicaoId FK
  int AlimentoId FK
  decimal Gramas
 }
 ALIMENTOS {
  int Id PK
  string Nome
  decimal EnergiaKcalPor100g
  int CategoriaAlimentoId FK
  string CodigoBarras UK
  datetimeoffset ImportadoEmUtc
 }
 CATEGORIAS {
  int Id PK
  string Nome
 }
 NUTRIENTES {
  int Id PK
  string Nome
  string Unidade
 }
 ALIMENTOSNUTRIENTES {
  int AlimentoId PK,FK
  int NutrienteId PK,FK
  decimal ValorPor100g
 }
 PACIENTESRESTRICOES {
  int PacienteId PK,FK
  int RestricaoAlimentarId PK,FK
 }
 RESTRICOES {
  int Id PK
  string Nome
 }
```

Cardinalidades físicas permitem ausência de refeições antes da gravação; a API exige pelo menos uma refeição e um item por refeição. O código de barras é opcional, com índice único filtrado quando não nulo. PessoaId em AspNetUsers é obrigatório e único. PacienteId/NutricionistaId referenciam Pessoas (TPH); a aplicação valida a especialização. As demais seis tabelas auxiliares do Identity e a tabela de migrations foram omitidas para legibilidade; não contam como entidades de domínio.

## Arquitetura e fluxo

```mermaid
flowchart TD
 U[Usuário no navegador] --> R[Razor Pages e JavaScript]
 R --> C[API REST ASP.NET Core]
 C --> I[Identity e autorização]
 C --> D[Domain: entidades e cálculo]
 C --> E[Data: EF Core]
 I --> E
 E --> S[(SQL Server)]
 C --> H[HttpClient + DTO]
 H --> O[Open Food Facts]
 T[xUnit] --> D
 T --> H
```
