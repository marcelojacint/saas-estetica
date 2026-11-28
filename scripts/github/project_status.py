#!/usr/bin/env python3
"""Move os cards no GitHub Project conforme eventos de issue e pull request.

Regras (ver docs/fluxo-de-trabalho.md):
  issue aberta                 → Backlog (só se ainda não tiver status)
  issue reaberta               → Em desenvolvimento (voltou do QA)
  issue fechada                → Concluído
  PR aberto como rascunho      → cards ligados: Em desenvolvimento
  PR aberto / pronto p/ revisão→ cards ligados: Em revisão
  PR voltou para rascunho      → cards ligados: Em desenvolvimento
  PR com merge                 → cards ligados: Em teste (o QA fecha a issue depois de validar)

Cards ligados ao PR = números citados no corpo ("Card: #12", "Refs #12", "Closes #12"…) e o número
no início do nome da branch (feat/12-agenda-do-dia).

Variáveis de ambiente: PROJECT_TOKEN, PROJECT_OWNER, PROJECT_NUMBER, GITHUB_REPOSITORY,
GITHUB_EVENT_NAME, GITHUB_EVENT_PATH.
"""
from __future__ import annotations

import json
import os
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import projeto as pj  # noqa: E402
from github_api import GitHub  # noqa: E402

RE_REFERENCIA = re.compile(
    r"(?i)\b(?:card|refs?|relacionad[oa]\s+a|closes?|closed|fix(?:es|ed)?|resolves?|resolved)\s*:?\s*#(\d+)"
)
RE_BRANCH = re.compile(r"^[a-z]+/(\d+)[-_]")


def numeros_ligados(pr: dict) -> list[int]:
    numeros = {int(n) for n in RE_REFERENCIA.findall(pr.get("body") or "")}
    m = RE_BRANCH.match(((pr.get("head") or {}).get("ref")) or "")
    if m:
        numeros.add(int(m.group(1)))
    return sorted(numeros)


def decidir(evento: str, payload: dict) -> tuple[list[int], str | None, bool]:
    """Devolve (números das issues, status alvo, só_se_vazio)."""
    acao = payload.get("action")
    if evento == "issues":
        numero = payload["issue"]["number"]
        if acao == "opened":
            return [numero], "Backlog", True
        if acao == "reopened":
            return [numero], "Em desenvolvimento", False
        if acao == "closed":
            return [numero], "Concluído", False
    if evento in ("pull_request", "pull_request_target"):
        pr = payload["pull_request"]
        ligados = numeros_ligados(pr)
        if acao in ("opened", "reopened"):
            return ligados, ("Em desenvolvimento" if pr.get("draft") else "Em revisão"), False
        if acao == "ready_for_review":
            return ligados, "Em revisão", False
        if acao == "converted_to_draft":
            return ligados, "Em desenvolvimento", False
        if acao == "closed" and pr.get("merged"):
            return ligados, "Em teste", False
    return [], None, False


Q_ISSUE = """
query($o: String!, $n: String!, $num: Int!) {
  repository(owner: $o, name: $n) { issueOrPullRequest(number: $num) { __typename ... on Issue { id state } } }
}"""


def main() -> int:
    token = os.getenv("PROJECT_TOKEN")
    dono = os.getenv("PROJECT_OWNER")
    numero_projeto = os.getenv("PROJECT_NUMBER")
    if not (token and dono and numero_projeto):
        print("Automação desativada: configure o secret PROJECT_TOKEN e as variáveis PROJECT_OWNER/PROJECT_NUMBER.")
        return 0

    evento = os.environ["GITHUB_EVENT_NAME"]
    payload = json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
    numeros, alvo, so_se_vazio = decidir(evento, payload)
    if not alvo or not numeros:
        print(f"Nada a fazer para {evento}/{payload.get('action')}.")
        return 0

    gh = GitHub(token, pausa_escrita=0.5)
    projeto = pj.projeto_por_numero(gh, dono, int(numero_projeto))
    cs = pj.campos(gh, projeto["id"])
    status = cs.get("Status")
    if not status:
        print("Project sem campo Status.")
        return 0
    op = pj.opcao(status, alvo)
    if not op:
        print(f"Opção '{alvo}' não existe no campo Status; nada alterado.")
        return 0

    repo_dono, repo_nome = os.environ["GITHUB_REPOSITORY"].split("/")
    existentes = pj.itens(gh, projeto["id"]) if so_se_vazio else {}
    for numero in numeros:
        dados = gh.graphql(Q_ISSUE, {"o": repo_dono, "n": repo_nome, "num": numero})
        no = dados["repository"]["issueOrPullRequest"]
        if not no or no["__typename"] != "Issue":
            print(f"#{numero} não é uma issue; ignorado.")
            continue
        if alvo == "Em teste" and no["state"] == "CLOSED":
            print(f"#{numero} já está fechada; mantém Concluído.")
            continue
        atual = existentes.get(no["id"])
        if so_se_vazio and atual and atual["valores"].get("Status"):
            print(f"#{numero} já tem status '{atual['valores']['Status']}'.")
            continue
        item_id = atual["item_id"] if atual else pj.adicionar_item(gh, projeto["id"], no["id"])
        pj.definir_select(gh, projeto["id"], item_id, status["id"], op)
        print(f"#{numero} → {alvo}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
