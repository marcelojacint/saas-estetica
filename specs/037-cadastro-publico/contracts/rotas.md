# Contrato das rotas: cadastro público

Páginas MVC (HTML). Todo `POST` exige o token antiforgery. Mensagens em pt-BR, como na spec.

| Método e rota | Área | Tenant vem de | Resposta |
|---|---|---|---|
| `GET /cadastro` | (nenhuma) | Nenhum | Formulário "Crie a conta do seu espaço" |
| `POST /cadastro` (`NomeDoEstabelecimento`, `Endereco`, `Nome`, `Email`, `Celular`, `Senha`, `Aceite`) | (nenhuma) | Nenhum (o cadastro cria o tenant num escopo próprio) | Sucesso: 302 para `/cadastro/confirme-seu-email`. Regra violada: 200 com o erro no campo e os dados preenchidos, menos a senha. Mais de 5 envios na hora pelo mesmo IP: 429 com "Muitas tentativas. Tente de novo mais tarde." |
| `GET /cadastro/confirme-seu-email` | (nenhuma) | Nenhum | "Confirme seu e-mail", com o endereço para onde o link foi (lido do TempData; sem ele, um texto sem o endereço) |
| `GET /termos` | (nenhuma) | Nenhum | Termos de uso, com versão e data |
| `GET /privacidade` | (nenhuma) | Nenhum | Política de privacidade, com versão e data |
| `GET /{slug}/painel/confirmar-email?usuario={id}&token={token}` | Publico | Slug | Link válido: 302 para `/{slug}/painel/entrar` com o aviso "E-mail confirmado. Entre com o seu e-mail e a sua senha.". Link vencido, alterado ou de outro estabelecimento: 200 com "Este link de confirmação não vale mais. Entre com o seu e-mail e a sua senha para receber outro." |
| `POST /{slug}/painel/entrar` | Publico | Slug | Muda só para conta sem confirmação: com a senha certa, 200 com "Falta confirmar o seu e-mail. Enviamos um link para você, que vale por 48 horas. Se não encontrar, veja a caixa de spam." e um link novo (no máximo um a cada 5 minutos); com a senha errada, a resposta de sempre ("E-mail ou senha incorretos.") |

## Mensagens dos campos do cadastro

| Campo | Situação | Mensagem |
|---|---|---|
| `NomeDoEstabelecimento` | Vazio | "Informe o nome do seu espaço." |
| `NomeDoEstabelecimento` | Mais de 120 caracteres | "Use até 120 caracteres." |
| `Endereco` | Vazio e sem sugestão possível | "Escolha o endereço da sua página." |
| `Endereco` | Fora do formato | "Use só letras minúsculas sem acento, números e hífen." |
| `Endereco` | Menos de 3 ou mais de 60 caracteres | "O endereço precisa ter de 3 a 60 caracteres." |
| `Endereco` | Reservado | "Esse endereço não está disponível. Escolha outro." |
| `Endereco` | Em uso | "Esse endereço já está em uso. Experimente acrescentar o bairro ou a cidade, como studio-bella-centro." |
| `Nome` | Vazio | "Informe o seu nome." |
| `Nome` | Mais de 100 caracteres | "Use até 100 caracteres." |
| `Email` | Vazio | "Informe o e-mail." |
| `Email` | Inválido | "Confira o e-mail. Ele precisa ser como nome@exemplo.com." |
| `Celular` | Vazio | "Informe o celular com DDD." |
| `Celular` | Inválido | "Confira o celular. Ele precisa ter DDD e 9 dígitos, como (11) 98765-4321." |
| `Senha` | Vazia | "Crie uma senha." |
| `Senha` | Curta | "A senha precisa ter pelo menos 8 caracteres." |
| `Senha` | Igual ao e-mail | "A senha não pode ser igual ao e-mail." |
| `Aceite` | Desmarcado | "Para criar a conta, aceite os termos de uso e a política de privacidade." |

## E-mail de confirmação

- **Assunto**: "Confirme seu e-mail para começar a usar o painel do {Nome do estabelecimento}"
- **Corpo**: saudação com o nome da dona, o link `{Produto:UrlBase}/{slug}/painel/confirmar-email?usuario={id}&token={token}`, a validade de 48 horas e o aviso de que, se não foi ela que fez o cadastro, pode ignorar o e-mail.
- **Remetente**: `Smtp:Remetente` do appsettings.
- **Quando sai**: depois do commit do cadastro, e no login com a senha certa de conta sem confirmação (no máximo um a cada 5 minutos).

## Log de segurança (categoria `SaasEstetica.Seguranca`)

| Evento | Id | Campos |
|---|---|---|
| Estabelecimento cadastrado | 1009 | `TenantId`, `UsuarioId` |
| E-mail confirmado | 1010 | `UsuarioId`, `TenantId` |
| Login recusado: e-mail não confirmado | 1011 | `UsuarioId`, `TenantId` |

A falha no envio de e-mail não é evento de segurança: vai para o log do `EnvioDeEmailSmtp` (evento 2001,
nível Error), só com o assunto, sem o destinatário.
