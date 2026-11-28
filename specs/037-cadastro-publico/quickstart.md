# Quickstart: validar o cadastro público

## Pré-requisitos

```bash
docker compose up -d --wait
dotnet tool restore
dotnet ef database update --project src/SaasEstetica.Infrastructure --startup-project src/SaasEstetica.Web
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P Dev_SaasEstetica2026 -d SaasEstetica -b -i /dev/stdin < database/seed/demonstracao.sql
dotnet run --project src/SaasEstetica.Web
```

Os e-mails chegam no Mailpit (http://localhost:8025). Rotas e mensagens em [contracts/rotas.md](contracts/rotas.md).

## Cenários

1. **Criar a conta**: abrir http://localhost:5189/cadastro no celular (ou com a janela estreita), digitar "Espaço Lírio" no nome. Esperado: o endereço sugerido é `espaco-lirio`. Preencher nome, e-mail, celular e senha, marcar o aceite e criar. Esperado: página "Confirme seu e-mail" com o endereço digitado.
2. **O que foi gravado**: no banco, conferir o tenant `espaco-lirio` com status 1 (Teste), a conta com papel 1 (Dono) e `EmailConfirmed = 0`, a assinatura com fim do teste 14 dias depois e dois aceites (documentos 1 e 2, versão `0.1`). As tabelas `Usuarios`, `Assinaturas` e `AceitesDeDocumentos` têm RLS: rode a consulta com o tenant na sessão (`sp_set_session_context`), como no seed.
3. **Sem confirmar**: em http://localhost:5189/espaco-lirio/painel/entrar, entrar com o e-mail e a senha. Esperado: "Falta confirmar o seu e-mail..." e um segundo e-mail no Mailpit. Com a senha errada: "E-mail ou senha incorretos.".
4. **Confirmar**: abrir o link do e-mail. Esperado: login do Espaço Lírio com "E-mail confirmado". Entrar. Esperado: painel do Espaço Lírio.
5. **Endereço em uso e reservado**: repetir o cadastro com `espaco-lirio`, depois com `painel`. Esperado: as mensagens de endereço em uso e de endereço indisponível, e nenhum estabelecimento novo.
6. **Aceite e campos**: enviar sem o aceite, com celular `1234` e com senha `1234567`. Esperado: o erro em cada campo e os dados preenchidos de volta, menos a senha.
7. **Documentos**: abrir http://localhost:5189/termos e http://localhost:5189/privacidade. Esperado: versão 0.1, data 28/11/2026 e o aviso de texto em revisão.
8. **Limite**: fazer mais de 5 cadastros em uma hora. Esperado: "Muitas tentativas. Tente de novo mais tarde.".

## Testes automatizados

```bash
dotnet test SaasEstetica.slnx --filter "Category!=E2E"
```

Os cenários da spec estão em `tests/SaasEstetica.IntegrationTests/Cadastro`, com a aplicação de verdade e SQL
Server do Testcontainers. As regras do endereço, do celular e da assinatura têm testes unitários em
`tests/SaasEstetica.UnitTests/Domain`, e os casos de uso, em `tests/SaasEstetica.UnitTests/Cadastro`.
