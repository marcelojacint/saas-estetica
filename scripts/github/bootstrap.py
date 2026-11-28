#!/usr/bin/env python3
"""Transforma docs/backlog/backlog.yml em labels, milestones, issues, sub-issues e GitHub Project.

Idempotente: cada issue carrega o marcador <!-- backlog-id: XXX -->. Rodar de novo só cria o que falta
e nunca sobrescreve o texto de um card que já existe.

Uso local:
    pip install pyyaml
    export GITHUB_TOKEN=ghp_...      # repo (issues)
    export PROJECT_TOKEN=ghp_...     # opcional: PAT clássico com escopos 'project' e 'repo'
    python scripts/github/bootstrap.py --repo dono/repo
    python scripts/github/bootstrap.py --repo dono/repo --dry-run   # só mostra o plano
"""
from __future__ import annotations

import argparse
import os
import re
import sys
from pathlib import Path

import yaml

sys.path.insert(0, str(Path(__file__).resolve().parent))
import projeto as pj  # noqa: E402
from github_api import ErroGitHub, ErroGraphQL, GitHub  # noqa: E402

RAIZ = Path(__file__).resolve().parents[2]
MARCADOR = "<!-- backlog-id: {} -->"
RE_MARCADOR = re.compile(r"<!--\s*backlog-id:\s*([A-Z0-9-]+)\s*-->")


# ─────────────────────────────── corpo dos cards ───────────────────────────────
def link_doc(repo: str, caminho: str) -> str:
    return f"https://github.com/{repo}/blob/main/{caminho}"


def corpo_epico(e: dict, repo: str) -> str:
    linhas = [
        f"**Épico {e['id']}** · Prioridade **{e['prioridade']}** · Marco **{e['milestone']}**",
        "",
        "## Objetivo",
        e["descricao"].strip(),
        "",
        "## Histórias",
        "As histórias deste épico aparecem como sub-issues logo abaixo.",
        "",
        "## Referências",
        f"- [PRD]({link_doc(repo, 'docs/PRD.md')})",
        f"- [Arquitetura]({link_doc(repo, 'docs/arquitetura.md')})",
        "",
        MARCADOR.format(e["id"]),
    ]
    return "\n".join(linhas)


def corpo_historia(h: dict, e: dict, numero_epico: int | None, repo: str) -> str:
    linhas = [
        f"`{h['id']}` · **{h['tipo'].capitalize()}** · Prioridade **{h['prioridade']}** · "
        f"Estimativa **{h['estimativa']} pts**",
        "",
    ]
    if h.get("historia"):
        linhas += ["## História", h["historia"].strip(), ""]
    if h.get("descricao"):
        linhas += ["## Objetivo", h["descricao"].strip(), ""]
    linhas += ["## Critérios de aceite"] + [f"- [ ] {c}" for c in h["criterios"]] + [""]
    if h.get("notas"):
        linhas += ["## Notas", h["notas"].strip(), ""]
    linhas += ["## Referências"]
    if numero_epico:
        linhas.append(f"- Épico: #{numero_epico} ({e['titulo']})")
    if h.get("prd"):
        linhas.append(f"- [PRD, seção {h['prd']}]({link_doc(repo, 'docs/PRD.md')})")
    linhas += [
        f"- [Definition of Ready e Done]({link_doc(repo, 'docs/fluxo-de-trabalho.md')})",
        "",
        MARCADOR.format(h["id"]),
    ]
    return "\n".join(linhas)


def titulo_epico(e: dict) -> str:
    return f"Épico {e['id']} — {e['titulo']}"


def labels_historia(h: dict) -> list[str]:
    return [f"tipo: {h['tipo']}", f"prioridade: {h['prioridade']}"] + [f"área: {a}" for a in h["areas"]]


# ─────────────────────────────── etapas ───────────────────────────────
class Bootstrap:
    def __init__(self, repo: str, backlog: dict, gh: GitHub | None, gh_projeto: GitHub | None, dry: bool):
        self.repo = repo
        self.b = backlog
        self.gh = gh
        self.ghp = gh_projeto
        self.dry = dry
        self.resumo: list[str] = []
        self.issues: dict[str, dict] = {}  # backlog-id → {number, id, node_id}

    def log(self, msg: str) -> None:
        print(msg, flush=True)

    # labels
    def labels(self) -> None:
        existentes = set() if self.dry else {l["name"] for l in self.gh.paginar(f"/repos/{self.repo}/labels")}
        criadas = 0
        for l in self.b["labels"]:
            if l["nome"] in existentes:
                continue
            self.log(f"+ label  {l['nome']}")
            if not self.dry:
                self.gh.post(f"/repos/{self.repo}/labels",
                             {"name": l["nome"], "color": l["cor"], "description": l.get("descricao", "")[:100]})
            criadas += 1
        self.resumo.append(f"Labels criadas: {criadas}")

    # milestones
    def milestones(self) -> dict[str, int]:
        mapa = {} if self.dry else {
            m["title"]: m["number"] for m in self.gh.paginar(f"/repos/{self.repo}/milestones?state=all")
        }
        criados = 0
        for i, m in enumerate(self.b["milestones"], start=1):
            if m["titulo"] in mapa:
                continue
            self.log(f"+ marco  {m['titulo']}")
            if self.dry:
                mapa[m["titulo"]] = i
            else:
                novo = self.gh.post(f"/repos/{self.repo}/milestones",
                                    {"title": m["titulo"], "description": m.get("descricao", "")})
                mapa[m["titulo"]] = novo["number"]
            criados += 1
        self.resumo.append(f"Marcos criados: {criados}")
        return mapa

    # issues
    def carregar_issues_existentes(self) -> None:
        if self.dry:
            return
        for issue in self.gh.paginar(f"/repos/{self.repo}/issues?state=all"):
            if "pull_request" in issue:
                continue
            m = RE_MARCADOR.search(issue.get("body") or "")
            if m:
                self.issues[m.group(1)] = {"number": issue["number"], "id": issue["id"], "node_id": issue["node_id"]}

    def criar_issue(self, chave: str, titulo: str, corpo: str, labels: list[str], milestone: int | None) -> None:
        if chave in self.issues:
            return
        self.log(f"+ card   {chave}  {titulo}")
        if self.dry:
            n = len(self.issues) + 1
            self.issues[chave] = {"number": n, "id": n, "node_id": f"DRY_{chave}"}
            return
        dados = {"title": titulo, "body": corpo, "labels": labels}
        if milestone:
            dados["milestone"] = milestone
        nova = self.gh.post(f"/repos/{self.repo}/issues", dados)
        self.issues[chave] = {"number": nova["number"], "id": nova["id"], "node_id": nova["node_id"]}

    def cards(self, marcos: dict[str, int]) -> None:
        self.carregar_issues_existentes()
        antes = len(self.issues)
        epicos = sorted(self.b["epicos"], key=lambda e: e["id"])
        for e in epicos:
            self.criar_issue(e["id"], titulo_epico(e), corpo_epico(e, self.repo),
                             ["tipo: épico", f"prioridade: {e['prioridade']}"], marcos.get(e["milestone"]))
        for e in epicos:
            numero_epico = self.issues[e["id"]]["number"]
            for h in e["historias"]:
                marco = h.get("milestone", e["milestone"])
                self.criar_issue(h["id"], h["titulo"], corpo_historia(h, e, numero_epico, self.repo),
                                 labels_historia(h), marcos.get(marco))
        self.resumo.append(f"Cards criados: {len(self.issues) - antes} (total no backlog: {len(self.issues)})")

    # sub-issues
    def sub_issues(self) -> None:
        vinculados = 0
        fallback: dict[str, list[int]] = {}
        for e in self.b["epicos"]:
            pai = self.issues[e["id"]]
            ja = set()
            if not self.dry:
                try:
                    ja = {s["id"] for s in self.gh.paginar(f"/repos/{self.repo}/issues/{pai['number']}/sub_issues")}
                except ErroGitHub as err:
                    if err.status in (403, 404, 410):
                        fallback[e["id"]] = [self.issues[h["id"]]["number"] for h in e["historias"]]
                        continue
                    raise
            for h in e["historias"]:
                filho = self.issues[h["id"]]
                if filho["id"] in ja:
                    continue
                if self.dry:
                    vinculados += 1
                    continue
                try:
                    self.gh.post(f"/repos/{self.repo}/issues/{pai['number']}/sub_issues", {"sub_issue_id": filho["id"]})
                    vinculados += 1
                except ErroGitHub as err:
                    if err.status == 422:  # já tem pai ou já vinculado
                        continue
                    raise
        if fallback:
            self.lista_no_epico(fallback)
        self.resumo.append(f"Sub-issues vinculadas: {vinculados}")

    def lista_no_epico(self, fallback: dict[str, list[int]]) -> None:
        """Se a API de sub-issues não estiver disponível, escreve a lista de tarefas no corpo do épico."""
        for chave, numeros in fallback.items():
            numero = self.issues[chave]["number"]
            issue = self.gh.get(f"/repos/{self.repo}/issues/{numero}")
            corpo = issue.get("body") or ""
            if "<!-- lista-historias -->" in corpo:
                continue
            lista = "\n".join(f"- [ ] #{n}" for n in numeros)
            corpo = corpo.replace("As histórias deste épico aparecem como sub-issues logo abaixo.",
                                  f"<!-- lista-historias -->\n{lista}")
            self.gh.patch(f"/repos/{self.repo}/issues/{numero}", {"body": corpo})
        self.resumo.append("Sub-issues indisponíveis: histórias listadas no corpo dos épicos")

    # project
    def projeto(self) -> None:
        cfg = self.b["projeto"]
        dono, nome_repo = self.repo.split("/")
        if self.dry:
            self.log(f"+ project  {cfg['titulo']}  (campos: Status, Prioridade, Estimativa)")
            self.resumo.append("Project: simulado (dry-run)")
            return
        gh = self.ghp
        dono_id, projetos = pj.projetos_do_dono(gh, dono)
        repo_id = gh.graphql("query($o:String!,$n:String!){repository(owner:$o,name:$n){id}}",
                             {"o": dono, "n": nome_repo})["repository"]["id"]
        projeto = next((p for p in projetos if p["title"] == cfg["titulo"]), None)
        if not projeto:
            self.log(f"+ project  {cfg['titulo']}")
            projeto = gh.graphql(
                """mutation($dono:ID!,$titulo:String!,$repo:ID!){
                     createProjectV2(input:{ownerId:$dono,title:$titulo,repositoryId:$repo}){
                       projectV2{ id number title url } } }""",
                {"dono": dono_id, "titulo": cfg["titulo"], "repo": repo_id})["createProjectV2"]["projectV2"]
            gh.graphql("""mutation($id:ID!,$desc:String!,$readme:String!){
                            updateProjectV2(input:{projectId:$id,shortDescription:$desc,readme:$readme}){
                              projectV2{ id } } }""",
                       {"id": projeto["id"], "desc": cfg["descricao"], "readme": cfg["readme"]})
        else:
            try:
                gh.graphql("""mutation($p:ID!,$r:ID!){ linkProjectV2ToRepository(input:{projectId:$p,repositoryId:$r}){
                                repository{ id } } }""", {"p": projeto["id"], "r": repo_id})
            except ErroGraphQL:
                pass  # já vinculado
        pid = projeto["id"]
        self.configurar_campos(pid, cfg)
        self.preencher_itens(pid)
        self.definir_variaveis(dono, projeto["number"])
        self.resumo.append(f"Project: [{projeto['title']}]({projeto['url']}) (#{projeto['number']})")

    def configurar_campos(self, pid: str, cfg: dict) -> None:
        gh = self.ghp
        cs = pj.campos(gh, pid)
        status = cs.get("Status")
        desejadas = [o["nome"] for o in cfg["status"]]
        if status:
            atuais = [o["name"] for o in status.get("options", [])]
            if not set(desejadas).issubset(atuais):
                extras = [o for o in atuais if o not in desejadas and pj.normalizar(o) not in ("todo", "in progress", "done")]
                novas = cfg["status"] + [{"nome": o, "cor": "GRAY", "descricao": ""} for o in extras]
                try:
                    pj.atualizar_opcoes(gh, status["id"], novas)
                    self.log("~ campo  Status com as colunas do fluxo")
                except ErroGraphQL as err:
                    self.resumo.append(
                        "⚠️ Não consegui trocar as opções de Status pela API. Renomeie no Project: "
                        + " → ".join(desejadas) + f" ({err})")
        if "Prioridade" not in cs:
            pj.criar_campo_select(gh, pid, "Prioridade", cfg["prioridades"])
            self.log("+ campo  Prioridade")
        if "Estimativa" not in cs:
            pj.criar_campo_numero(gh, pid, "Estimativa")
            self.log("+ campo  Estimativa")

    def preencher_itens(self, pid: str) -> None:
        gh = self.ghp
        cs = pj.campos(gh, pid)
        existentes = pj.itens(gh, pid)
        prioridade_por_id = {e["id"]: e["prioridade"] for e in self.b["epicos"]}
        estimativa_por_id = {}
        for e in self.b["epicos"]:
            for h in e["historias"]:
                prioridade_por_id[h["id"]] = h["prioridade"]
                estimativa_por_id[h["id"]] = h["estimativa"]
        op_backlog = pj.opcao(cs["Status"], "Backlog") if "Status" in cs else None
        adicionados = 0
        for chave, issue in self.issues.items():
            atual = existentes.get(issue["node_id"])
            if atual:
                item_id, valores = atual["item_id"], atual["valores"]
            else:
                item_id, valores = pj.adicionar_item(gh, pid, issue["node_id"]), {}
                adicionados += 1
            if op_backlog and not valores.get("Status"):
                pj.definir_select(gh, pid, item_id, cs["Status"]["id"], op_backlog)
            prioridade = prioridade_por_id.get(chave)
            if prioridade and "Prioridade" in cs and not valores.get("Prioridade"):
                op = pj.opcao(cs["Prioridade"], prioridade)
                if op:
                    pj.definir_select(gh, pid, item_id, cs["Prioridade"]["id"], op)
            if chave in estimativa_por_id and "Estimativa" in cs and valores.get("Estimativa") is None:
                pj.definir_numero(gh, pid, item_id, cs["Estimativa"]["id"], estimativa_por_id[chave])
        self.resumo.append(f"Itens adicionados ao Project: {adicionados}")

    def definir_variaveis(self, dono: str, numero: int) -> None:
        """Grava PROJECT_OWNER e PROJECT_NUMBER como variáveis do repositório (usadas pela automação)."""
        for nome, valor in (("PROJECT_OWNER", dono), ("PROJECT_NUMBER", str(numero))):
            try:
                self.ghp.post(f"/repos/{self.repo}/actions/variables", {"name": nome, "value": valor})
            except ErroGitHub as err:
                if err.status == 409:
                    self.ghp.patch(f"/repos/{self.repo}/actions/variables/{nome}", {"name": nome, "value": valor})
                else:
                    self.resumo.append(
                        f"⚠️ Crie a variável {nome}={valor} em Settings → Secrets and variables → Actions → Variables")
                    continue

    def executar(self, com_projeto: bool) -> None:
        self.labels()
        marcos = self.milestones()
        self.cards(marcos)
        self.sub_issues()
        if com_projeto:
            self.projeto()
        else:
            self.resumo.append(
                "Project não criado: falta o secret PROJECT_TOKEN (PAT clássico com escopos 'project' e 'repo'). "
                "Os cards já existem; adicione o secret e rode o workflow de novo.")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--repo", default=os.getenv("GITHUB_REPOSITORY"), help="dono/repositório")
    ap.add_argument("--backlog", default=str(RAIZ / "docs/backlog/backlog.yml"))
    ap.add_argument("--dry-run", action="store_true", help="mostra o que seria criado, sem chamar a API")
    ap.add_argument("--sem-projeto", action="store_true", help="não cria nem atualiza o GitHub Project")
    args = ap.parse_args()
    if not args.repo:
        ap.error("informe --repo dono/repositorio")

    backlog = yaml.safe_load(Path(args.backlog).read_text(encoding="utf-8"))
    token = os.getenv("GITHUB_TOKEN", "")
    token_projeto = os.getenv("PROJECT_TOKEN", "")
    if not args.dry_run and not token:
        print("Defina GITHUB_TOKEN.", file=sys.stderr)
        return 2

    gh = None if args.dry_run else GitHub(token)
    ghp = None if args.dry_run or not token_projeto else GitHub(token_projeto)
    com_projeto = not args.sem_projeto and (args.dry_run or bool(token_projeto))

    b = Bootstrap(args.repo, backlog, gh, ghp, args.dry_run)
    try:
        b.executar(com_projeto)
    finally:
        texto = "\n".join(f"- {linha}" for linha in b.resumo)
        print("\nResumo\n" + texto)
        destino = os.getenv("GITHUB_STEP_SUMMARY")
        if destino:
            with open(destino, "a", encoding="utf-8") as f:
                f.write("## Backlog → GitHub\n\n" + texto + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
