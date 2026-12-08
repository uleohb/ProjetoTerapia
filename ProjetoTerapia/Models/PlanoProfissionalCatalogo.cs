namespace ProjetoTerapia.Models
{
    public static class PlanoProfissionalCatalogo
    {
        // =====================================================
        // BÁSICO
        // =====================================================

        public static readonly
            PlanoProfissionalDefinicao Basico =
                new()
                {
                    Tipo =
                        PlanoProfissionalTipo
                            .Basico,

                    Codigo =
                        "BASICO",

                    Nome =
                        "Plano Básico",

                    Subtitulo =
                        "Organização e conexão profissional.",

                    Chamada =
                        "Organize.",

                    ValorMensal =
                        71.90m,

                    ValorAnual =
                        862.80m,

                    DiasTesteGratis =
                        7,

                    Recursos =
                        new HashSet<
                            RecursoPlanoProfissional>
                        {
                            RecursoPlanoProfissional
                                .AcessoPlataforma,

                            RecursoPlanoProfissional
                                .ComunidadeProfissionais,

                            RecursoPlanoProfissional
                                .AgendaInteligente,

                            RecursoPlanoProfissional
                                .PainelGerenciamento,

                            RecursoPlanoProfissional
                                .PerfilProfissional,

                            RecursoPlanoProfissional
                                .AvaliacaoBemEstarEmocional
                        },

                    /*
                     * A comunidade ainda será
                     * estruturada posteriormente.
                     */
                    RecursosEmBreve =
                        new HashSet<
                            RecursoPlanoProfissional>
                        {
                            RecursoPlanoProfissional
                                .ComunidadeProfissionais
                        }
                };


        // =====================================================
        // INTERMEDIÁRIO
        // =====================================================

        public static readonly
            PlanoProfissionalDefinicao Intermediario =
                new()
                {
                    Tipo =
                        PlanoProfissionalTipo
                            .Intermediario,

                    Codigo =
                        "INTERMEDIARIO",

                    Nome =
                        "Plano Intermediário",

                    Subtitulo =
                        "Mais visibilidade e presença digital.",

                    Chamada =
                        "Seja encontrado.",

                    ValorMensal =
                        93.50m,

                    ValorAnual =
                        1122.00m,

                    DiasTesteGratis =
                        7,

                    Recursos =
                        new HashSet<
                            RecursoPlanoProfissional>
                        {
                            // BÁSICO

                            RecursoPlanoProfissional
                                .AcessoPlataforma,

                            RecursoPlanoProfissional
                                .ComunidadeProfissionais,

                            RecursoPlanoProfissional
                                .AgendaInteligente,

                            RecursoPlanoProfissional
                                .PainelGerenciamento,

                            RecursoPlanoProfissional
                                .PerfilProfissional,

                            RecursoPlanoProfissional
                                .AvaliacaoBemEstarEmocional,


                            // INTERMEDIÁRIO

                            RecursoPlanoProfissional
                                .DestaqueBuscas,

                            RecursoPlanoProfissional
                                .LinkPersonalizado,

                            RecursoPlanoProfissional
                                .WhatsApp,

                            RecursoPlanoProfissional
                                .CadastroPacientes,

                            RecursoPlanoProfissional
                                .LembretesConsultas,

                            RecursoPlanoProfissional
                                .VideoApresentacao,

                            RecursoPlanoProfissional
                                .GaleriaFotos,

                            RecursoPlanoProfissional
                                .QrCodePersonalizado,

                            RecursoPlanoProfissional
                                .RelatorioVisualizacoes,

                            RecursoPlanoProfissional
                                .RelatorioContatos,

                            RecursoPlanoProfissional
                                .MateriaisEducativos
                        },

                    /*
                     * Recursos que fazem parte
                     * comercialmente do plano,
                     * mas ainda serão desenvolvidos.
                     */
                    RecursosEmBreve =
                        new HashSet<
                            RecursoPlanoProfissional>
                        {
                            RecursoPlanoProfissional
                                .ComunidadeProfissionais,

                            RecursoPlanoProfissional
                                .DestaqueBuscas,

                            RecursoPlanoProfissional
                                .LinkPersonalizado,

                            RecursoPlanoProfissional
                                .CadastroPacientes,

                            RecursoPlanoProfissional
                                .LembretesConsultas,

                            RecursoPlanoProfissional
                                .GaleriaFotos,

                            RecursoPlanoProfissional
                                .QrCodePersonalizado,

                            RecursoPlanoProfissional
                                .MateriaisEducativos
                        }
                };


        // =====================================================
        // PREMIUM
        // =====================================================

        public static readonly
            PlanoProfissionalDefinicao Premium =
                new()
                {
                    Tipo =
                        PlanoProfissionalTipo
                            .Premium,

                    Codigo =
                        "PREMIUM",

                    Nome =
                        "Plano Premium",

                    Subtitulo =
                        "Visibilidade, autoridade e crescimento profissional.",

                    Chamada =
                        "Amplie sua presença profissional.",

                    ValorMensal =
                        107.90m,

                    ValorAnual =
                        1294.80m,

                    DiasTesteGratis =
                        7,

                    Recursos =
                        new HashSet<
                            RecursoPlanoProfissional>
                        {
                            // =================================================
                            // BÁSICO
                            // =================================================

                            RecursoPlanoProfissional
                                .AcessoPlataforma,

                            RecursoPlanoProfissional
                                .ComunidadeProfissionais,

                            RecursoPlanoProfissional
                                .AgendaInteligente,

                            RecursoPlanoProfissional
                                .PainelGerenciamento,

                            RecursoPlanoProfissional
                                .PerfilProfissional,

                            RecursoPlanoProfissional
                                .AvaliacaoBemEstarEmocional,


                            // =================================================
                            // INTERMEDIÁRIO
                            // =================================================

                            RecursoPlanoProfissional
                                .DestaqueBuscas,

                            RecursoPlanoProfissional
                                .LinkPersonalizado,

                            RecursoPlanoProfissional
                                .WhatsApp,

                            RecursoPlanoProfissional
                                .CadastroPacientes,

                            RecursoPlanoProfissional
                                .LembretesConsultas,

                            RecursoPlanoProfissional
                                .VideoApresentacao,

                            RecursoPlanoProfissional
                                .GaleriaFotos,

                            RecursoPlanoProfissional
                                .QrCodePersonalizado,

                            RecursoPlanoProfissional
                                .RelatorioVisualizacoes,

                            RecursoPlanoProfissional
                                .RelatorioContatos,

                            RecursoPlanoProfissional
                                .MateriaisEducativos,


                            // =================================================
                            // PREMIUM
                            // =================================================

                            RecursoPlanoProfissional
                                .PrioridadeDestaquePublicitario,

                            RecursoPlanoProfissional
                                .CampanhasAlinhaVida,

                            RecursoPlanoProfissional
                                .PaginaProfissionalPersonalizada,

                            RecursoPlanoProfissional
                                .DivulgacaoRedesSociais,

                            RecursoPlanoProfissional
                                .PodcastsEntrevistas,

                            RecursoPlanoProfissional
                                .Lives,

                            RecursoPlanoProfissional
                                .ArtigosEducativos,

                            RecursoPlanoProfissional
                                .AulasPosicionamentoDigital,

                            RecursoPlanoProfissional
                                .AulasTreinamentosExclusivos,

                            RecursoPlanoProfissional
                                .EncontrosOnline,

                            RecursoPlanoProfissional
                                .OrientacoesPublicidadeMedica,

                            RecursoPlanoProfissional
                                .OrientacoesPlanosAcompanhamento,

                            RecursoPlanoProfissional
                                .RelatoriosAvancados,

                            RecursoPlanoProfissional
                                .SuportePrioritario,

                            RecursoPlanoProfissional
                                .AcessoAntecipado,

                            RecursoPlanoProfissional
                                .AssistentePlataforma
                        },

                    /*
                     * Benefícios Premium que serão
                     * apresentados como "Em breve".
                     */
                    RecursosEmBreve =
                        new HashSet<
                            RecursoPlanoProfissional>
                        {
                            RecursoPlanoProfissional
                                .ComunidadeProfissionais,

                            RecursoPlanoProfissional
                                .DestaqueBuscas,

                            RecursoPlanoProfissional
                                .LinkPersonalizado,

                            RecursoPlanoProfissional
                                .CadastroPacientes,

                            RecursoPlanoProfissional
                                .LembretesConsultas,

                            RecursoPlanoProfissional
                                .GaleriaFotos,

                            RecursoPlanoProfissional
                                .QrCodePersonalizado,

                            RecursoPlanoProfissional
                                .MateriaisEducativos,

                            RecursoPlanoProfissional
                                .PrioridadeDestaquePublicitario,

                            RecursoPlanoProfissional
                                .CampanhasAlinhaVida,

                            RecursoPlanoProfissional
                                .PaginaProfissionalPersonalizada,

                            RecursoPlanoProfissional
                                .DivulgacaoRedesSociais,

                            RecursoPlanoProfissional
                                .PodcastsEntrevistas,

                            RecursoPlanoProfissional
                                .Lives,

                            RecursoPlanoProfissional
                                .ArtigosEducativos,

                            RecursoPlanoProfissional
                                .AulasPosicionamentoDigital,

                            RecursoPlanoProfissional
                                .AulasTreinamentosExclusivos,

                            RecursoPlanoProfissional
                                .EncontrosOnline,

                            RecursoPlanoProfissional
                                .OrientacoesPublicidadeMedica,

                            RecursoPlanoProfissional
                                .OrientacoesPlanosAcompanhamento,

                            RecursoPlanoProfissional
                                .RelatoriosAvancados,

                            RecursoPlanoProfissional
                                .AssistentePlataforma
                        }
                };


        // =====================================================
        // PLANO LEGADO
        // =====================================================

        /*
         * NÃO aparece para novas assinaturas.
         *
         * Mantém compatibilidade com profissionais
         * que ainda estejam usando o plano antigo
         * "Plano Profissional Anual".
         */
        public static readonly
            PlanoProfissionalDefinicao Legado =
                CriarPlanoLegado();


        // =====================================================
        // PLANOS DISPONÍVEIS PARA VENDA
        // =====================================================

        public static IReadOnlyList<
            PlanoProfissionalDefinicao>
            PlanosDisponiveis
        { get; } =
            new List<
                PlanoProfissionalDefinicao>
            {
                Basico,
                Intermediario,
                Premium
            };


        // =====================================================
        // BUSCAR POR TIPO
        // =====================================================

        public static
            PlanoProfissionalDefinicao?
            Obter(
                PlanoProfissionalTipo tipo)
        {
            return tipo switch
            {
                PlanoProfissionalTipo
                    .Basico
                    => Basico,

                PlanoProfissionalTipo
                    .Intermediario
                    => Intermediario,

                PlanoProfissionalTipo
                    .Premium
                    => Premium,

                PlanoProfissionalTipo
                    .Legado
                    => Legado,

                _ =>
                    null
            };
        }


        // =====================================================
        // IDENTIFICAR POR NOME
        // =====================================================

        public static
            PlanoProfissionalTipo
            IdentificarTipo(
                string? nomePlano)
        {
            if (string.IsNullOrWhiteSpace(
                nomePlano))
            {
                return PlanoProfissionalTipo
                    .Nenhum;
            }


            var nome =
                nomePlano
                    .Trim()
                    .ToUpperInvariant();


            if (nome.Contains(
                "PREMIUM"))
            {
                return PlanoProfissionalTipo
                    .Premium;
            }


            if (nome.Contains(
                    "INTERMEDI") ||
                nome.Contains(
                    "INTERMEDIÁRIO"))
            {
                return PlanoProfissionalTipo
                    .Intermediario;
            }


            if (nome.Contains(
                    "BASICO") ||
                nome.Contains(
                    "BÁSICO"))
            {
                return PlanoProfissionalTipo
                    .Basico;
            }


            /*
             * Plano antigo.
             */
            if (nome.Contains(
                    "PLANO PROFISSIONAL ANUAL") ||
                nome.Contains(
                    "PLANO PROFISSIONAL"))
            {
                return PlanoProfissionalTipo
                    .Legado;
            }


            return PlanoProfissionalTipo
                .Nenhum;
        }


        // =====================================================
        // OBTER POR NOME
        // =====================================================

        public static
            PlanoProfissionalDefinicao?
            ObterPorNome(
                string? nomePlano)
        {
            var tipo =
                IdentificarTipo(
                    nomePlano
                );


            return Obter(
                tipo
            );
        }


        // =====================================================
        // DISPONIBILIDADE DO RECURSO
        // =====================================================

        public static
            DisponibilidadeRecursoPlano
            ObterDisponibilidade(
                string? nomePlano,
                RecursoPlanoProfissional recurso)
        {
            var plano =
                ObterPorNome(
                    nomePlano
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
        // RECURSO LIBERADO
        // =====================================================

        public static bool TemRecursoLiberado(
            string? nomePlano,
            RecursoPlanoProfissional recurso)
        {
            return ObterDisponibilidade(
                    nomePlano,
                    recurso
                )
                ==
                DisponibilidadeRecursoPlano
                    .Liberado;
        }


        // =====================================================
        // RECURSO PERTENCE AO PLANO
        // =====================================================

        public static bool PossuiRecurso(
            string? nomePlano,
            RecursoPlanoProfissional recurso)
        {
            var plano =
                ObterPorNome(
                    nomePlano
                );


            return plano != null &&
                   plano.PossuiRecurso(
                       recurso
                   );
        }


        // =====================================================
        // PLANO MÍNIMO DO RECURSO
        // =====================================================

        public static
            PlanoProfissionalDefinicao?
            ObterPlanoMinimo(
                RecursoPlanoProfissional recurso)
        {
            foreach (
                var plano
                in PlanosDisponiveis)
            {
                if (plano.PossuiRecurso(
                    recurso))
                {
                    return plano;
                }
            }


            return null;
        }


        // =====================================================
        // PLANO LEGADO
        // =====================================================

        private static
            PlanoProfissionalDefinicao
            CriarPlanoLegado()
        {
            /*
             * Une os recursos existentes nos
             * três planos.
             *
             * O objetivo é evitar que uma conta
             * antiga perca funcionalidades durante
             * a migração.
             */

            var recursos =
                new HashSet<
                    RecursoPlanoProfissional>();


            foreach (
                var recurso
                in Basico.Recursos)
            {
                recursos.Add(
                    recurso
                );
            }


            foreach (
                var recurso
                in Intermediario.Recursos)
            {
                recursos.Add(
                    recurso
                );
            }


            foreach (
                var recurso
                in Premium.Recursos)
            {
                recursos.Add(
                    recurso
                );
            }


            var recursosEmBreve =
                new HashSet<
                    RecursoPlanoProfissional>();


            foreach (
                var recurso
                in Basico.RecursosEmBreve)
            {
                recursosEmBreve.Add(
                    recurso
                );
            }


            foreach (
                var recurso
                in Intermediario.RecursosEmBreve)
            {
                recursosEmBreve.Add(
                    recurso
                );
            }


            foreach (
                var recurso
                in Premium.RecursosEmBreve)
            {
                recursosEmBreve.Add(
                    recurso
                );
            }


            return new PlanoProfissionalDefinicao
            {
                Tipo =
                    PlanoProfissionalTipo
                        .Legado,

                Codigo =
                    "LEGADO",

                Nome =
                    "Plano Profissional Anual",

                Subtitulo =
                    "Plano anterior do AlinhaVIDA.",

                Chamada =
                    "Plano legado.",

                ValorMensal =
                    37.50m,

                ValorAnual =
                    450.00m,

                DiasTesteGratis =
                    7,

                DisponivelParaVenda =
                    false,

                Recursos =
                    recursos,

                RecursosEmBreve =
                    recursosEmBreve
            };
        }
    }
}