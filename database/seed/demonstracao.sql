-- Estabelecimento de demonstração para desenvolvimento local. Dados fictícios.
-- Só para a sua máquina: não é aplicado por migration e nunca roda em homologação ou produção.
-- Rode depois do dotnet ef database update. Pode rodar de novo: só insere o que falta.
-- Cada card que criar uma tabela de estabelecimento acrescenta aqui os dados de demonstração dela.

IF NOT EXISTS (SELECT 1 FROM dbo.Tenants WHERE Slug = 'studio-demonstracao')
    INSERT INTO dbo.Tenants (Id, Slug, Nome, Status, Fuso, BancoDedicado, CriadoEm)
    VALUES ('0192f0c3-0000-7000-8000-00000000de30', 'studio-demonstracao', N'Studio Demonstração',
            2, -- Ativo
            'America/Sao_Paulo', NULL, TODATETIMEOFFSET(SYSUTCDATETIME(), 0));
