# Research: Login, logout e recuperação de senha por estabelecimento

Decisões técnicas do plano. Cada uma diz o que foi escolhido, por quê e o que ficou de fora.

## R1. ASP.NET Core Identity sobre o contexto da aplicação

- **Decision**: `SaasEsteticaDbContext` passa a herdar de `IdentityUserContext<Usuario, Guid, ClaimDoUsuario, LoginDoUsuario, TokenDoUsuario>`. `Usuario` herda de `IdentityUser<Guid>` e implementa `ITenantOwned`; as três classes auxiliares também ganham `TenantId` e `ITenantOwned`. Tabelas: `Usuarios`, `ClaimsDeUsuario`, `LoginsDeUsuario`, `TokensDeUsuario`.
- **Rationale**: o Identity já resolve hash de senha, bloqueio, tokens de recuperação e carimbo de segurança. Com tudo `ITenantOwned`, as tabelas do Identity passam pelas três barreiras como qualquer dado de estabelecimento, sem exceção no isolamento. O `IdentityUserContext` (sem papéis) basta agora; os papéis entram no E03-02.
- **Alternatives considered**: um `DbContext` separado para o Identity (duas conexões, dois modelos, isolamento duplicado); tabelas auxiliares sem `TenantId` (ficariam fora da RLS, protegidas só por o `UserId` ser difícil de adivinhar).

## R2. Unicidade por estabelecimento

- **Decision**: trocar os índices padrão do Identity (`UserNameIndex` único em `NormalizedUserName` e `EmailIndex` em `NormalizedEmail`) por índices únicos `(TenantId, NormalizedUserName)` e `(TenantId, NormalizedEmail)`. `UserName` é o próprio e-mail. `RequireUniqueEmail = true`.
- **Rationale**: o card pede o mesmo e-mail em estabelecimentos diferentes; a regra de isolamento exige índice único começando por `TenantId` (o teste de `RegrasDeIsolamento` recusaria o índice padrão). As buscas do `UserStore` (por e-mail, por nome) rodam com o filtro de tenant e a RLS, então só enxergam o estabelecimento atual e o `SingleOrDefault` do Identity continua correto.
- **Alternatives considered**: `UserName` composto com o slug (`studio-bella:ana@x.com`): funciona, mas espalha o slug por dados que deveriam ser só do usuário.

## R3. Como o login descobre o estabelecimento

- **Decision** (esclarecido com o dono do produto): login em `/{slug}/painel/entrar`, na área pública. O `ResolucaoDeTenantFilter` já resolve o tenant pelo slug antes da action, então a busca do usuário roda isolada. `/entrar` pergunta o endereço e encaminha. Esqueci a senha e nova senha também ficam sob `/{slug}/painel/`.
- **Rationale**: reaproveita a resolução por slug do E02-01 e não precisa de nenhuma busca fora do isolamento.
- **Alternatives considered**: e-mail primeiro e escolha do estabelecimento (exigiria índice global de e-mails fora da RLS).

## R4. Validação do carimbo de segurança (sessões derrubadas na troca de senha)

- **Decision**: desligar o `SecurityStampValidator` do cookie (`OnValidatePrincipal` vazio) e conferir o carimbo no `ResolucaoDeTenantFilter`, logo depois de definir o tenant do painel pela claim: busca o usuário pelo Id da claim e compara o carimbo. Se não bater, encerra a sessão e manda para o login do estabelecimento.
- **Rationale**: o validador do Identity roda na autenticação, antes de existir tenant na requisição; a busca do usuário voltaria vazia por causa do filtro e da RLS, e toda sessão cairia. No filtro, o tenant já está definido e a busca é isolada. Conferir a cada requisição do painel derruba as outras sessões na hora em que a senha muda (FR-011), ao custo de uma consulta pela chave primária.
- **Alternatives considered**: definir o tenant pela claim dentro do evento do cookie (quebraria a área pública, onde o tenant vem do slug); validador próprio com contexto paralelo (mais código para o mesmo efeito).

## R5. Claim do tenant

- **Decision**: `UserClaimsPrincipalFactory` próprio acrescenta `tenant_id` (`ClaimsDoTenant.TenantId`) às claims do Identity (Id, e-mail, carimbo de segurança).
- **Rationale**: o filtro do painel já resolve o tenant por essa claim desde o E02-01.

## R6. Bloqueio, senha e tokens

- **Decision**: `Lockout.MaxFailedAccessAttempts = 5`, `DefaultLockoutTimeSpan = 15 min`, `AllowedForNewUsers = true`, login com `lockoutOnFailure: true`. Senha: `RequiredLength = 8` sem exigência de dígito, maiúscula, minúscula ou símbolo, mais um `IPasswordValidator` que recusa senha igual ao e-mail. Token de recuperação: `DataProtectorTokenProvider` com `TokenLifespan = 1 h`.
- **Rationale**: valores do card. A política de senha segue a NIST 800-63B (comprimento em vez de composição), mais fácil para a equipe das estéticas. O token do Identity depende do carimbo de segurança, então trocar a senha invalida todos os links pendentes (FR-010) sem guardar nada a mais.
- **Alternatives considered**: invalidar links antigos a cada pedido novo (trocar o carimbo derrubaria as sessões abertas; ver a seção Edge Cases da spec).

## R7. Cookie

- **Decision**: `HttpOnly`, `SecurePolicy = Always`, `SameSite = Lax`. Sem "Manter conectada": cookie de sessão. Com a opção: 14 dias com renovação pelo uso (`SlidingExpiration`). `LoginPath = /entrar` (o painel não sabe o slug antes do login), `AccessDeniedPath = /erro/403`. `ReturnUrl` só para URL local.
- **Rationale**: critérios do card e FR-008 e FR-013.

## R8. Envio do e-mail de recuperação

- **Decision**: porta `IEnvioDeEmail` na Application e implementação SMTP com MailKit 4.18.2 na Infrastructure, configurada pela seção `Smtp` do appsettings (Mailpit em desenvolvimento). O link usa a URL base configurada (`Produto:UrlBase`), nunca o host da requisição.
- **Rationale**: a Microsoft não recomenda o `SmtpClient` do .NET para código novo; o MailKit é a alternativa indicada. Montar o link com o host da requisição permitiria envenenamento de host (um atacante faria o e-mail apontar para o site dele). A fila com novas tentativas (outbox, E11-01) vai envolver essa mesma porta.
- **Alternatives considered**: `System.Net.Mail.SmtpClient` (sem dependência nova, mas desaconselhado); MailKit 5.0.0 (versão maior publicada há 18 dias).

## R9. Onde fica cada peça

- **Decision**:
  - Application: `Resultado` e `Notificacao` (primeiro uso do Notification Pattern); um caso de uso por classe (`Entrar`, `Sair`, `PedirRecuperacaoDeSenha`, `RedefinirSenha`); as portas `IContasDaEquipe` (o que o Identity faz), `IEnvioDeEmail` e `IEnderecosDoProduto` (monta o link de recuperação). As mensagens de tela ficam nos casos de uso.
  - Infrastructure: `Usuario` e auxiliares, a configuração do Identity, `ContasDaEquipe` (usa `UserManager` e `SignInManager`, devolve resultados sem texto de tela) e `EnvioDeEmailSmtp`. Ganha `FrameworkReference` para `Microsoft.AspNetCore.App`, porque o `SignInManager` mora no ASP.NET Core.
  - Web: controllers finos, views, `EnderecosDoProduto`, configuração do cookie e o ajuste no `ResolucaoDeTenantFilter`.
- **Rationale**: a Web não conhece o `Usuario` nem o `DbContext` (constituição, princípio II); um caso de uso por classe (princípio II); o texto de tela fica fora da Infrastructure.

## R10. Logs de segurança

- **Decision**: eventos 1003 (login com sucesso), 1004 (login recusado), 1005 (conta bloqueada), 1006 (recuperação pedida), 1007 (senha redefinida) e 1008 (sessão encerrada por carimbo vencido), na categoria `SaasEstetica.Seguranca`, com o Id do usuário quando existe e o Id do tenant. Nunca o e-mail nem a senha.
- **Rationale**: FR-015 e regra 6 do AGENTS.

## R11. Conta de demonstração

- **Decision**: o `database/seed/demonstracao.sql` cria `dona@demonstracao.local` no Studio Demonstração **sem senha**. Na primeira vez, quem desenvolve usa "Esqueci a senha" e pega o link no Mailpit.
- **Rationale**: ainda não há cadastro nem convite pela tela. Sem senha no seed, nenhuma credencial entra no repositório (regra 6 do AGENTS) e o fluxo de recuperação é exercitado logo de cara.
- **Alternatives considered**: senha de desenvolvimento fixa no seed (precisaria de uma segunda exceção na regra 6).
