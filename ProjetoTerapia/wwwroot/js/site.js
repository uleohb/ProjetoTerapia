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
                     * e usa fallback.
                     */

                }

            }


            /*
             * Caso não exista uma página anterior
             * do próprio site.
             */

            window.location.href =
                fallback;

        }
    );

}