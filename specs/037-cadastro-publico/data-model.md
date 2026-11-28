# Data Model: Cadastro público do estabelecimento

As tabelas novas são dados de estabelecimento: têm `TenantId`, implementam `ITenantOwned`, apontam para
`Tenants` por chave estrangeira (convenção do `SaasEsteticaDbContext`) e passam pelas três barreiras de
isolamento. A migration termina com `EXEC seguranca.sp_AtualizarPoliticaTenant`.

## Estabelecimento (`Tenants`) — já existe

O cadastro cria um com `Status = Teste` (1) e `Fuso = America/Sao_Paulo`. Nenhuma coluna nova.

| Campo | Regra nova |
|---|---|
| `Slug` | Formato de `EnderecoDoEstabelecimento`: 3 a 60 caracteres, `[a-z0-9]` com hífen só entre eles, fora da lista reservada. Único (índice que já existe; é a garantia na corrida) |
| `Nome` | Obrigatório, até 120 caracteres, sem espaços nas pontas |

## Conta da dona (`Usuarios`) — colunas novas

| Campo | Tipo | Regra |
|---|---|---|
| `Nome` | `nvarchar(100)` | Obrigatório. Contas que já existiam ficam com texto vazio |
| `ConfirmacaoDeEmailEnviadaEm` | `datetimeoffset` nulo | Quando saiu o último link de confirmação. Limita o reenvio a um a cada 5 minutos |
| `PhoneNumber` (Identity) | `nvarchar(max)` | Celular normalizado `+55DDNNNNNNNNN`; `PhoneNumberConfirmed = 0` |
| `EmailConfirmed` (Identity) | `bit` | `0` no cadastro; `1` pelo link de confirmação ou pela troca de senha com o link de recuperação |
| `Papel` | `tinyint` | `1` (Dono) |

## Assinatura (`Assinaturas`) — nova

Uma por estabelecimento. Neste card, só o teste grátis.

| Campo | Tipo | Regra |
|---|---|---|
| `Id` | `uniqueidentifier` | Guid v7 da aplicação |
| `TenantId` | `uniqueidentifier` | FK `Tenants.Id`, sem cascata. Índice único `(TenantId)` |
| `Situacao` | `tinyint` | `EmTeste = 1`. As outras situações (ativa, inadimplente, cancelada) chegam com a cobrança (E04-02 a E04-07) |
| `TesteComecaEm` | `datetimeoffset` | Hora do cadastro, em UTC |
| `TesteTerminaEm` | `datetimeoffset` | `TesteComecaEm` + 14 dias |
| `CriadoEm`, `AtualizadoEm` | `datetimeoffset` | Auditoria (`Entidade`) |

```text
EmTeste ──(E04-07: assinou)──▶ Ativa
EmTeste ──(E04-07: teste venceu sem assinar)──▶ tenant Restrito
```

## Aceite de documento (`AceitesDeDocumentos`) — nova

Prova de que uma conta aceitou uma versão de um documento legal. Só é incluído, nunca alterado.

| Campo | Tipo | Regra |
|---|---|---|
| `Id` | `uniqueidentifier` | Guid v7 da aplicação |
| `TenantId` | `uniqueidentifier` | FK `Tenants.Id`, sem cascata |
| `UsuarioId` | `uniqueidentifier` | FK `Usuarios.Id`, sem cascata |
| `Documento` | `tinyint` | `TermosDeUso = 1`, `PoliticaDePrivacidade = 2` |
| `Versao` | `varchar(20)` | Versão vigente no momento do aceite (`0.1` por enquanto) |
| `AceitoEm` | `datetimeoffset` | Hora do aceite, em UTC |
| `CriadoEm`, `AtualizadoEm` | `datetimeoffset` | Auditoria (`Entidade`) |

Índice único: `(TenantId, UsuarioId, Documento, Versao)`; a mesma conta não aceita duas vezes a mesma versão.

## Documento legal — sem tabela por enquanto

`DocumentosLegais` (Application) guarda a versão e a data vigentes de cada documento. O E12-01 leva isso
para o banco, com a data de vigência e o novo aceite no login.

| Documento | Versão | Data | Página |
|---|---|---|---|
| Termos de uso | `0.1` | 28/11/2026 | `/termos` |
| Política de privacidade | `0.1` | 28/11/2026 | `/privacidade` |

## Link de confirmação — sem tabela

Token do Identity (Data Protection) com o Id da conta, o propósito e o carimbo de segurança, válido por 48
horas. Confirmar o e-mail não muda o carimbo, então o link continua mostrando "E-mail confirmado" até vencer.

## Estados da conta da dona

```text
Cadastrada (e-mail não confirmado) ──(link de confirmação)──▶ Ativa
Cadastrada (e-mail não confirmado) ──(senha nova pelo link de recuperação)──▶ Ativa
Cadastrada ──(login com a senha certa)──▶ continua Cadastrada, com link novo (no máximo um a cada 5 min)
Ativa ──(login)──▶ painel (spec 040)
```
