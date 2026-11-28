# Data Model: Login, logout e recuperação de senha por estabelecimento

Todas as tabelas abaixo são dados de estabelecimento: têm `TenantId`, implementam `ITenantOwned` e passam
pelas três barreiras de isolamento (filtro do EF, `TenantInterceptor` e RLS). A migration termina com
`EXEC seguranca.sp_AtualizarPoliticaTenant`.

## Usuario (`Usuarios`)

Conta de uma pessoa da equipe num estabelecimento. Herda os campos do `IdentityUser<Guid>`.

| Campo | Tipo | Regra |
|---|---|---|
| `Id` | `uniqueidentifier` | Guid v7 gerado na aplicação; o EF não gera |
| `TenantId` | `uniqueidentifier` | Preenchido pelo `TenantInterceptor` na inclusão; não muda |
| `UserName`, `NormalizedUserName` | `nvarchar(256)` | Igual ao e-mail; único por `(TenantId, NormalizedUserName)` |
| `Email`, `NormalizedEmail` | `nvarchar(256)` | Único por `(TenantId, NormalizedEmail)`; comparação sem diferença de maiúsculas e sem espaços nas pontas |
| `EmailConfirmed` | `bit` | `true` para as contas desta feature; a confirmação obrigatória chega no E02-06 |
| `PasswordHash` | `nvarchar(max)` | Hash do Identity (PBKDF2); nunca em log |
| `SecurityStamp` | `nvarchar(max)` | Muda quando a senha muda; invalida sessões e links de recuperação |
| `ConcurrencyStamp` | `nvarchar(max)` | Concorrência otimista do Identity |
| `LockoutEnabled`, `LockoutEnd`, `AccessFailedCount` | | 5 erros seguidos bloqueiam por 15 minutos; acerto zera a contagem |
| `PhoneNumber`, `PhoneNumberConfirmed`, `TwoFactorEnabled` | | Do Identity; sem uso nesta feature |

Índices únicos: `(TenantId, NormalizedUserName)` e `(TenantId, NormalizedEmail)`. Os índices padrão do
Identity, sem `TenantId`, saem.

## ClaimDoUsuario (`ClaimsDeUsuario`), LoginDoUsuario (`LoginsDeUsuario`), TokenDoUsuario (`TokensDeUsuario`)

Tabelas auxiliares do Identity, iguais às padrão mais `TenantId`. Não são usadas nesta feature (servem a
claims extras, login externo e chaves de 2FA), mas existem no modelo do Identity e ficam isoladas desde já.

## Pedido de recuperação de senha

Não vira tabela: o token do Identity é assinado (Data Protection), carrega o Id do usuário, o propósito e
o carimbo de segurança, e vale 1 hora. Trocar a senha muda o carimbo e invalida todos os tokens pendentes.

## Estabelecimento (`Tenants`)

Já existe (E02-01). O login lê o tenant pelo slug; o painel, pela claim `tenant_id`.

## Estados da conta

```text
Ativa ──(5 erros seguidos)──▶ Bloqueada até LockoutEnd ──(15 min)──▶ Ativa
Ativa ──(senha redefinida)──▶ Ativa, com carimbo novo (sessões e links antigos param de valer)
```
