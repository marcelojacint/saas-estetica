# DESIGN.md

Regras visuais do produto. Toda tela nova segue este arquivo (AGENTS.md). Os valores ficam em [`tokens.css`](src/SaasEstetica.Web/wwwroot/css/tokens.css) e os componentes em [`site.css`](src/SaasEstetica.Web/wwwroot/css/site.css), que só usa variáveis do `tokens.css`, nunca uma cor direta.

Para ver tudo funcionando, rode a aplicação e abra `/guia` (painel) e `/guia/pagina-publica` (página do estabelecimento). As duas páginas existem em desenvolvimento e homologação; em produção respondem 404.

O nome do produto, **Agenda Bela**, é provisório (PRD, seção 13). Ele só existe em `appsettings.json`, na chave `Produto:Nome`.

## Direção

O produto tem duas superfícies com papéis diferentes.

- **Painel da equipe.** Ferramenta de trabalho, aberta o dia inteiro e muito usada no celular. Fundo em neutros quentes, um único acento (rosa profundo) e nada que dispute atenção com a agenda.
- **Página pública.** É do estabelecimento: logo e cor dele. O produto aparece só no rodapé ("Agendamento online com Agenda Bela").

Evite gradientes, brilhos, sombras em tudo, emoji no lugar de ícone, texto todo em maiúsculas e cor como único jeito de dizer algo. Modo escuro fica para depois.

## Cores

| Token | Valor | Uso |
|---|---|---|
| `--cor-fundo` | `#faf7f5` | Fundo das páginas |
| `--cor-superficie` | `#ffffff` | Cartões, menu lateral, campos |
| `--cor-superficie-suave` | `#f3eeea` | Cabeçalho de tabela, hover de item de menu |
| `--cor-borda` | `#e6dfd9` | Divisórias e contorno de cartão (decorativo) |
| `--cor-borda-campo` | `#8c8079` | Contorno de campo e botão secundário |
| `--cor-texto` | `#231d1a` | Texto principal |
| `--cor-texto-suave` | `#6b605a` | Texto secundário, rótulos do menu inferior |
| `--cor-primaria` | `#9f1d54` | Botão principal, links, foco, item atual |
| `--cor-primaria-escura` | `#84173f` | Hover do botão principal, texto do item atual |
| `--cor-primaria-suave` | `#fbe8ef` | Fundo do item atual do menu |
| `--cor-sucesso` / `-fundo` | `#17703a` / `#eaf6ee` | Aviso e etiqueta de sucesso |
| `--cor-informacao` / `-fundo` | `#1d56b8` / `#eaf1fc` | Aviso informativo |
| `--cor-alerta` / `-fundo` | `#8a4b08` / `#fef4e2` | Aviso e etiqueta de alerta |
| `--cor-erro` / `-escura` / `-fundo` | `#b42318` / `#912018` / `#fdecea` | Erro de campo, aviso de erro, botão de perigo |

O teste `ContrasteDosTokensTests` lê o `tokens.css` e confere cada par que os componentes usam: 4,5:1 para texto e 3:1 para bordas de campo, ícones e anel de foco. Mudou uma cor? Rode os testes. Combinou duas cores de um jeito novo? Acrescente o par na lista do teste.

## Tipografia

- **Texto:** a fonte do sistema (`system-ui`, Segoe UI, Roboto). Carrega na hora no celular, lê bem em qualquer aparelho e não manda o IP de ninguém para um serviço de fontes.
- **Títulos:** Playfair Display 600, servida pelo próprio app (`wwwroot/fontes`, 23 KB, licença OFL). Vale só para o `h1`, o nome do produto e o nome do estabelecimento. Subtítulos e o resto da interface usam a fonte do sistema.

| Token | Tamanho | Uso |
|---|---|---|
| `--texto-titulo` | 28px (32px a partir de 1024px) | `h1` |
| `--texto-xg` | 22px | `h2`, marcas |
| `--texto-g` | 18px | `h3`, nome de serviço |
| `--texto-m` | 16px | Texto corrido e campos |
| `--texto-p` | 14px | Ajuda de campo, cabeçalho de tabela, etiquetas |
| `--texto-pp` | 12px | Só os rótulos do menu inferior |

Altura de linha 1,5 no texto e 1,2 nos títulos. Campos nunca ficam abaixo de 16px, senão o iPhone dá zoom ao tocar.

## Espaços e forma

Espaços em múltiplos de 4px: `--espaco-1` (4px) a `--espaco-8` (64px). Raio de 6px em botões e campos, 10px em cartões e avisos. Sombra só no que flutua sobre a página (avisos, folha "Mais").

Todo alvo de toque tem pelo menos 44 × 44px (`--alvo-toque`).

## Layouts

### Painel (`_LayoutPainel`)

- A partir de 1024px: menu lateral fixo de 240px com a marca e os oito itens.
- Abaixo de 1024px: barra no topo com a marca e menu inferior com Início, Agenda, Clientes, Serviços e "Mais". "Mais" abre uma folha (`<dialog>`) com o resto. Esc ou um toque fora fecham a folha.
- Os itens ficam em `MenuDoPainel.Itens`. Cada página diz qual item é o dela com `ViewData["MenuAtivo"] = "agenda"`, e o item ganha `aria-current="page"`. Hoje os itens apontam para `#`; cada card troca pela rota da página que criar.
- A página começa com `.cabecalho-pagina`: `h1`, uma frase de contexto e a ação principal à direita.

### Página pública (`_LayoutPublico`)

- O controller põe uma `IdentidadeVisual` (nome, logo e `CorDaMarca`) em `ViewData`. Sem logo, aparece a inicial do nome sobre a cor da marca.
- `CorDaMarca.De(cor)` aceita só `#rrggbb` (qualquer outra coisa vira a cor padrão) e gera três cores com contraste AA:
  - `--cor-marca`: a cor escolhida. Use como fundo de botão (`.botao--marca`), monograma e faixa do topo, nunca como cor de texto.
  - `--cor-marca-texto`: branco ou escuro, o que for mais legível sobre a cor da marca.
  - `--cor-marca-destaque`: a cor da marca escurecida até dar 4,5:1 sobre branco. Links e anel de foco usam essa.
- Conteúdo em uma coluna de até 640px, pensado primeiro para o celular.

## Componentes

Todos aparecem no `/guia`.

### Botões

| Classe | Quando usar |
|---|---|
| `.botao--primario` | A ação principal da tela. Uma por tela. |
| `.botao--secundario` | Ações de apoio, como Cancelar e Voltar |
| `.botao--texto` | Ações leves dentro de listas e cartões |
| `.botao--perigo` | Excluir e cancelar agendamento, sempre com confirmação antes |
| `.botao--icone` | Botão só com ícone. Precisa de `aria-label`. |
| `.botao--marca` | Ação principal da página pública, na cor do estabelecimento |

O texto do botão diz o que acontece: "Salvar cliente", não "OK". Enquanto a ação roda, use `aria-busy="true"` e `aria-disabled="true"` (aparece um indicador girando).

### Formulários

```cshtml
<div class="campo">
    <label asp-for="Celular"></label>
    <input asp-for="Celular" type="tel" autocomplete="tel-national" aria-describedby="Celular-ajuda" />
    <p id="Celular-ajuda" class="campo__ajuda">Com DDD.</p>
    <span asp-validation-for="Celular"></span>
</div>
```

- Rótulo sempre visível. Placeholder não substitui rótulo.
- O erro aparece junto do campo. Os tag helpers do projeto (`CampoComErroTagHelper` e `MensagemDeErroTagHelper`) acrescentam `aria-invalid` e ligam o campo à mensagem por `aria-describedby`, sem nenhum código na view.
- Notificações do `Resultado` que são de um campo vão para o `ModelState` com o nome do campo. As gerais vão para o resumo (`asp-validation-summary="ModelOnly"`) ou viram aviso de erro.
- Use `autocomplete` e o `type` certo (`tel`, `email`) para o celular mostrar o teclado certo.
- Opções (checkbox, radio) usam `.campo campo--opcao`, com o input antes do rótulo.

### Tabela

A tabela fica dentro de `.tabela-rolagem` com `role="region"`, `aria-labelledby` apontando para a `caption` e `tabindex="0"`, para quem usa teclado conseguir rolar no celular. Cabeçalhos com `scope="col"`. Números e valores à direita, com a classe `.numero`. Situações usam `.etiqueta` (`--sucesso`, `--alerta` ou neutra), sempre com texto.

### Avisos (toasts)

No controller, antes do redirect:

```csharp
this.Avisar(TipoAviso.Sucesso, "Cliente salva.");
```

- Sucesso e informação somem depois de 8 segundos. O tempo para enquanto o mouse ou o foco estão no aviso. Erro fica até alguém fechar.
- Erro é anunciado na hora pelo leitor de tela (`role="alert"`); os outros esperam a vez (`role="status"`).
- Texto curto, que diz o que aconteceu: "Cliente salva.", "Não foi possível salvar o agendamento. Alguém reservou esse horário agora há pouco."

### Estado vazio

```cshtml
<partial name="_EstadoVazio" model='new EstadoVazio("agenda", "Nenhum agendamento hoje", "Quando a recepção ou as clientes marcarem horários, eles aparecem aqui.", "Novo agendamento", Url.Action(...))' />
```

Diga o que vai aparecer ali e, quando der, ofereça a ação que resolve.

### Ícones

`<icone nome="agenda" />` desenha um ícone do sprite `wwwroot/img/icones.svg` (Lucide 1.72, licença ISC). O ícone é decorativo: ao lado dele sempre há texto, ou o botão tem `aria-label`. Hoje o sprite tem: inicio, agenda, clientes, servicos, equipe, relatorios, configuracoes, assinatura, mais, fechar, sucesso, erro, alerta, informacao, vazio, adicionar e buscar. Para um ícone novo, copie o SVG do lucide-static 1.72.0 para um `<symbol>` com o nome em português.

## Acessibilidade (WCAG 2.1 AA)

- Contraste conferido pelos testes, como descrito em Cores.
- Foco sempre visível: contorno de 3px na cor primária (na página pública, na cor de destaque da marca). Nunca tire o `outline` sem pôr outro indicador.
- Todo layout tem o link "Pular para o conteúdo" e um `<main id="conteudo">`.
- Cor nunca é o único sinal: o item atual do menu inferior tem uma barra, o campo com erro tem mensagem e a etiqueta tem texto.
- `prefers-reduced-motion` desliga animações e transições.
- `lang="pt-BR"` em todas as páginas. Os textos de tela passam pela skill de humanização.

## Textos

Português do Brasil, tratando por "você". Frases curtas, sem termo técnico ("Não foi possível salvar", não "Erro 500"). A cliente final é "a cliente"; quem atende é "a profissional", como no PRD.

## Como mudar

Para mudar uma cor ou medida, altere o `tokens.css`, atualize as tabelas daqui e rode os testes. Para criar um componente, escreva o CSS no `site.css` usando só tokens, ponha um exemplo no `/guia` e uma seção aqui.
