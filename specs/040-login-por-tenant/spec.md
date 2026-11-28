# Feature Specification: Login, logout e recuperação de senha por estabelecimento

**Feature Branch**: `feat/40-login-por-tenant`
**Created**: 2026-11-28
**Status**: Draft
**Input**: Card #40 (E03-01): "Como usuária do sistema, quero entrar com e-mail e senha e recuperar a senha se esquecer, para acessar com segurança." Critérios: usuário pertence a um estabelecimento, com e-mail único dentro dele; o mesmo e-mail pode existir em estabelecimentos diferentes; bloqueio de 15 minutos após 5 tentativas erradas; recuperação de senha por link com validade de 1 hora; cookies seguros. PRD, seção 6.2.

## Clarifications

### Session 2026-11-28

- Q: Como a pessoa da equipe indica em qual estabelecimento está entrando, se o mesmo e-mail pode ter conta em vários? → A: Pelo endereço do estabelecimento na URL do login (`/{endereço}/painel/entrar`), com o nome e o logo dele; uma página geral `/entrar` pergunta o endereço e encaminha. A recuperação de senha também parte do login do estabelecimento.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Entrar e sair do painel do meu estabelecimento (Priority: P1)

A dona, a recepcionista ou a profissional informa o e-mail e a senha e entra no painel do estabelecimento
em que trabalha. Depois de entrar, tudo o que ela vê é daquele estabelecimento. Quando termina, ela sai,
e quem pegar o celular em seguida precisa entrar de novo.

**Why this priority**: sem isso nenhuma tela do painel (agenda, clientes, serviços) pode existir com
segurança. É o primeiro passo do M1.

**Independent Test**: com um estabelecimento e uma pessoa da equipe cadastrados, entrar com e-mail e
senha certos leva ao painel daquele estabelecimento; sair encerra a sessão e o painel volta a pedir login.

**Acceptance Scenarios**:

1. **Given** a Ana tem conta no Studio Bella com a senha certa, **When** ela entra pelo Studio Bella, **Then** ela chega ao painel do Studio Bella.
2. **Given** a Ana está no painel, **When** ela sai, **Then** a sessão termina e abrir uma página do painel leva de volta ao login.
3. **Given** alguém não entrou, **When** tenta abrir uma página do painel, **Then** é levado ao login e, depois de entrar, volta para a página que tentou abrir.
4. **Given** a Ana erra a senha, **When** tenta entrar, **Then** vê "E-mail ou senha incorretos." sem saber qual dos dois errou.

---

### User Story 2 - Recuperar a senha esquecida (Priority: P1)

Quem esqueceu a senha pede a recuperação informando o e-mail, recebe um link por e-mail e define uma senha
nova. O link vale por 1 hora e funciona uma vez só.

**Why this priority**: sem recuperação, cada senha esquecida vira chamado de suporte e a dona fica sem
agenda até alguém resolver.

**Independent Test**: pedir a recuperação de uma conta existente gera um e-mail com link; o link permite
definir uma senha nova, que passa a funcionar no login; a senha antiga deixa de funcionar.

**Acceptance Scenarios**:

1. **Given** a Ana tem conta no Studio Bella, **When** pede a recuperação com o e-mail dela, **Then** recebe um e-mail com link para criar uma senha nova.
2. **Given** alguém pede a recuperação de um e-mail que não tem conta, **When** envia o pedido, **Then** vê a mesma mensagem de quem tem conta ("Se o e-mail estiver cadastrado, você vai receber um link") e nenhum e-mail é enviado.
3. **Given** o link foi enviado há mais de 1 hora, **When** a Ana abre o link, **Then** vê que o link expirou e pode pedir outro.
4. **Given** a Ana já usou o link para trocar a senha, **When** abre o mesmo link de novo, **Then** ele não funciona mais.
5. **Given** a Ana trocou a senha, **When** tenta entrar com a senha antiga, **Then** não consegue; com a nova, consegue.

---

### User Story 3 - Bloqueio depois de tentativas erradas (Priority: P2)

Depois de 5 senhas erradas seguidas, a conta fica bloqueada por 15 minutos, mesmo que a sexta tentativa
seja com a senha certa. Isso dificulta que alguém descubra a senha tentando várias vezes.

**Why this priority**: protege os dados das clientes (LGPD), mas o produto funciona sem ele por alguns dias;
por isso vem depois de entrar e recuperar a senha.

**Independent Test**: errar a senha 5 vezes bloqueia a conta; a senha certa é recusada durante o bloqueio
e volta a funcionar depois de 15 minutos.

**Acceptance Scenarios**:

1. **Given** a Ana errou a senha 4 vezes, **When** erra a quinta, **Then** vê que o acesso está bloqueado por 15 minutos.
2. **Given** a conta da Ana está bloqueada, **When** ela tenta com a senha certa, **Then** continua bloqueada.
3. **Given** se passaram 15 minutos do bloqueio, **When** a Ana entra com a senha certa, **Then** entra normalmente.
4. **Given** a Ana errou a senha 3 vezes, **When** acerta na quarta, **Then** entra e a contagem de erros volta a zero.

---

### User Story 4 - Mesmo e-mail em estabelecimentos diferentes (Priority: P2)

A Ana trabalha no Studio Bella e, nos fins de semana, no Espaço Lírio. Ela tem uma conta em cada um, com o
mesmo e-mail e senhas que podem ser diferentes. Cada conta é independente: entrar numa não dá acesso à outra.

**Why this priority**: é comum profissional autônoma atender em mais de um espaço (PRD, seção 6.2), mas o
produto funciona com uma conta por pessoa no início do piloto.

**Independent Test**: com a mesma Ana cadastrada em dois estabelecimentos, entrar por um deles mostra só os
dados dele; trocar a senha numa conta não muda a outra; o bloqueio de uma não bloqueia a outra.

**Acceptance Scenarios**:

1. **Given** a Ana tem conta no Studio Bella e no Espaço Lírio, **When** entra pelo Espaço Lírio, **Then** só vê o painel do Espaço Lírio.
2. **Given** a Ana trocou a senha do Studio Bella, **When** entra pelo Espaço Lírio, **Then** a senha do Espaço Lírio continua a mesma.
3. **Given** a conta da Ana no Studio Bella está bloqueada, **When** ela entra pelo Espaço Lírio, **Then** entra normalmente.
4. **Given** já existe uma conta com o e-mail da Ana no Studio Bella, **When** alguém tenta criar outra conta com o mesmo e-mail no Studio Bella, **Then** o cadastro é recusado.

### Edge Cases

- O estabelecimento está suspenso ou cancelado: a pessoa da equipe não consegue entrar (o bloqueio por inadimplência em si é do card E04-06; aqui basta não abrir o painel de um estabelecimento suspenso ou cancelado).
- A pessoa entra pelo estabelecimento errado (tem conta em outro): vê "E-mail ou senha incorretos.", igual a uma senha errada.
- Vários pedidos de recuperação seguidos: os links pendentes valem até o primeiro ser usado. Pedir um link novo não derruba as sessões abertas, senão bastaria pedir recuperações seguidas para tirar alguém do painel.
- O e-mail é digitado com letras maiúsculas ou espaços nas pontas: é tratado como o mesmo e-mail.
- A sessão está aberta e a senha é trocada (pela recuperação): as outras sessões abertas daquela conta deixam de valer.
- A conta está bloqueada e a pessoa redefine a senha pelo link: o bloqueio sai na hora, porque ela acabou de provar que é dona do e-mail.
- O formulário de login é enviado sem passar pela página do sistema (ataque de outro site): é recusado.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Toda conta da equipe MUST pertencer a exatamente um estabelecimento, e o e-mail MUST ser único dentro dele.
- **FR-002**: O mesmo e-mail MUST poder ter contas em estabelecimentos diferentes, com senha, bloqueio e sessão independentes.
- **FR-003**: Cada estabelecimento MUST ter a própria página de login, no endereço dele (por exemplo, `/studio-bella/painel/entrar`), com o nome e o logo do estabelecimento. Uma página geral de entrada MUST perguntar o endereço do espaço e encaminhar para o login dele; endereço que não existe MUST mostrar "Não encontramos esse endereço." sem revelar mais nada.
- **FR-004**: O sistema MUST permitir entrar com e-mail e senha e, ao entrar, MUST abrir o painel do estabelecimento daquela conta, e só dele.
- **FR-005**: Login com e-mail ou senha errados MUST mostrar a mesma mensagem, sem revelar se o e-mail existe.
- **FR-006**: O sistema MUST bloquear a conta por 15 minutos depois de 5 tentativas erradas seguidas, e a contagem MUST zerar depois de um login certo.
- **FR-007**: O sistema MUST permitir sair, encerrando a sessão naquele aparelho.
- **FR-008**: Páginas do painel MUST exigir login; quem não entrou MUST ser levado ao login e, depois de entrar, de volta à página que tentou abrir (só para páginas do próprio sistema).
- **FR-009**: O sistema MUST permitir pedir a recuperação de senha pelo e-mail, a partir do login do estabelecimento, e MUST responder com a mesma mensagem exista ou não a conta naquele estabelecimento.
- **FR-010**: O link de recuperação MUST valer por 1 hora e MUST funcionar uma vez só: quando a senha é trocada, por qualquer link ou outro meio, todos os links pendentes daquela conta perdem a validade.
- **FR-011**: Trocar a senha MUST encerrar as outras sessões abertas daquela conta.
- **FR-012**: A senha MUST ter pelo menos 8 caracteres e MUST ser diferente do e-mail; não há exigência de símbolo, número ou letra maiúscula.
- **FR-013**: A sessão MUST ficar num cookie que scripts da página não conseguem ler, que só trafega por conexão segura e que não é enviado em requisições vindas de outros sites (exceto navegação normal por link).
- **FR-014**: Todo formulário desta feature MUST recusar envios que não venham das páginas do próprio sistema.
- **FR-015**: Logins com sucesso, falhas, bloqueios e pedidos de recuperação MUST ir para o log de segurança, sem senha e sem o e-mail em texto aberto.
- **FR-016**: Um estabelecimento suspenso ou cancelado MUST NOT abrir o painel, mesmo com e-mail e senha certos.

### Key Entities *(include if feature involves data)*

- **Conta da equipe**: pessoa que usa o painel de um estabelecimento. Pertence a um estabelecimento; tem e-mail (único dentro dele), senha (guardada de forma irreversível), contagem de tentativas erradas e fim do bloqueio, se houver. Os papéis (dona, recepção, profissional) chegam no card E03-02.
- **Pedido de recuperação de senha**: link de uso único, ligado a uma conta, com validade de 1 hora.
- **Estabelecimento**: já existe no catálogo de tenants (card E02-01); a conta aponta para ele.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Uma pessoa da equipe entra no painel em menos de 30 segundos, do momento em que abre a página de login.
- **SC-002**: Quem esqueceu a senha consegue definir uma nova e entrar em menos de 3 minutos, sem falar com o suporte.
- **SC-003**: Em nenhum teste uma conta acessa dados de um estabelecimento que não é o dela, incluindo quem tem o mesmo e-mail em dois estabelecimentos.
- **SC-004**: Nenhuma resposta do login ou da recuperação permite descobrir se um e-mail tem conta.
- **SC-005**: Depois de 5 tentativas erradas, 100% das tentativas seguintes são recusadas pelos 15 minutos seguintes.
- **SC-006**: As telas de login e recuperação funcionam no celular e passam no contraste AA, como o resto do produto.

## Assumptions

- Esta feature cobre só a equipe dos estabelecimentos (dona, recepção, profissional). O login da cliente final é do card E10-03, e o do admin da plataforma entra com o painel da plataforma (E02-08).
- Ainda não há como criar contas pela tela: o cadastro do estabelecimento (E02-06) e o convite da equipe (E03-03) vêm depois. Até lá, o seed local cria uma conta de demonstração no Studio Demonstração, sem senha; quem desenvolve cria a senha pelo "Esqueci a senha".
- A confirmação de e-mail obrigatória entra com o cadastro do estabelecimento (E02-06); aqui a conta já existe confirmada.
- O e-mail de recuperação é enviado na hora, pelo SMTP configurado (Mailpit em desenvolvimento). A fila de envio com novas tentativas (outbox) é do card E11-01 e vai assumir esse envio depois.
- Sessão: sem marcar "Manter conectada", a sessão termina ao fechar o navegador; marcando, dura 14 dias e se renova com o uso. A opção vem desmarcada.
- Verificação em duas etapas é do card E03-04. Limite de tentativas por IP nas páginas públicas é do E10-06; o bloqueio por conta deste card não depende dele.
- O painel ainda não tem páginas de verdade; esta feature entrega uma página inicial do painel mínima, só para provar que o login leva ao estabelecimento certo.
