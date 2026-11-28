-- Recria a política seguranca.PoliticaTenant com toda tabela que tem coluna TenantId (card E02-03).
-- Para cada uma: FILTER (só enxerga o tenant da sessão), BLOCK AFTER INSERT (não inclui em outro tenant)
-- e BLOCK AFTER UPDATE (não move linha para outro tenant).
-- A migration que criar uma tabela de estabelecimento termina com EXEC seguranca.sp_AtualizarPoliticaTenant.
-- O teste Migrations_deixam_toda_tabela_com_TenantId_na_politica falha se alguém esquecer.
CREATE OR ALTER PROCEDURE seguranca.sp_AtualizarPoliticaTenant
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @predicados nvarchar(max);

    SELECT @predicados = STRING_AGG(CONVERT(nvarchar(max),
               N'ADD FILTER PREDICATE seguranca.fn_PredicadoTenant(TenantId) ON ' + tabela + N', '
             + N'ADD BLOCK PREDICATE seguranca.fn_PredicadoTenant(TenantId) ON ' + tabela + N' AFTER INSERT, '
             + N'ADD BLOCK PREDICATE seguranca.fn_PredicadoTenant(TenantId) ON ' + tabela + N' AFTER UPDATE'), N', ')
    FROM (
        SELECT QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) AS tabela
        FROM sys.tables t
        JOIN sys.schemas s ON s.schema_id = t.schema_id
        JOIN sys.columns c ON c.object_id = t.object_id AND c.name = N'TenantId'
        WHERE t.is_ms_shipped = 0
    ) AS tabelas;

    IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = N'PoliticaTenant' AND schema_id = SCHEMA_ID(N'seguranca'))
        DROP SECURITY POLICY seguranca.PoliticaTenant;

    -- Sem tabela de estabelecimento ainda: sem política.
    IF @predicados IS NOT NULL
        EXEC (N'CREATE SECURITY POLICY seguranca.PoliticaTenant ' + @predicados + N' WITH (STATE = ON, SCHEMABINDING = ON);');
END;
