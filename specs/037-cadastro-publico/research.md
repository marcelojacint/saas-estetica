# Research: Cadastro público do estabelecimento

Decisões técnicas do plano. Cada uma diz o que foi escolhido, por quê e o que ficou de fora.

## R1. Como o cadastro descobre o tenant

- **Decision**: o tenant é o próprio estabelecimento que o cadastro cria. O `Tenant` ganha o Id (Guid v7) na aplicação, antes de ir para o banco. A porta `ICadastroDeEstabelecimentos` (Infrastructure) abre um escopo de DI próprio e, nele, define o tenant novo por uma interface da Application, `IDefinicaoDoTenant`, que a `TenantDaRequisicao` da Web implementa (é o `Definir` que o filtro já usa). Só depois resolve o `SaasEsteticaDbContext` e o `UserManager` desse escopo e abre a transação. A conexão aberta pela transação grava o tenant novo na sessão do banco (`SessaoDoTenantInterceptor`), e daí em diante o `TenantInterceptor` preenche o `TenantId` e a RLS confere cada linha.
- **Rationale**: as três barreiras continuam valendo sem exceção. O escopo próprio impede que o tenant recém-criado "vaze" para o resto da requisição do cadastro, que continua sem tenant, e um cadastro que falha não deixa a requisição presa a um tenant que não existe. A `TenantDaRequisicao` já recusa um segundo `Definir`, então a interface nova não troca o tenant de uma requisição que já tem um.
- **Alternatives considered**: gravar com o acesso da Plataforma (seria abrir a RLS numa página pública); criar o `DbContext` à mão com um `TenantFixo` (o `UserManager` e os validadores do Identity ficariam de fora); definir o tenant na própria requisição (deixaria a requisição com um tenant que pode não existir, se o cadastro falhar).

## R2. Tudo ou nada

- **Decision**: uma transação explícita (`Database.BeginTransactionAsync`) no contexto do escopo do cadastro. Ordem: `Tenants` (o catálogo é global, sem RLS), `Usuarios` pelo `UserManager.CreateAsync` (que grava no mesmo contexto e, portanto, na mesma transação), depois `Assinaturas` e `AceitesDeDocumentos` num `SaveChanges`. O commit só acontece no fim. A senha é validada pelos validadores do Identity antes de abrir a transação, para que senha fora da regra não chegue a criar nada.
- **Rationale**: a chave estrangeira de `TenantId` para `Tenants` (ADR 0005) exige o tenant gravado antes dos dados dele, e a transação garante que nada fica pela metade (FR-011). O teste força a falha no último passo com um trigger no banco de teste e confere que nada sobrou.
- **Alternatives considered**: `TransactionScope` (desnecessário com um contexto só e pior com código assíncrono); gravar tudo num `SaveChanges` só (o `UserManager` grava sozinho e não deixa juntar a conta com o resto).

## R3. Corrida pelo mesmo endereço

- **Decision**: o caso de uso confere se o endereço está livre antes de gravar, para dar a mensagem certa no caso comum. A garantia é do índice único de `Tenants.Slug`: na corrida, o segundo `INSERT` espera o primeiro terminar e falha com o erro 2601. A porta pega esse erro (`DbUpdateException` com `SqlException` 2601 ou 2627 no índice do slug), desfaz a transação e devolve "endereço em uso".
- **Rationale**: só o banco vê as duas transações ao mesmo tempo. O teste dispara dois cadastros simultâneos e confere que exatamente um estabelecimento existe e que a outra resposta é a mensagem de endereço em uso, sem erro 500.
- **Alternatives considered**: lock de aplicação (não funciona com mais de uma instância); `SERIALIZABLE` na consulta (mais bloqueio para o mesmo resultado).

## R4. Regras do endereço e palavras reservadas

- **Decision**: classe `EnderecoDoEstabelecimento` no Domain com `Sugerir(nome)`, `Validar(endereco)` e a lista `Reservados`. Formato: 3 a 60 caracteres, `[a-z0-9]` com hífen só entre eles. A sugestão tira os acentos (decomposição Unicode, sem as marcas), passa para minúsculas, troca o que não é letra ou número por hífen, junta hífens repetidos, tira os das pontas e corta em 60. A lista reservada junta o que o sistema usa hoje (`painel`, `plataforma`, `entrar`, `cadastro`, `termos`, `privacidade`, `guia`, `erro`, `home`, `css`, `js`, `img`, `lib`, `fontes`) com o que o backlog e o mercado já preveem (`api`, `webhooks`, `conta`, `admin`, `ajuda`, `suporte`, `planos`, `precos`, `blog`, `app`, `www`, `login`, `sair`, `status` e afins). Um teste de integração lê as rotas registradas na aplicação e as pastas da raiz do `wwwroot` e falha se algum primeiro trecho de caminho não estiver na lista.
- **Rationale**: é regra de negócio (FR-003, FR-004), testável sem banco. O teste das rotas impede que uma página nova (por exemplo, `/precos`) colida com o endereço de um estabelecimento sem ninguém perceber. Os endereços que já existem continuam valendo: a regra vale para cadastros novos.
- **Alternatives considered**: deixar a lista só no `SlugRouteConstraint` (a rota não sabe o que é reservado e o cadastro precisaria repetir a regra); bloquear por prefixo (`api-*`), que recusaria nomes legítimos como `apice-estetica`.

## R5. Sugestão do endereço enquanto a dona digita

- **Decision**: um script pequeno (`wwwroot/js/cadastro.js`) aplica a mesma regra da sugestão no campo do endereço enquanto a dona digita o nome, até ela editar o endereço por conta própria. Sem JavaScript, o campo fica vazio e o servidor usa a sugestão (FR-002). O servidor é quem decide: o script só preenche o campo.
- **Rationale**: a dona vê na hora como vai ficar o link da bio, sem ida ao servidor. A regra duplicada é curta, e o servidor valida tudo de novo.
- **Alternatives considered**: consulta ao servidor a cada tecla para sugerir e dizer se está livre (mais código, e uma forma fácil de varrer os endereços existentes); sugestão só depois do envio (a dona não vê o endereço antes de criar a conta).

## R6. Confirmação do e-mail

- **Decision**:
  - Conta nova da dona nasce com `EmailConfirmed = false`. O construtor do `Usuario` deixa de confirmar sozinho; contas de teste e do seed confirmam de forma explícita.
  - Token de confirmação num provedor próprio (`ConfirmacaoDeEmailTokenProvider`, um `DataProtectorTokenProvider` com opções próprias e validade de 48 horas), registrado como `Tokens.EmailConfirmationTokenProvider`. O de recuperação continua com 1 hora.
  - O login troca o `PasswordSignInAsync` por `CheckPasswordSignInAsync` (confere a senha e conta o erro para o bloqueio) seguido de `SignInAsync`. Com a senha certa e o e-mail sem confirmação, não abre sessão e devolve `EmailNaoConfirmado`. O `RequireConfirmedEmail` do Identity fica desligado, porque ele recusa antes de conferir a senha e revelaria quem tem conta (SC-005).
  - Reenvio: no `EmailNaoConfirmado`, o caso de uso `Entrar` pede um token novo; a porta só gera se a última confirmação saiu há mais de 5 minutos (`Usuarios.ConfirmacaoDeEmailEnviadaEm`, gravada a cada envio).
  - `GET /{slug}/painel/confirmar-email?usuario=&token=` chama `ConfirmEmailAsync` e redireciona para o login com o aviso. Não abre sessão.
- **Rationale**: o token do Identity é assinado, carrega o Id, o propósito e o carimbo de segurança, e não precisa de tabela. Confirmar o e-mail não troca o carimbo, então abrir o link de novo dentro da validade só repete o aviso (caso de borda da spec). O link aberto em outro estabelecimento não acha a conta (filtro e RLS) e é recusado.
- **Alternatives considered**: link que já abre a sessão (transforma o e-mail encaminhado em acesso ao painel); confirmação por código de 6 dígitos (mais um campo e mais uma tela para a dona, sem ganho no MVP).

## R7. Redefinir a senha também confirma o e-mail

- **Decision**: `ContasDaEquipe.RedefinirSenhaAsync`, depois de trocar a senha, marca `EmailConfirmed = true` se ainda não estava.
- **Rationale**: o link de recuperação só chega a quem lê aquela caixa de entrada, a mesma prova que a confirmação pede (caso de borda da spec). Sem isso, a dona que esquece a senha antes de confirmar troca a senha e continua sem entrar.

## R8. Limite de cadastros por IP

- **Decision**: limitador embutido do ASP.NET Core (`AddRateLimiter`), política `cadastro` com janela fixa por `RemoteIpAddress`: 5 envios por hora, valores na seção `LimiteDeCadastros` do appsettings. Vale só para o `POST /cadastro` (`[EnableRateLimiting]`). A recusa devolve 429, e a página de erro mostra "Muitas tentativas. Tente de novo mais tarde.". Nos testes, o limite sobe para não atrapalhar os outros cenários, e um teste próprio usa um limite baixo.
- **Rationale**: é o mínimo que a constituição pede para página pública que cria dados e envia e-mail. Não precisa de pacote novo.
- **Riscos**: atrás do proxy do App Service, o IP da requisição precisa vir do `X-Forwarded-For`. Sem os forwarded headers ligados no deploy, todos os cadastros dividiriam o mesmo limite. O card de deploy precisa ligar o `ForwardedHeaders` (fica anotado no PR). O contador é por instância, o que basta para o piloto.
- **Alternatives considered**: CAPTCHA (é do E10-06); limite por e-mail (o abuso que importa é criar muitos estabelecimentos, não um e-mail só).

## R9. Falha no envio do e-mail

- **Decision**: `IEnvioDeEmail` passa a avisar falha de entrega com `FalhaNoEnvioDeEmailException` (Application). O `EnvioDeEmailSmtp` embrulha os erros do MailKit e de rede nela e registra a falha no log, sem o endereço. O cadastro trata essa exceção: a dona vê a página "Confirme seu e-mail" normalmente e recebe outro link quando entrar com o e-mail e a senha. Cancelamento e outras exceções continuam subindo.
- **Rationale**: o cadastro já foi gravado quando o e-mail sai (FR-013). Mostrar erro faria a dona tentar de novo e esbarrar em "endereço em uso". A recuperação de senha continua igual: lá, a falha aparece como erro, porque não há nada gravado a preservar.
- **Alternatives considered**: enviar dentro da transação (um SMTP lento seguraria os bloqueios do banco, e um e-mail enviado não volta atrás se o commit falhar); outbox (é do E11-01).

## R10. Termos e política provisórios

- **Decision**: `DocumentosLegais` (Application) guarda a versão e a data vigentes de cada documento (`0.1`, 28/11/2026). As páginas `/termos` e `/privacidade` (Web) mostram o texto provisório, a versão e a data, mais um aviso de que o texto está em revisão jurídica. O cadastro grava um `AceiteDeDocumento` para cada documento, com a versão vigente.
- **Rationale**: o E12-01 vai tirar as versões do código e levá-las para o banco, com a data de vigência e o novo aceite no login. Os aceites gravados agora já têm o formato que ele precisa (documento, versão, data e conta).
- **Alternatives considered**: esperar o E12-01 (bloqueia o M0 por causa de um texto); um aceite só para os dois documentos (o E12-01 versiona cada um separado).

## R11. Celular

- **Decision**: `Celular.Normalizar` no Domain. Tira tudo que não é dígito; com 13 dígitos começando por 55, tira o 55; exige 11 dígitos, DDD de 11 a 99 sem zero e o número começando por 9. Guarda `+55DDNNNNNNNNN` em `Usuarios.PhoneNumber` (coluna do Identity), com `PhoneNumberConfirmed = false`.
- **Rationale**: o mesmo formato vai servir para reconhecer a cliente pelo celular (E10-03) e para o WhatsApp (fase 2). A coluna do Identity já existe e é o lugar natural do telefone da conta.
- **Alternatives considered**: biblioteca de telefones (libphonenumber), que é pesada para validar só celular brasileiro; aceitar fixo (a dona é contatada por WhatsApp).

## R12. Assinatura mínima

- **Decision**: entidade `Assinatura` no Domain (`ITenantOwned`), uma por estabelecimento (índice único em `TenantId`), criada por `Assinatura.IniciarTeste(agora)` com `Situacao = EmTeste`, `TesteComecaEm = agora` e `TesteTerminaEm = agora + 14 dias`. Plano, ciclo, valor e o id da assinatura no Asaas chegam nos cards E04-01 e E04-02.
- **Rationale**: o card pede a assinatura de teste no cadastro, e o E04-07 precisa saber quando o teste vence. Um modelo mínimo agora evita inventar campos de cobrança antes dos cards deles.
- **Alternatives considered**: guardar o fim do teste no `Tenant` (mistura catálogo com cobrança, e a assinatura viria depois de qualquer jeito, como o ADR 0005 prevê).

## R13. Nome da dona e e-mail

- **Decision**: coluna `Nome` (`nvarchar(100)`, obrigatória) em `Usuarios`. A migration preenche as contas que já existem com texto vazio e tira o valor padrão em seguida, como foi feito com `Papel`. O e-mail é validado no caso de uso (`MailAddress.TryCreate`, com domínio que tenha ponto) e de novo pelo Identity.
- **Rationale**: a dona e a equipe aparecem pelo nome no painel e nos e-mails. O convite da equipe (E03-03) também vai pedir o nome.

## R14. Seed de demonstração

- **Decision**: a dona do Studio Demonstração ganha nome, e o seed passa a criar a assinatura em teste do Studio Demonstração.
- **Rationale**: o seed precisa continuar rodando depois da migration (a coluna `Nome` é obrigatória), e o E04-07 vai precisar de uma assinatura para mostrar a faixa de dias restantes.
