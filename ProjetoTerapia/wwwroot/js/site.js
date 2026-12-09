"use strict";

/*
=========================================================
ALINHAVIDA
JAVASCRIPT GLOBAL
=========================================================
*/


document.addEventListener(
    "DOMContentLoaded",
    function () {

        configurarBotaoVoltar();

        configurarCabecalho();

    }
);


/*
=========================================================
BOTÃO VOLTAR GLOBAL
=========================================================

Objetivo:

Painel
→ Agenda
→ Voltar
→ Painel

Perfil
→ Conteúdo
→ Voltar
→ Perfil

Escolha de plano
→ Pagamento
→ Voltar
→ Escolha de plano

Caso a página tenha sido aberta diretamente,
o botão usa a URL fallback.
=========================================================
*/

function configurarBotaoVoltar() {

    const botao =
        document.querySelector(
            "[data-av-voltar]"
        );


    if (!botao) {

        return;

    }


    botao.addEventListener(
        "click",
        function () {

            const fallback =
                botao.dataset.fallbackUrl
                || "/";


            /*
             * Verifica de onde o usuário veio.
             */

            const referencia =
                document.referrer;


            if (referencia) {

                try {

                    const origemAnterior =
                        new URL(
                            referencia
                        );


                    /*
                     * Se veio de uma página
                     * do próprio AlinhaVIDA,
                     * volta normalmente.
                     */

                    if (
                        origemAnterior.origin ===
                        window.location.origin
                    ) {

                        window.history.back();

                        return;

                    }

                }
                catch {

                    /*
                     * Ignora URL inválida
                     * e utiliza fallback.
                     */

                }

            }


            /*
             * Caso não exista página anterior
             * do próprio site.
             */

            window.location.href =
                fallback;

        }
    );

}


/*
=========================================================
CABEÇALHO GLOBAL
=========================================================

O cabeçalho permanece fixo durante a navegação.

Quando o usuário rola a página, acrescentamos uma classe
apenas para aumentar levemente o contraste e a sombra.
=========================================================
*/

function configurarCabecalho() {

    const cabecalho =
        document.getElementById(
            "avHeader"
        );


    if (!cabecalho) {

        return;

    }


    function atualizarCabecalho() {

        if (window.scrollY > 12) {

            cabecalho.classList.add(
                "av-header-scrolled"
            );

        }
        else {

            cabecalho.classList.remove(
                "av-header-scrolled"
            );

        }

    }


    /*
     * Executa uma vez ao abrir a página.
     */

    atualizarCabecalho();


    /*
     * E acompanha a rolagem.
     */

    window.addEventListener(
        "scroll",
        atualizarCabecalho,
        {
            passive: true
        }
    );

}