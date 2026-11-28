"""Cliente mínimo da API do GitHub (REST + GraphQL) usando só a biblioteca padrão.

Trata limite de taxa (primário e secundário), erros 5xx e paginação por cabeçalho Link.
"""
from __future__ import annotations

import json
import re
import time
import urllib.error
import urllib.request

API = "https://api.github.com"


class ErroGitHub(Exception):
    def __init__(self, status: int, corpo: str, metodo: str, url: str):
        self.status = status
        self.corpo = corpo
        super().__init__(f"{metodo} {url} → HTTP {status}: {corpo[:500]}")


class ErroGraphQL(Exception):
    def __init__(self, erros):
        self.erros = erros
        super().__init__(json.dumps(erros, ensure_ascii=False)[:1000])


def _proximo_link(cabecalho: str | None) -> str | None:
    if not cabecalho:
        return None
    m = re.search(r'<([^>]+)>;\s*rel="next"', cabecalho)
    return m.group(1) if m else None


class GitHub:
    def __init__(self, token: str, pausa_escrita: float = 1.0):
        self.token = token
        self.pausa_escrita = pausa_escrita

    # ── baixo nível ─────────────────────────────────────────────
    def _espera_limite(self, headers, tentativa: int) -> int:
        retry_after = headers.get("Retry-After")
        if retry_after and retry_after.isdigit():
            return int(retry_after) + 1
        if headers.get("X-RateLimit-Remaining") == "0" and headers.get("X-RateLimit-Reset"):
            return max(5, int(headers["X-RateLimit-Reset"]) - int(time.time()) + 5)
        return 60 * (tentativa + 1)

    def requisicao(self, metodo: str, url: str, corpo=None, tentativas: int = 6, pausar: bool | None = None):
        """Faz a requisição. Escritas ganham uma pausa curta (boa prática contra o limite secundário)."""
        if pausar is None:
            pausar = metodo != "GET"
        if not url.startswith("http"):
            url = API + url
        dados = json.dumps(corpo).encode() if corpo is not None else None
        for tentativa in range(tentativas):
            headers = {
                "Authorization": f"Bearer {self.token}",
                "Accept": "application/vnd.github+json",
                "X-GitHub-Api-Version": "2022-11-28",
                "User-Agent": "saas-estetica-bootstrap",
            }
            if dados is not None:
                headers["Content-Type"] = "application/json"
            req = urllib.request.Request(url, data=dados, method=metodo, headers=headers)
            try:
                with urllib.request.urlopen(req, timeout=60) as resp:
                    texto = resp.read().decode()
                    if pausar:
                        time.sleep(self.pausa_escrita)
                    return (json.loads(texto) if texto else None), resp.headers
            except urllib.error.HTTPError as e:
                texto = e.read().decode(errors="replace")
                eh_limite = e.code in (403, 429) and (
                    "rate limit" in texto.lower() or e.headers.get("Retry-After") is not None
                )
                if eh_limite and tentativa < tentativas - 1:
                    espera = self._espera_limite(e.headers, tentativa)
                    print(f"  … limite de taxa do GitHub; aguardando {espera}s", flush=True)
                    time.sleep(espera)
                    continue
                if e.code >= 500 and tentativa < tentativas - 1:
                    time.sleep(5 * (tentativa + 1))
                    continue
                raise ErroGitHub(e.code, texto, metodo, url) from None
            except urllib.error.URLError:
                if tentativa < tentativas - 1:
                    time.sleep(5 * (tentativa + 1))
                    continue
                raise
        raise RuntimeError("tentativas esgotadas")

    # ── REST ────────────────────────────────────────────────────
    def get(self, caminho: str):
        return self.requisicao("GET", caminho)[0]

    def post(self, caminho: str, corpo):
        return self.requisicao("POST", caminho, corpo)[0]

    def patch(self, caminho: str, corpo):
        return self.requisicao("PATCH", caminho, corpo)[0]

    def paginar(self, caminho: str) -> list:
        sep = "&" if "?" in caminho else "?"
        url = f"{API}{caminho}{sep}per_page=100"
        itens: list = []
        while url:
            dados, headers = self.requisicao("GET", url)
            itens.extend(dados or [])
            url = _proximo_link(headers.get("Link"))
        return itens

    # ── GraphQL ─────────────────────────────────────────────────
    def graphql(self, consulta: str, variaveis: dict | None = None, tentativas: int = 6) -> dict:
        eh_mutacao = consulta.lstrip().startswith("mutation")
        for tentativa in range(tentativas):
            dados, _ = self.requisicao(
                "POST", "/graphql", {"query": consulta, "variables": variaveis or {}}, pausar=eh_mutacao
            )
            erros = (dados or {}).get("errors")
            if erros:
                if any(err.get("type") == "RATE_LIMITED" for err in erros) and tentativa < tentativas - 1:
                    print("  … limite de taxa do GraphQL; aguardando 60s", flush=True)
                    time.sleep(60)
                    continue
                raise ErroGraphQL(erros)
            return dados["data"]
        raise RuntimeError("tentativas esgotadas no GraphQL")
