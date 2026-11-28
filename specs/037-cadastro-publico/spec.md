# Feature Specification: Cadastro público do estabelecimento

**Feature Branch**: `feat/37-cadastro-publico`
**Created**: 2026-11-28
**Status**: Draft
**Input**: Card #37 (E02-06): "Como dona de uma estética, quero criar minha conta sozinha, para começar a usar o sistema na hora, sem falar com vendedor." Critérios: formulário com nome do estabelecimento, endereço (slug) sugerido a partir do nome, nome, e-mail, celular e senha da dona; slug único, só com letras minúsculas, números e hífen, com palavras reservadas bloqueadas (painel, plataforma, api…); aceite dos termos e da política registrado com versão e data; tenant em Teste, usuário Dono e assinatura de teste de 14 dias criados numa única transação; e-mail de confirmação enviado e acesso ao painel liberado só depois de confirmar. PRD, seções 5.1, 6.1, 6.2 e jornada J1.

## Clarifications

### Session 2026-11-28

Os pontos em aberto foram resolvidos com o padrão recomendado e ficam aqui para o dono do produto revisar
no PR:

- Q: Os termos de uso e a política de privacidade ainda não existem (card E12-01). O que a dona aceita? → A: Duas páginas públicas provisórias, `/termos` e `/privacidade`, cada uma com versão e data. O texto é um rascunho que diz o essencial (o estabelecimento é controlador dos dados das clientes; a plataforma é operadora) e avisa que está em revisão. Quando o E12-01 publicar a versão revisada, ele pede um aceite novo no próximo login.
- Q: Quando começam os 14 dias de teste? → A: Na hora do cadastro, junto com a criação do estabelecimento, e não na confirmação do e-mail.
- Q: Confirmar o e-mail já abre o painel? → A: Não. O link confirma o e-mail e leva ao login do estabelecimento com o aviso "E-mail confirmado". Assim o link do e-mail não vira uma forma de entrar sem senha, se for encaminhado ou ficar aberto em outro aparelho.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Criar a conta do meu espaço (Priority: P1)

A Carla tem o Studio Bella e quer testar o sistema. Ela abre a página de cadastro, informa o nome do
espaço, vê o endereço sugerido (`studio-bella`), preenche o nome, o e-mail, o celular e uma senha, aceita os
termos e a política e cria a conta. O sistema cria o Studio Bella em teste grátis de 14 dias, a conta dela
como dona e avisa que falta confirmar o e-mail.

**Why this priority**: é a porta de entrada do produto. Sem ela, cada estabelecimento depende de alguém da
plataforma para existir, o que contraria a promessa de começar sozinha e na hora.

**Independent Test**: preencher o formulário com dados válidos cria o estabelecimento em teste, a conta da
dona, a assinatura de teste e os aceites, e mostra a página "Confirme seu e-mail".

**Acceptance Scenarios**:

1. **Given** não existe o endereço `studio-bella`, **When** a Carla preenche tudo certo e cria a conta, **Then** o Studio Bella passa a existir em teste, com fim do teste 14 dias depois, a Carla é a dona e vê que falta confirmar o e-mail.
2. **Given** a Carla digitou "Espaço Lírio & Cia" no nome, **When** olha o campo do endereço, **Then** vê a sugestão `espaco-lirio-cia`, que pode trocar.
3. **Given** a Carla não marcou o aceite dos termos e da política, **When** tenta criar a conta, **Then** vê o pedido para aceitar e nada é criado.
4. **Given** um campo obrigatório está vazio ou inválido (e-mail, celular, senha curta), **When** a Carla envia, **Then** vê o erro no próprio campo, o que ela já digitou continua lá (menos a senha) e nada é criado.
5. **Given** a conta foi criada, **When** alguém consulta os aceites do Studio Bella, **Then** encontra o aceite dos termos e o da política, cada um com a versão e a data e hora do aceite.

---

### User Story 2 - Escolher um endereço válido e livre (Priority: P1)

O endereço vira o link da página pública do espaço (`/studio-bella`), que a dona vai colocar na bio do
Instagram. Ele precisa ser único, simples de digitar e não pode coincidir com páginas do próprio sistema.

**Why this priority**: um endereço repetido mistura dois estabelecimentos, e um endereço igual a uma página do
sistema (`/painel`, `/entrar`) quebra o site. As duas coisas precisam estar certas desde o primeiro cadastro.

**Independent Test**: tentar cadastrar com um endereço já usado, fora do formato ou reservado é recusado com a
mensagem certa e não cria nada.

**Acceptance Scenarios**:

1. **Given** o endereço `studio-bella` já é de outro estabelecimento, **When** a Carla tenta usá-lo, **Then** vê que o endereço já está em uso, com uma dica de como escolher outro, e nada é criado.
2. **Given** a Carla escreve o endereço com letra maiúscula, espaço, acento ou símbolo, **When** envia, **Then** vê que o endereço só aceita letras minúsculas sem acento, números e hífen.
3. **Given** a Carla escolhe `painel`, `plataforma`, `api` ou outra palavra reservada, **When** envia, **Then** vê que esse endereço não está disponível.
4. **Given** duas pessoas tentam criar o mesmo endereço ao mesmo tempo, **When** as duas enviam, **Then** só uma consegue e a outra vê que o endereço já está em uso, sem erro na tela.
5. **Given** a Carla deixou o campo do endereço vazio, **When** envia, **Then** o sistema usa o endereço sugerido a partir do nome do espaço.

---

### User Story 3 - Confirmar o e-mail e entrar no painel (Priority: P1)

Depois do cadastro, a Carla recebe um e-mail com um link de confirmação. Enquanto não confirmar, ela não
entra no painel. Ao abrir o link, o e-mail fica confirmado e ela entra com o e-mail e a senha que criou.

**Why this priority**: o e-mail é o único canal para recuperar a senha e receber os avisos de cobrança.
Confirmar logo no começo evita contas com e-mail errado e cadastros feitos com o e-mail de outra pessoa.

**Independent Test**: depois do cadastro, o login é recusado com o aviso de confirmação; abrir o link do
e-mail confirma a conta e o mesmo login passa a abrir o painel do Studio Bella.

**Acceptance Scenarios**:

1. **Given** a Carla acabou de se cadastrar, **When** abre a caixa de entrada, **Then** encontra o e-mail de confirmação com o link, a validade de 48 horas e o aviso para ignorar se não foi ela.
2. **Given** a Carla ainda não confirmou, **When** entra com o e-mail e a senha certos, **Then** não entra no painel e vê que falta confirmar o e-mail; o sistema manda um link novo para ela.
3. **Given** a Carla ainda não confirmou, **When** tenta entrar com a senha errada, **Then** vê "E-mail ou senha incorretos.", como qualquer senha errada.
4. **Given** a Carla abre o link do e-mail dentro da validade, **When** a página carrega, **Then** o e-mail fica confirmado e ela vai para o login do Studio Bella com o aviso "E-mail confirmado".
5. **Given** o e-mail está confirmado, **When** a Carla entra com o e-mail e a senha, **Then** chega ao painel do Studio Bella.
6. **Given** o link passou de 48 horas ou foi alterado, **When** a Carla o abre, **Then** vê que o link não vale mais e como receber outro (entrando com o e-mail e a senha).

### Edge Cases

- **Mesmo e-mail em outro espaço**: a Carla já é profissional no Espaço Lírio e cadastra o Studio Bella com o mesmo e-mail. O cadastro funciona; as duas contas ficam independentes (spec 040).
- **Falha no meio do cadastro**: se qualquer parte da criação falhar (estabelecimento, conta, assinatura ou aceites), nada fica gravado e a Carla pode tentar de novo com o mesmo endereço.
- **Falha no envio do e-mail**: o cadastro já foi gravado e continua valendo; a Carla vê a página "Confirme seu e-mail" e consegue receber outro link entrando com o e-mail e a senha. A falha vai para o log.
- **Pedidos repetidos de link**: o login de uma conta sem confirmação manda no máximo um link a cada 5 minutos, para que ninguém use o sistema para encher a caixa de outra pessoa.
- **Muitos cadastros do mesmo lugar**: mais de 5 cadastros por hora do mesmo endereço de rede são recusados com "Muitas tentativas. Tente de novo mais tarde.". O CAPTCHA fica para o card E10-06.
- **Esqueci a senha antes de confirmar**: a Carla esquece a senha antes de confirmar e usa "Esqueci a senha". Criar a senha nova pelo link também confirma o e-mail, porque prova que ela recebe as mensagens daquele endereço.
- **Link de confirmação usado de novo**: abrir de novo um link válido de uma conta já confirmada mostra o mesmo aviso "E-mail confirmado", sem erro.
- **Link de confirmação de outro espaço**: o link do Studio Bella aberto com o endereço de outro estabelecimento não confirma nada e mostra que o link não vale.
- **Espaços nas pontas e maiúsculas no e-mail**: são tratados como o mesmo e-mail, como no login.
- **Nome do espaço sem letras ou números** (por exemplo, "✨✨"): não há sugestão de endereço, e a Carla precisa escrever um.
- **Formulário enviado de outro site**: é recusado.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O sistema MUST oferecer uma página pública de cadastro, fora do endereço de qualquer estabelecimento, que pede: nome do estabelecimento, endereço (slug), nome da dona, e-mail, celular, senha e o aceite dos termos de uso e da política de privacidade. A página de entrada geral e a página inicial do produto MUST ter um link para ela.
- **FR-002**: Ao digitar o nome do estabelecimento, a página MUST sugerir o endereço: letras minúsculas sem acento, números e hífen no lugar de espaços e símbolos, sem hífen repetido nem nas pontas. A dona MUST poder trocar a sugestão. Se o endereço chegar vazio, o sistema MUST usar a sugestão feita a partir do nome.
- **FR-003**: O endereço MUST ter de 3 a 60 caracteres, só com letras minúsculas sem acento, números e hífen entre eles, e MUST ser único entre todos os estabelecimentos.
- **FR-004**: O endereço MUST NOT ser uma palavra reservada. A lista MUST incluir `painel`, `plataforma` e `api` e todo primeiro trecho de caminho que o próprio sistema usa (páginas, arquivos estáticos e as rotas previstas no backlog, como `entrar`, `cadastro`, `termos`, `privacidade`, `webhooks` e `conta`).
- **FR-005**: Nome do estabelecimento (até 120 caracteres) e nome da dona (até 100 caracteres) MUST ser obrigatórios.
- **FR-006**: O e-mail MUST ter formato válido. O celular MUST ser um celular brasileiro com DDD (11 dígitos, aceitando máscara e o +55 na frente) e MUST ser guardado num formato único (+55DDNNNNNNNNN).
- **FR-007**: A senha MUST seguir a mesma regra do login: pelo menos 8 caracteres e diferente do e-mail.
- **FR-008**: O aceite MUST ser uma caixa desmarcada, com links para os termos e para a política. Sem o aceite, o cadastro MUST ser recusado.
- **FR-009**: O sistema MUST registrar um aceite para os termos e outro para a política, cada um com a conta que aceitou, a versão do documento e a data e hora do aceite.
- **FR-010**: Os termos de uso e a política de privacidade MUST ter páginas públicas, cada uma mostrando a versão e a data. O texto provisório MUST deixar claro que o estabelecimento é controlador dos dados das clientes, que a plataforma é operadora desses dados, e que o texto está em revisão.
- **FR-011**: Um cadastro aceito MUST criar, numa única operação que grava tudo ou nada: o estabelecimento com status Teste, a conta da dona com papel Dono e e-mail ainda não confirmado, a assinatura em teste com fim 14 dias depois do cadastro e os dois aceites.
- **FR-012**: Dois cadastros simultâneos com o mesmo endereço MUST resultar em um estabelecimento só; o outro cadastro MUST receber a mensagem de endereço em uso.
- **FR-013**: Depois de gravar o cadastro, o sistema MUST enviar à dona um e-mail com o link de confirmação, que vale por 48 horas. A falha no envio MUST NOT desfazer o cadastro.
- **FR-014**: Depois do cadastro, a dona MUST ver uma página que pede para confirmar o e-mail, mostra para qual endereço o link foi e explica o que fazer se o e-mail não chegar.
- **FR-015**: Uma conta com e-mail não confirmado MUST NOT entrar no painel. Com a senha certa, a tela MUST dizer que falta confirmar o e-mail, e o sistema MUST mandar um link novo, no máximo um a cada 5 minutos por conta. Com a senha errada, a resposta MUST ser a mesma de qualquer senha errada, e a tentativa MUST contar para o bloqueio.
- **FR-016**: O link de confirmação MUST confirmar o e-mail e levar ao login do estabelecimento com o aviso "E-mail confirmado". Ele MUST NOT abrir uma sessão. Um link vencido, alterado ou aberto em outro estabelecimento MUST mostrar que não vale e como pedir outro.
- **FR-017**: Criar uma senha nova pelo link de recuperação MUST também confirmar o e-mail da conta.
- **FR-018**: O envio do formulário de cadastro MUST ser limitado a 5 por hora por endereço de rede, com a mensagem "Muitas tentativas. Tente de novo mais tarde.".
- **FR-019**: Cadastro criado, e-mail confirmado e login recusado por falta de confirmação MUST ir para o log de segurança só com ids, sem e-mail, celular ou senha.
- **FR-020**: Os formulários desta feature MUST recusar envios que não venham das páginas do próprio sistema.

### Key Entities *(include if feature involves data)*

- **Estabelecimento**: já existe no catálogo (card E02-01). O cadastro o cria com nome, endereço único e status Teste.
- **Conta da dona**: conta da equipe (spec 040) com papel Dono. Ganha o nome da pessoa, o celular e a situação do e-mail (confirmado ou não). Guarda quando o último link de confirmação foi enviado, para limitar os reenvios.
- **Assinatura**: uma por estabelecimento. Nasce em teste grátis, com a data de início e a de fim do teste (14 dias depois). Plano, cobrança e conversão chegam nos cards E04-01, E04-02 e E04-07.
- **Aceite de documento**: registro de que uma conta aceitou uma versão dos termos de uso ou da política de privacidade, com data e hora. Pertence ao estabelecimento.
- **Documento legal**: termos de uso e política de privacidade, cada um com versão e data. Por enquanto existe só a versão provisória; o versionamento completo é do card E12-01.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Uma dona preenche o cadastro no celular e chega à página "Confirme seu e-mail" em menos de 3 minutos.
- **SC-002**: Em 100% dos cadastros aceitos existem o estabelecimento, a conta da dona, a assinatura de teste e os dois aceites; em 100% dos cadastros que falham não sobra nenhum deles.
- **SC-003**: Nenhuma conta com e-mail não confirmado abre o painel.
- **SC-004**: Nenhum estabelecimento fica com endereço repetido, fora do formato ou igual a um caminho do sistema, nem quando dois cadastros chegam ao mesmo tempo.
- **SC-005**: A resposta do login para uma conta não confirmada só fica diferente da resposta de uma senha errada quando a senha está certa, de modo que ninguém descobre por ela quem tem cadastro.
- **SC-006**: As páginas de cadastro, de confirmação e dos documentos funcionam no celular e passam no contraste AA, como o resto do produto.

## Assumptions

- O cadastro é da dona do estabelecimento. A equipe entra por convite (E03-03) e a cliente final tem o cadastro dela (E10-03).
- Depois do primeiro login, a dona vê a página inicial mínima do painel. O assistente de configuração (dados do espaço, horários, serviços e equipe) é do card E02-07.
- O fuso do estabelecimento nasce como o padrão (`America/Sao_Paulo`); a dona muda nos dados do espaço (E02-07 ou E05-01).
- O teste grátis é de 14 dias corridos a partir do cadastro. O limite de 3 profissionais no teste e o que acontece quando o teste vence ficam nos cards E04-05 e E04-07.
- O e-mail de confirmação sai na hora, pelo SMTP configurado (Mailpit em desenvolvimento), como o de recuperação de senha. A fila com novas tentativas é do card E11-01.
- Um cadastro que nunca é confirmado continua ocupando o endereço. Liberar o endereço de cadastros não confirmados depois de alguns dias pede uma rotina agendada e fica para um card novo.
- O limite por endereço de rede é uma proteção mínima. CAPTCHA e limites para o restante das páginas públicas ficam no card E10-06.
- O celular é guardado, mas não é confirmado: a confirmação por SMS ou WhatsApp não faz parte do MVP.
- Não há opção de receber comunicação de marketing neste cadastro; quando houver, ela será um consentimento separado, como o PRD já pede para as clientes (seção 6.7).
