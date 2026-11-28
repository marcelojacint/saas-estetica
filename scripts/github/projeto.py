"""Operações no GitHub Projects (v2) compartilhadas pelo bootstrap e pela automação de status."""
from __future__ import annotations

import unicodedata

from github_api import ErroGraphQL, GitHub

# Opções padrão de um Project novo → nossas colunas. Assim a automação funciona
# mesmo se as opções de Status ainda não tiverem sido renomeadas.
ALIASES_STATUS = {
    "backlog": ["todo", "a fazer"],
    "em desenvolvimento": ["in progress", "em andamento"],
    "concluido": ["done", "feito"],
}


def normalizar(texto: str) -> str:
    sem_acento = unicodedata.normalize("NFKD", texto).encode("ascii", "ignore").decode()
    return " ".join(sem_acento.lower().split())


# ── localizar ───────────────────────────────────────────────────
Q_PROJETOS_DO_DONO = """
query($login: String!) {
  repositoryOwner(login: $login) {
    __typename
    id
    ... on User { projectsV2(first: 100) { nodes { id number title url } } }
    ... on Organization { projectsV2(first: 100) { nodes { id number title url } } }
  }
}"""

Q_PROJETO_POR_NUMERO = """
query($login: String!, $numero: Int!) {
  repositoryOwner(login: $login) {
    ... on User { projectV2(number: $numero) { id number title url } }
    ... on Organization { projectV2(number: $numero) { id number title url } }
  }
}"""


def projetos_do_dono(gh: GitHub, login: str) -> tuple[str, list[dict]]:
    dono = gh.graphql(Q_PROJETOS_DO_DONO, {"login": login})["repositoryOwner"]
    if not dono:
        raise RuntimeError(f"Dono '{login}' não encontrado")
    return dono["id"], (dono.get("projectsV2") or {}).get("nodes", [])


def projeto_por_numero(gh: GitHub, login: str, numero: int) -> dict:
    dono = gh.graphql(Q_PROJETO_POR_NUMERO, {"login": login, "numero": numero})["repositoryOwner"]
    projeto = (dono or {}).get("projectV2")
    if not projeto:
        raise RuntimeError(f"Project #{numero} de '{login}' não encontrado (o token tem escopo 'project'?)")
    return projeto


# ── campos ──────────────────────────────────────────────────────
Q_CAMPOS = """
query($id: ID!) {
  node(id: $id) {
    ... on ProjectV2 {
      fields(first: 50) {
        nodes {
          __typename
          ... on ProjectV2FieldCommon { id name dataType }
          ... on ProjectV2SingleSelectField { options { id name } }
        }
      }
    }
  }
}"""


def campos(gh: GitHub, projeto_id: str) -> dict[str, dict]:
    nos = gh.graphql(Q_CAMPOS, {"id": projeto_id})["node"]["fields"]["nodes"]
    return {n["name"]: n for n in nos if n and "name" in n}


def opcao(campo: dict, nome: str) -> str | None:
    """Id da opção pelo nome (ignora acentos/caixa), considerando os aliases das opções padrão."""
    opcoes = {normalizar(o["name"]): o["id"] for o in campo.get("options", [])}
    alvo = normalizar(nome)
    if alvo in opcoes:
        return opcoes[alvo]
    for alias in ALIASES_STATUS.get(alvo, []):
        if alias in opcoes:
            return opcoes[alias]
    return None


M_CRIAR_CAMPO_SELECT = """
mutation($projeto: ID!, $nome: String!, $opcoes: [ProjectV2SingleSelectFieldOptionInput!]!) {
  createProjectV2Field(input: {projectId: $projeto, dataType: SINGLE_SELECT, name: $nome, singleSelectOptions: $opcoes}) {
    projectV2Field { ... on ProjectV2FieldCommon { id name } }
  }
}"""

M_CRIAR_CAMPO_NUMERO = """
mutation($projeto: ID!, $nome: String!) {
  createProjectV2Field(input: {projectId: $projeto, dataType: NUMBER, name: $nome}) {
    projectV2Field { ... on ProjectV2FieldCommon { id name } }
  }
}"""

M_ATUALIZAR_OPCOES = """
mutation($campo: ID!, $opcoes: [ProjectV2SingleSelectFieldOptionInput!]!) {
  updateProjectV2Field(input: {fieldId: $campo, singleSelectOptions: $opcoes}) {
    projectV2Field { ... on ProjectV2FieldCommon { id name } }
  }
}"""


def opcoes_input(opcoes: list[dict]) -> list[dict]:
    return [{"name": o["nome"], "color": o.get("cor", "GRAY"), "description": o.get("descricao", "")} for o in opcoes]


def criar_campo_select(gh: GitHub, projeto_id: str, nome: str, opcoes: list[dict]) -> None:
    gh.graphql(M_CRIAR_CAMPO_SELECT, {"projeto": projeto_id, "nome": nome, "opcoes": opcoes_input(opcoes)})


def criar_campo_numero(gh: GitHub, projeto_id: str, nome: str) -> None:
    gh.graphql(M_CRIAR_CAMPO_NUMERO, {"projeto": projeto_id, "nome": nome})


def atualizar_opcoes(gh: GitHub, campo_id: str, opcoes: list[dict]) -> None:
    gh.graphql(M_ATUALIZAR_OPCOES, {"campo": campo_id, "opcoes": opcoes_input(opcoes)})


# ── itens ───────────────────────────────────────────────────────
M_ADICIONAR_ITEM = """
mutation($projeto: ID!, $conteudo: ID!) {
  addProjectV2ItemById(input: {projectId: $projeto, contentId: $conteudo}) { item { id } }
}"""

M_VALOR_SELECT = """
mutation($projeto: ID!, $item: ID!, $campo: ID!, $opcao: String!) {
  updateProjectV2ItemFieldValue(input: {projectId: $projeto, itemId: $item, fieldId: $campo,
                                        value: {singleSelectOptionId: $opcao}}) { projectV2Item { id } }
}"""

M_VALOR_NUMERO = """
mutation($projeto: ID!, $item: ID!, $campo: ID!, $numero: Float!) {
  updateProjectV2ItemFieldValue(input: {projectId: $projeto, itemId: $item, fieldId: $campo,
                                        value: {number: $numero}}) { projectV2Item { id } }
}"""

Q_ITENS = """
query($id: ID!, $depois: String) {
  node(id: $id) {
    ... on ProjectV2 {
      items(first: 100, after: $depois) {
        pageInfo { hasNextPage endCursor }
        nodes {
          id
          content { ... on Issue { id } ... on PullRequest { id } }
          fieldValues(first: 20) {
            nodes {
              ... on ProjectV2ItemFieldSingleSelectValue { name field { ... on ProjectV2FieldCommon { name } } }
              ... on ProjectV2ItemFieldNumberValue { number field { ... on ProjectV2FieldCommon { name } } }
            }
          }
        }
      }
    }
  }
}"""


def itens(gh: GitHub, projeto_id: str) -> dict[str, dict]:
    """Mapa: id do conteúdo (issue/PR) → {item_id, valores: {campo: valor}}."""
    resultado: dict[str, dict] = {}
    depois = None
    while True:
        pagina = gh.graphql(Q_ITENS, {"id": projeto_id, "depois": depois})["node"]["items"]
        for no in pagina["nodes"]:
            conteudo = no.get("content") or {}
            if not conteudo.get("id"):
                continue
            valores = {}
            for v in no["fieldValues"]["nodes"]:
                if v and v.get("field"):
                    valores[v["field"]["name"]] = v.get("name", v.get("number"))
            resultado[conteudo["id"]] = {"item_id": no["id"], "valores": valores}
        if not pagina["pageInfo"]["hasNextPage"]:
            return resultado
        depois = pagina["pageInfo"]["endCursor"]


def adicionar_item(gh: GitHub, projeto_id: str, conteudo_id: str) -> str:
    """Adiciona issue/PR ao Project. É idempotente: se já estiver lá, devolve o item existente."""
    return gh.graphql(M_ADICIONAR_ITEM, {"projeto": projeto_id, "conteudo": conteudo_id})["addProjectV2ItemById"]["item"]["id"]


def definir_select(gh: GitHub, projeto_id: str, item_id: str, campo_id: str, opcao_id: str) -> None:
    gh.graphql(M_VALOR_SELECT, {"projeto": projeto_id, "item": item_id, "campo": campo_id, "opcao": opcao_id})


def definir_numero(gh: GitHub, projeto_id: str, item_id: str, campo_id: str, numero: float) -> None:
    gh.graphql(M_VALOR_NUMERO, {"projeto": projeto_id, "item": item_id, "campo": campo_id, "numero": float(numero)})


__all__ = [
    "ErroGraphQL", "normalizar", "projetos_do_dono", "projeto_por_numero", "campos", "opcao",
    "criar_campo_select", "criar_campo_numero", "atualizar_opcoes", "itens", "adicionar_item",
    "definir_select", "definir_numero",
]
