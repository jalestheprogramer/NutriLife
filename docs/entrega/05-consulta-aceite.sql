-- Somente SELECT. Execute no SSMS conectado ao SQL Server Express.
USE [NutriLifeDb];
DECLARE @PlanoId int = NULL; -- SUBSTITUA pelo ID exibido apos salvar o plano.
IF @PlanoId IS NULL
BEGIN
    SELECT TOP (10) p.Id, p.Titulo, p.Inicio, pessoa.Nome AS Paciente
    FROM Planos p JOIN Pessoas pessoa ON pessoa.Id = p.PacienteId
    ORDER BY p.Id DESC;
    PRINT 'Informe o ID do plano e execute novamente.';
    RETURN;
END;
SELECT p.Id AS PlanoId, p.Titulo, paciente.Nome AS Paciente,
       r.Nome AS Refeicao, a.Nome AS Alimento, i.Gramas,
       a.EnergiaKcalPor100g, n.ValorPor100g AS ProteinaGPor100g,
       CAST(i.Gramas * a.EnergiaKcalPor100g / 100 AS decimal(24,10)) AS EnergiaKcal,
       CAST(i.Gramas * n.ValorPor100g / 100 AS decimal(24,10)) AS ProteinaG,
       a.CodigoBarras, CASE WHEN a.ImportadoEmUtc IS NULL THEN 'Cadastro local' ELSE 'Open Food Facts' END AS Origem,
       a.ImportadoEmUtc
FROM Planos p JOIN Pessoas paciente ON paciente.Id = p.PacienteId
JOIN Refeicoes r ON r.PlanoAlimentarId = p.Id
JOIN ItensRefeicao i ON i.RefeicaoId = r.Id
JOIN Alimentos a ON a.Id = i.AlimentoId
LEFT JOIN AlimentosNutrientes n ON n.AlimentoId = a.Id AND n.NutrienteId = 1
WHERE p.Id = @PlanoId ORDER BY r.Id, i.Id;
SELECT p.Id AS PlanoId, COUNT(*) AS QuantidadeItens,
       SUM(CAST(i.Gramas * a.EnergiaKcalPor100g / 100 AS decimal(24,10))) AS EnergiaTotalKcal,
       CASE WHEN COUNT(n.ValorPor100g) = COUNT(*)
            THEN SUM(CAST(i.Gramas * n.ValorPor100g / 100 AS decimal(24,10))) ELSE NULL END AS ProteinaTotalG
FROM Planos p JOIN Refeicoes r ON r.PlanoAlimentarId = p.Id
JOIN ItensRefeicao i ON i.RefeicaoId = r.Id
JOIN Alimentos a ON a.Id = i.AlimentoId
LEFT JOIN AlimentosNutrientes n ON n.AlimentoId = a.Id AND n.NutrienteId = 1
WHERE p.Id = @PlanoId GROUP BY p.Id;
-- Confirmacao do seed (sem expor hash de senha ou dados de autenticacao).
SELECT Discriminator, COUNT(*) AS Quantidade FROM Pessoas GROUP BY Discriminator;
SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId;
