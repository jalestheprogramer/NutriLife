# Banco inicial
17 tipos mapeados, sendo Pessoa abstrata e 16 concretos. Herança TPH. Consulta/Avaliação 1:1, Plano/Refeição 1:N, Alimento/Nutriente e Paciente/Restrição N:N por entidades associativas. Exclusões restritas para evitar cascatas múltiplas. Seed por migration, valores fictícios. Identity será integrado depois.
Gere a migration localmente com dotnet ef (10.0.0), aplique e versione os arquivos gerados. Confira as tabelas no SSMS.
