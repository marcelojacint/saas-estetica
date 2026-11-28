// Sugere o endereço da página enquanto a dona digita o nome do espaço (spec 037, R5).
// É a mesma regra do EnderecoDoEstabelecimento.Sugerir. O servidor confere tudo de novo e, sem este
// script, usa a sugestão quando o endereço chega vazio.
(() => {
  "use strict";

  const TAMANHO_MAXIMO = 60;
  const nome = document.querySelector("[data-nome-do-espaco]");
  const endereco = document.querySelector("[data-endereco]");
  if (!nome || !endereco) return;

  const sugerir = (texto) => {
    const sugestao = texto
      .normalize("NFD")
      .replace(/\p{Mn}/gu, "")
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, "-")
      .replace(/^-+|-+$/g, "");
    return sugestao.length <= TAMANHO_MAXIMO ? sugestao : sugestao.slice(0, TAMANHO_MAXIMO).replace(/-+$/, "");
  };

  // Depois que a dona escreve o endereço por conta própria, o nome para de mexer nele. Apagar tudo volta a sugerir.
  let escritoPelaDona = endereco.value !== "" && endereco.value !== sugerir(nome.value);
  endereco.addEventListener("input", () => {
    escritoPelaDona = endereco.value !== "";
  });
  nome.addEventListener("input", () => {
    if (!escritoPelaDona) endereco.value = sugerir(nome.value);
  });
})();
