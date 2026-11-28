# Contrato das rotas: acesso da equipe

Páginas MVC (HTML). Todo `POST` exige o token antiforgery. Mensagens em pt-BR, como na spec.

| Método e rota | Área | Tenant vem de | Resposta |
|---|---|---|---|
| `GET /entrar` | (nenhuma) | Nenhum | Formulário "Endereço do seu espaço" |
| `POST /entrar` (`endereco`, `returnUrl`) | (nenhuma) | Nenhum | Slug existente: 302 para `/{slug}/painel/entrar?returnUrl=...`. Inexistente: 200 com "Não encontramos esse endereço." |
| `GET /{slug}/painel/entrar` | Publico | Slug | Formulário de login com o nome e o logo do estabelecimento |
| `POST /{slug}/painel/entrar` (`email`, `senha`, `manterConectada`, `returnUrl`) | Publico | Slug | Sucesso: 302 para o `returnUrl` local ou `/painel`. Falha: 200 com "E-mail ou senha incorretos." Bloqueio: 200 com "Muitas tentativas. Tente de novo em 15 minutos." |
| `GET /{slug}/painel/esqueci-a-senha` | Publico | Slug | Formulário de e-mail |
| `POST /{slug}/painel/esqueci-a-senha` (`email`) | Publico | Slug | Sempre 200 com "Se o e-mail estiver cadastrado, você vai receber um link para criar uma senha nova." |
| `GET /{slug}/painel/nova-senha?usuario={id}&token={token}` | Publico | Slug | Formulário de senha nova |
| `POST /{slug}/painel/nova-senha` (`usuario`, `token`, `senha`, `confirmacao`) | Publico | Slug | Sucesso: 302 para o login com o aviso "Senha alterada. Entre com a senha nova." Link inválido ou vencido: 200 com "Este link expirou ou já foi usado." e o caminho para pedir outro. Senha fora da regra: 200 com o erro no campo |
| `GET /painel` | Painel | Claim `tenant_id` | Exige login: sem sessão, 302 para `/entrar?ReturnUrl=/painel`. Com sessão: início do painel com o nome do estabelecimento |
| `POST /painel/sair` | Painel | Claim `tenant_id` | Encerra a sessão; 302 para `/{slug}/painel/entrar` |

Qualquer página do painel com carimbo de segurança vencido (senha trocada em outro lugar) encerra a sessão
e manda para `/{slug}/painel/entrar`.

## E-mail de recuperação

- **Assunto**: "Crie uma senha nova para o {Nome do estabelecimento}"
- **Corpo**: o link `{Produto:UrlBase}/{slug}/painel/nova-senha?usuario={id}&token={token}`, a validade de 1 hora e o aviso de que, se a pessoa não pediu, pode ignorar o e-mail.
- **Remetente**: `Email:Remetente` do appsettings.
