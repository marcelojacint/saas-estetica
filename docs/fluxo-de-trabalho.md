# Fluxo de trabalho dos cards

Como um card nasce, anda pelo quadro e é dado como pronto. O quadro é o GitHub Project **SaaS Estética — Roadmap**, criado pelo workflow [Backlog → GitHub](../.github/workflows/backlog-bootstrap.yml) a partir do [backlog](backlog/backlog.yml).

## 1. Colunas (campo Status)

```mermaid
flowchart LR
    B[Backlog] --> R[Refinamento] --> P[Pronto] --> D[Em desenvolvimento] --> V[Em revisão] --> T[Em teste] --> C[Concluído]
    T -- reprovado pelo QA --> D
    V -- mudanças pedidas --> D
```

| Coluna | Entra quando | Sai quando | Quem move |
|---|---|---|---|
| **Backlog** | Card criado | Escolhido para o próximo ciclo | Automático na criação |
| **Refinamento** | Vai ser detalhado | Atende a Definition of Ready | Manual |
| **Pronto** | Pode ser puxado por alguém | Alguém abre a branch ou o PR em rascunho | Manual |
| **Em desenvolvimento** | PR em rascunho aberto | PR marcado como pronto para revisão | Automático (PR rascunho) |
| **Em revisão** | PR pronto, CI verde | Merge na `main` | Automático (PR pronto) |
| **Em teste** | Merge feito e deploy em homologação | QA aprova e fecha o card, ou reprova e reabre | Automático (merge) |
| **Concluído** | QA fechou o card | — | Automático (issue fechada) |

**Limite de WIP**: no máximo 2 cards por pessoa em "Em desenvolvimento". Card parado mais de 3 dias na mesma coluna é assunto da próxima conversa do time.

## 2. Definition of Ready (para entrar em "Pronto")
- [ ] História ou objetivo claro, com o papel do usuário
- [ ] Critérios de aceite verificáveis (de preferência Dado / Quando / Então)
- [ ] Estimativa em pontos; **8 pontos ou mais é quebrado** antes de entrar
- [ ] Dependências identificadas (label `bloqueado` se houver)
- [ ] Tela esboçada, quando tiver interface
- [ ] Spec gerada com o spec-kit para cards de 5 pontos ou mais (ver [skills e agentes](ia/skills-e-agentes.md))

## 3. Definition of Done (para o QA fechar o card)
- [ ] Todos os critérios de aceite atendidos e marcados no card
- [ ] Testes automatizados cobrindo a regra nova; CI verde
- [ ] Teste de isolamento passando, se mexeu em dados com `TenantId`
- [ ] Revisão aprovada por outra pessoa (ou pelo agente revisor + dono do produto, enquanto o time for pequeno)
- [ ] Validado pelo QA em homologação, com evidência (print, vídeo ou teste E2E) no card
- [ ] Documentação atualizada (PRD, ADR ou README), se mudou decisão ou comportamento

## 4. Branches, commits e PRs

| Item | Padrão | Exemplo |
|---|---|---|
| Branch | `tipo/NUMERO-descricao-curta` | `feat/42-agenda-do-dia` |
| Commit | [Conventional Commits](https://www.conventionalcommits.org/pt-br/) | `feat(agenda): mostra colunas por profissional` |
| Título do PR | Igual ao commit principal | `feat(agenda): visão do dia por profissional` |
| Ligação com o card | `Card: #42` na descrição do PR | — |

Tipos aceitos: `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, `ci`, `perf`, `build`, `style`, `revert`. O workflow [Padrão do PR](../.github/workflows/pr-check.yml) confere título e ligação.

> **Por que "Card: #42" e não "Closes #42"?** O `Closes` fecha o card no merge e pula a etapa de QA. Aqui o merge leva o card para **Em teste**, e quem fecha é o QA depois de validar em homologação.

## 5. Automação

| Evento | O que acontece no quadro |
|---|---|
| Issue criada | Entra no Project em **Backlog** |
| PR aberto como rascunho | Cards ligados → **Em desenvolvimento** |
| PR aberto ou marcado como pronto | Cards ligados → **Em revisão** |
| PR volta para rascunho | Cards ligados → **Em desenvolvimento** |
| Merge do PR | Cards ligados → **Em teste** |
| Issue reaberta (QA reprovou) | → **Em desenvolvimento** |
| Issue fechada | → **Concluído** |

Implementado em [`project-automation.yml`](../.github/workflows/project-automation.yml) + [`scripts/github/project_status.py`](../scripts/github/project_status.py).

## 6. Prioridade e estimativa
- **P0**: sem isso não lança. **P1**: MVP, pode vir logo depois do piloto. **P2**: Fase 2. **P3**: Fase 3.
- **Estimativa** em pontos (1, 2, 3, 5, 8), medindo esforço e incerteza, não horas.
- Ciclos sugeridos de 2 semanas. Para usar sprints, crie um campo do tipo *Iteration* chamado "Sprint" no Project.

## 7. Bugs
- Abertos pelo modelo **Bug**, com severidade.
- **Crítica** (vazamento entre tenants, perda de dados) para tudo: vira P0 e é corrigida antes de qualquer card novo.
- Bug encontrado validando um card em "Em teste" reabre o próprio card, a menos que seja de outra funcionalidade.

## 8. Configuração inicial (uma vez)

1. **Secret `PROJECT_TOKEN`**: crie um *Personal access token (classic)* com os escopos `project` e `repo` em GitHub → Settings → Developer settings. Depois salve no repositório em *Settings → Secrets and variables → Actions → New repository secret*.
2. **Rodar o workflow** *Actions → Backlog → GitHub → Run workflow*. Ele cria labels, marcos, os cards, os vínculos de épico e o Project com os campos Status, Prioridade e Estimativa. Também grava as variáveis `PROJECT_OWNER` e `PROJECT_NUMBER`, que ligam a automação.
3. **No Project** (a API não cria visões, então esta parte é manual e leva 2 minutos):
   - Nova visão **Quadro** (layout *Board*) agrupada por **Status**.
   - Visão **Roadmap** agrupada por **Milestone**.
   - Visão **Por épico** (layout *Table*) agrupada por **Parent issue**.
   - Em *Workflows*, deixe ligados **Item closed** (status Concluído) e **Auto-close issue**, para que mover o card para Concluído feche a issue. Desligue **Auto-add to project** se ele estiver ligado, porque a automação do repositório já adiciona os cards.
4. **Branch protection** na `main`, definida em [`.github/protecao-main.json`](../.github/protecao-main.json). Para aplicar, ou reaplicar depois de mudar o arquivo:

   ```bash
   gh api -X PUT repos/marcelojacint/saas-estetica/branches/main/protection --input .github/protecao-main.json
   ```

   - Todo merge na `main` passa por PR, inclusive o do admin. Push direto e force push são recusados.
   - O PR só entra com os checks *Build e testes*, *Padrão do PR*, *Revisão de dependências* e *CodeQL* verdes e com a branch atualizada em relação à `main`.
   - Enquanto o time tiver uma pessoa só, o PR não exige aprovação, porque o GitHub não deixa o autor aprovar o próprio PR. Quando entrar a segunda pessoa, mude `required_approving_review_count` para `1` e reaplique.
   - Se um desses jobs mudar de nome nos workflows, os PRs ficam travados até o nome novo entrar no arquivo e a proteção ser reaplicada.
