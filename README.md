# NutriLife — etapa 01
Base acadêmica em ASP.NET Core 10, Razor Pages, EF Core e SQL Server Express.

## Executar
Na raiz: `dotnet restore`, `dotnet build`, `dotnet run --project NutriLife.Web --launch-profile NutriLife.Web`.
Interface: http://localhost:5180 ; Swagger: http://localhost:5180/swagger.
A conexão usa autenticação integrada do Windows e a instância SQLEXPRESS. O banco ainda não foi criado; migrations serão adicionadas na etapa 02. A rota de diagnóstico não conta como operação de negócio.

## Estado
Somente fundação e entidade inicial. Identity, demais entidades, migrations, integração externa e fluxos de negócio pendentes. Não usar dados reais de pacientes.
