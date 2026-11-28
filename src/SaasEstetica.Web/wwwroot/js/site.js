// Avisos (toasts) e folha "Mais" do painel. Sem dependências. Regras em DESIGN.md.
(() => {
  "use strict";

  const TEMPO_DO_AVISO = 8000;

  function fecharAviso(aviso) {
    aviso.classList.add("aviso--saindo");
    setTimeout(() => aviso.remove(), 150);
  }

  // Sucesso e informação somem sozinhos; o tempo para enquanto o mouse ou o foco estão no aviso.
  function agendarSaida(aviso) {
    let restante = TEMPO_DO_AVISO;
    let inicio = 0;
    let temporizador = 0;
    const continuar = () => {
      inicio = Date.now();
      temporizador = setTimeout(() => fecharAviso(aviso), restante);
    };
    const pausar = () => {
      clearTimeout(temporizador);
      restante -= Date.now() - inicio;
    };
    aviso.addEventListener("mouseenter", pausar);
    aviso.addEventListener("mouseleave", continuar);
    aviso.addEventListener("focusin", pausar);
    aviso.addEventListener("focusout", continuar);
    continuar();
  }

  // Os avisos chegam prontos do servidor. O leitor de tela só anuncia o que entra numa região
  // ao vivo depois que a página carregou, então eles saem e voltam logo em seguida.
  for (const regiao of document.querySelectorAll(".avisos__regiao")) {
    const avisos = [...regiao.children];
    if (avisos.length === 0) continue;
    regiao.replaceChildren();
    setTimeout(() => {
      regiao.append(...avisos);
      avisos.filter((aviso) => !aviso.hasAttribute("data-fixo")).forEach(agendarSaida);
    }, 100);
  }

  document.addEventListener("click", (evento) => {
    const alvo = evento.target;
    if (!(alvo instanceof Element)) return;

    const fecharDoAviso = alvo.closest("[data-fechar-aviso]");
    if (fecharDoAviso) {
      fecharAviso(fecharDoAviso.closest(".aviso"));
      return;
    }

    const abrir = alvo.closest("[data-abrir]");
    if (abrir) {
      document.getElementById(abrir.dataset.abrir)?.showModal();
      return;
    }

    const fechar = alvo.closest("[data-fechar]");
    if (fechar) {
      fechar.closest("dialog")?.close();
      return;
    }

    // Clique no véu, fora da folha, também fecha.
    if (alvo instanceof HTMLDialogElement) {
      const area = alvo.getBoundingClientRect();
      const dentro = evento.clientX >= area.left && evento.clientX <= area.right
        && evento.clientY >= area.top && evento.clientY <= area.bottom;
      if (!dentro) alvo.close();
    }
  });
})();
