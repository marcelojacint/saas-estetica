-- Predicado da Row-Level Security (card E02-03). Libera a linha quando o TenantId dela é o da sessão,
-- ou quando a sessão é da Plataforma com acesso habilitado. Sessão sem nada: nenhuma linha.
-- Quem grava a sessão é o SessaoDoTenantInterceptor, com sp_set_session_context e read_only.
-- Enquanto a política existir, esta função não pode ser alterada: uma versão nova precisa de
-- DROP SECURITY POLICY antes e do sp_AtualizarPoliticaTenant depois.
CREATE OR ALTER FUNCTION seguranca.fn_PredicadoTenant(@TenantId uniqueidentifier)
RETURNS TABLE
WITH SCHEMABINDING
AS RETURN
    SELECT 1 AS Permitido
    WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS uniqueidentifier)
       OR CAST(SESSION_CONTEXT(N'Plataforma') AS bit) = 1;
