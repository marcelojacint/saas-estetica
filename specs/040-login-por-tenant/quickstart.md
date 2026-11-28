# Quickstart: validar o login da equipe

## Pré-requisitos

```bash
docker compose up -d --wait
dotnet tool restore
dotnet ef database update --project src/SaasEstetica.Infrastructure --startup-project src/SaasEstetica.Web
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P Dev_SaasEstetica2026 -d SaasEstetica -b -i /dev/stdin < database/seed/demonstracao.sql
dotnet run --project src/SaasEstetica.Web
```

O seed cria o Studio Demonstração e a conta `dona@demonstracao.local`, sem senha. Na primeira vez, abra
http://localhost:5189/studio-demonstracao/painel/esqueci-a-senha, informe o e-mail e use o link que chega
no Mailpit (http://localhost:8025) para criar a senha.

## Cenários

1. **Entrar pelo endereço**: abrir http://localhost:5189/entrar, informar `studio-demonstracao` e entrar com a conta de demonstração e a senha criada. Esperado: painel com "Studio Demonstração".
2. **Sair**: no painel, "Sair". Esperado: volta ao login do Studio Demonstração; abrir http://localhost:5189/painel leva a `/entrar`.
3. **Senha errada**: errar a senha. Esperado: "E-mail ou senha incorretos."
4. **Bloqueio**: errar 5 vezes. Esperado: "Muitas tentativas. Tente de novo em 15 minutos.", mesmo com a senha certa na sexta.
5. **Recuperar a senha**: "Esqueci a senha" com o e-mail da conta. Esperado: e-mail em http://localhost:8025 com o link; o link permite criar a senha nova, a antiga para de funcionar e o mesmo link não funciona de novo.
6. **Endereço inexistente**: `/entrar` com `nao-existe`. Esperado: "Não encontramos esse endereço."

## Testes automatizados

```bash
dotnet test SaasEstetica.slnx --filter "Category!=E2E"
```

Os testes de aceitação da spec estão em `tests/SaasEstetica.IntegrationTests/Acesso`, com a aplicação de
verdade e SQL Server do Testcontainers. O isolamento das tabelas do Identity entra nos testes de
`tests/SaasEstetica.IntegrationTests/Isolamento` pelos exemplos.
