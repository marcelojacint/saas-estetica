-- Estabelecimento de demonstração para desenvolvimento local. Dados fictícios.
-- Só para a sua máquina: não é aplicado por migration e nunca roda em homologação ou produção.
-- Rode depois do dotnet ef database update. Pode rodar de novo: só insere o que falta.
-- Cada card que criar uma tabela de estabelecimento acrescenta aqui os dados de demonstração dela.

-- O sqlcmd começa com QUOTED_IDENTIFIER desligado, e incluir em tabela com índice filtrado exige ele ligado.
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM dbo.Tenants WHERE Slug = 'studio-demonstracao')
    INSERT INTO dbo.Tenants (Id, Slug, Nome, Status, Fuso, CriadoEm)
    VALUES ('0192f0c3-0000-7000-8000-00000000de30', 'studio-demonstracao', N'Studio Demonstração',
            2, -- Ativo
            'America/Sao_Paulo', TODATETIMEOFFSET(SYSUTCDATETIME(), 0));

-- Conta da dona do Studio Demonstração (cards E03-01 e E03-02, papel Dono), sem senha: nenhuma credencial fica no repositório.
-- Na primeira vez, crie a senha em http://localhost:5189/studio-demonstracao/painel/esqueci-a-senha;
-- o link chega no Mailpit (http://localhost:8025).
-- Usuarios tem Row-Level Security: o insert só passa com o tenant na sessão.
EXEC sp_set_session_context @key = N'TenantId', @value = '0192f0c3-0000-7000-8000-00000000de30';

IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE NormalizedEmail = 'DONA@DEMONSTRACAO.LOCAL')
    INSERT INTO dbo.Usuarios (Id, TenantId, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
                              PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumber, PhoneNumberConfirmed,
                              TwoFactorEnabled, LockoutEnd, LockoutEnabled, AccessFailedCount, Papel, Nome)
    VALUES ('0192f0c3-0000-7000-8000-00000000d0a1', '0192f0c3-0000-7000-8000-00000000de30',
            'dona@demonstracao.local', 'DONA@DEMONSTRACAO.LOCAL', 'dona@demonstracao.local', 'DONA@DEMONSTRACAO.LOCAL', 1,
            NULL, REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), CONVERT(varchar(36), NEWID()), NULL, 0,
            0, NULL, 1, 0,
            1, -- Papel: Dono
            N'Dona da Demonstração');

-- Quem rodou o seed antes do cadastro público (E02-06) tem a conta com o nome vazio.
UPDATE dbo.Usuarios SET Nome = N'Dona da Demonstração'
WHERE Id = '0192f0c3-0000-7000-8000-00000000d0a1' AND Nome = N'';

-- Assinatura em teste grátis de 14 dias a partir de agora (E02-06; o fim do teste é do E04-07).
IF NOT EXISTS (SELECT 1 FROM dbo.Assinaturas)
    INSERT INTO dbo.Assinaturas (Id, TenantId, Situacao, TesteComecaEm, TesteTerminaEm, CriadoEm)
    SELECT '0192f0c3-0000-7000-8000-00000000a551', '0192f0c3-0000-7000-8000-00000000de30',
           1, -- Em teste
           agora, DATEADD(day, 14, agora), agora
    FROM (SELECT TODATETIMEOFFSET(SYSUTCDATETIME(), 0) AS agora) AS relogio;
