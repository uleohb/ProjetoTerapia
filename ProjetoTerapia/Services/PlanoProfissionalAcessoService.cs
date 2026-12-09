using ProjetoTerapia.Models;

namespace ProjetoTerapia.Services
{
    public static class PlanoProfissionalAcessoService
    {
        // =====================================================
        // PLANO ATIVO
        // =====================================================

        /*
         * Esta é a regra central para saber se a clínica
         * possui um plano atualmente utilizável.
         *
         * PerfilCompleto NÃO interfere aqui.
         *
         * Um profissional pode acessar seu painel mesmo
         * enquanto ainda termina o preenchimento do perfil.
         */
        public static bool PlanoEstaAtivo(
            Clinica? clinica)
        {
            if (clinica == null)
            {
                return false;
            }


            if (!clinica.Pago)
            {
                return false;
            }


            /*
             * Algumas contas antigas podem não possuir
             * DataVencimento.
             *
             * Se Pago = true e não existe vencimento,
             * mantemos o acesso por compatibilidade.
             */
            if (!clinica.DataVencimento.HasValue)
            {
                return true;
            }


            return clinica
                .DataVencimento
                .Value
                .Date
                >=
                DateTime.Today;
        }


        // =====================================================
        // PLANO VENCIDO
        // =====================================================

        public static bool PlanoEstaVencido(
            Clinica? clinica)
        {
            if (clinica == null)
            {
                return false;
            }


            if (!clinica.Pago)
            {
                return false;
            }


            if (!clinica.DataVencimento.HasValue)
            {
                return false;
            }


            return clinica
                .DataVencimento
                .Value
                .Date
                <
                DateTime.Today;
        }


        // =====================================================
        // TIPO DO PLANO
        // =====================================================

        /*
         * Retorna o tipo REAL de plano que deve ser usado
         * para as permissões.
         */
        public static PlanoProfissionalTipo ObterTipoPlano(
            Clinica? clinica)
        {
            if (!PlanoEstaAtivo(
                clinica))
            {
                return PlanoProfissionalTipo
                    .Nenhum;
            }


            if (clinica == null)
            {
                return PlanoProfissionalTipo
                    .Nenhum;
            }


            var tipo =
                PlanoProfissionalCatalogo
                    .IdentificarTipo(
                        clinica.NomePlano
                    );


            /*
             * Compatibilidade com contas antigas.
             *
             * Se a conta está paga e ativa,
             * mas não conseguimos identificar
             * Básico / Intermediário / Premium,
             * tratamos como plano legado.
             *
             * Isso evita bloquear profissionais
             * antigos durante a migração.
             */
            if (tipo ==
                PlanoProfissionalTipo.Nenhum)
            {
                return PlanoProfissionalTipo
                    .Legado;
            }


            return tipo;
        }


        // =====================================================
        // DEFINIÇÃO DO PLANO
        // =====================================================

        public static PlanoProfissionalDefinicao?
            ObterPlano(
                Clinica? clinica)
        {
            var tipo =
                ObterTipoPlano(
                    clinica
                );


            if (tipo ==
                PlanoProfissionalTipo.Nenhum)
            {
                return null;
            }


            return PlanoProfissionalCatalogo
                .Obter(
                    tipo
                );
        }


        // =====================================================
        // NOME DO PLANO
        // =====================================================

        public static string ObterNomePlano(
            Clinica? clinica)
        {
            var plano =
                ObterPlano(
                    clinica
                );


            if (plano == null)
            {
                return "Nenhum plano ativo";
            }


            return plano.Tipo switch
            {
                PlanoProfissionalTipo.Basico =>
                    "Plano Básico",

                PlanoProfissionalTipo.Intermediario =>
                    "Plano Intermediário",

                PlanoProfissionalTipo.Premium =>
                    "Plano Premium",

                PlanoProfissionalTipo.Legado =>
                    "Plano Profissional",

                _ =>
                    plano.Nome
            };
        }


        // =====================================================
        // RECURSO PERTENCE AO PLANO
        // =====================================================

        /*
         * Esta função responde:
         *
         * "Esse benefício faz parte comercialmente
         * do plano?"
         *
         * Um recurso EmBreve também retorna true aqui.
         */
        public static bool PossuiRecurso(
            Clinica? clinica,
            RecursoPlanoProfissional recurso)
        {
            var plano =
                ObterPlano(
                    clinica
                );


            if (plano == null)
            {
                return false;
            }


            return plano
                .PossuiRecurso(
                    recurso
                );
        }


        // =====================================================
        // DISPONIBILIDADE
        // =====================================================

        /*
         * Resultado possível:
         *
         * Liberado
         * EmBreve
         * Bloqueado
         */
        public static DisponibilidadeRecursoPlano
            ObterDisponibilidade(
                Clinica? clinica,
                RecursoPlanoProfissional recurso)
        {
            /*
             * Sem plano ativo:
             * tudo fica bloqueado.
             */
            if (!PlanoEstaAtivo(
                clinica))
            {
                return DisponibilidadeRecursoPlano
                    .Bloqueado;
            }


            var plano =
                ObterPlano(
                    clinica
                );


            if (plano == null)
            {
                return DisponibilidadeRecursoPlano
                    .Bloqueado;
            }


            return plano
                .ObterDisponibilidade(
                    recurso
                );
        }


        // =====================================================
        // ACESSO REAL
        // =====================================================

        /*
         * ESTA é a função que vamos utilizar para
         * proteger páginas e ferramentas.
         *
         * Somente Liberado retorna true.
         *
         * EmBreve NÃO libera acesso.
         * Bloqueado NÃO libera acesso.
         */
        public static bool TemAcesso(
            Clinica? clinica,
            RecursoPlanoProfissional recurso)
        {
            return ObterDisponibilidade(
                    clinica,
                    recurso
                )
                ==
                DisponibilidadeRecursoPlano
                    .Liberado;
        }


        // =====================================================
        // EM BREVE
        // =====================================================

        public static bool EstaEmBreve(
            Clinica? clinica,
            RecursoPlanoProfissional recurso)
        {
            return ObterDisponibilidade(
                    clinica,
                    recurso
                )
                ==
                DisponibilidadeRecursoPlano
                    .EmBreve;
        }


        // =====================================================
        // BLOQUEADO
        // =====================================================

        public static bool EstaBloqueado(
            Clinica? clinica,
            RecursoPlanoProfissional recurso)
        {
            return ObterDisponibilidade(
                    clinica,
                    recurso
                )
                ==
                DisponibilidadeRecursoPlano
                    .Bloqueado;
        }


        // =====================================================
        // PLANO MÍNIMO
        // =====================================================

        /*
         * Exemplo:
         *
         * WhatsApp
         * -> Intermediário
         *
         * Relatórios avançados
         * -> Premium
         */
        public static PlanoProfissionalDefinicao?
            ObterPlanoMinimo(
                RecursoPlanoProfissional recurso)
        {
            return PlanoProfissionalCatalogo
                .ObterPlanoMinimo(
                    recurso
                );
        }


        // =====================================================
        // NOME DO PLANO MÍNIMO
        // =====================================================

        public static string ObterNomePlanoMinimo(
            RecursoPlanoProfissional recurso)
        {
            var plano =
                ObterPlanoMinimo(
                    recurso
                );


            if (plano == null)
            {
                return "";
            }


            return plano.Tipo switch
            {
                PlanoProfissionalTipo.Basico =>
                    "Básico",

                PlanoProfissionalTipo.Intermediario =>
                    "Intermediário",

                PlanoProfissionalTipo.Premium =>
                    "Premium",

                _ =>
                    plano.Nome
            };
        }


        // =====================================================
        // NÍVEL NUMÉRICO
        // =====================================================

        /*
         * Usado quando precisarmos comparar planos.
         *
         * Básico       = 1
         * Intermediário = 2
         * Premium      = 3
         *
         * O Legado recebe nível 3 para preservar
         * os acessos das contas antigas.
         */
        public static int ObterNivelPlano(
            Clinica? clinica)
        {
            var tipo =
                ObterTipoPlano(
                    clinica
                );


            return tipo switch
            {
                PlanoProfissionalTipo.Basico =>
                    1,

                PlanoProfissionalTipo.Intermediario =>
                    2,

                PlanoProfissionalTipo.Premium =>
                    3,

                PlanoProfissionalTipo.Legado =>
                    3,

                _ =>
                    0
            };
        }


        // =====================================================
        // COMPARAR COM TIPO
        // =====================================================

        public static bool PossuiNivelMinimo(
            Clinica? clinica,
            PlanoProfissionalTipo tipoMinimo)
        {
            var nivelAtual =
                ObterNivelPlano(
                    clinica
                );


            var nivelNecessario =
                tipoMinimo switch
                {
                    PlanoProfissionalTipo.Basico =>
                        1,

                    PlanoProfissionalTipo.Intermediario =>
                        2,

                    PlanoProfissionalTipo.Premium =>
                        3,

                    PlanoProfissionalTipo.Legado =>
                        3,

                    _ =>
                        0
                };


            if (nivelNecessario <= 0)
            {
                return false;
            }


            return nivelAtual >=
                   nivelNecessario;
        }


        // =====================================================
        // PERFIL PÚBLICO
        // =====================================================

        /*
         * Regra central para aparecer publicamente.
         *
         * Ter plano não é suficiente:
         *
         * - plano precisa estar ativo;
         * - perfil precisa estar completo;
         * - profissional precisa permitir exibição.
         */
        public static bool PodeAparecerPublicamente(
            Clinica? clinica)
        {
            if (clinica == null)
            {
                return false;
            }


            return
                PlanoEstaAtivo(
                    clinica
                )
                &&
                clinica.PerfilCompleto
                &&
                clinica.ExibirPublicamente;
        }


        // =====================================================
        // RESUMO DO RECURSO
        // =====================================================

        /*
         * Método útil para o painel.
         *
         * Exemplo:
         *
         * "Liberado"
         * "Em breve"
         * "Disponível no Intermediário"
         * "Disponível no Premium"
         */
        public static string ObterTextoDisponibilidade(
            Clinica? clinica,
            RecursoPlanoProfissional recurso)
        {
            var disponibilidade =
                ObterDisponibilidade(
                    clinica,
                    recurso
                );


            if (
                disponibilidade ==
                DisponibilidadeRecursoPlano.Liberado
            )
            {
                return "Liberado";
            }


            if (
                disponibilidade ==
                DisponibilidadeRecursoPlano.EmBreve
            )
            {
                return "Em breve";
            }


            var planoMinimo =
                ObterNomePlanoMinimo(
                    recurso
                );


            if (string.IsNullOrWhiteSpace(
                planoMinimo))
            {
                return "Indisponível";
            }


            return
                $"Disponível no {planoMinimo}";
        }
    }
}