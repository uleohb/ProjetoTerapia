namespace ProjetoTerapia.Models
{
    public enum RecursoPlanoProfissional
    {
        // =====================================================
        // BÁSICO
        // =====================================================

        AcessoPlataforma = 1,

        ComunidadeProfissionais = 2,

        AgendaInteligente = 3,

        PainelGerenciamento = 4,

        PerfilProfissional = 5,

        AvaliacaoBemEstarEmocional = 6,


        // =====================================================
        // INTERMEDIÁRIO
        // =====================================================

        DestaqueBuscas = 20,

        LinkPersonalizado = 21,

        WhatsApp = 22,

        CadastroPacientes = 23,

        LembretesConsultas = 24,

        VideoApresentacao = 25,

        GaleriaFotos = 26,

        QrCodePersonalizado = 27,

        RelatorioVisualizacoes = 28,

        RelatorioContatos = 29,

        MateriaisEducativos = 30,


        // =====================================================
        // PREMIUM
        // =====================================================

        PrioridadeDestaquePublicitario = 50,

        CampanhasAlinhaVida = 51,

        PaginaProfissionalPersonalizada = 52,

        DivulgacaoRedesSociais = 53,

        PodcastsEntrevistas = 54,

        Lives = 55,

        ArtigosEducativos = 56,

        AulasPosicionamentoDigital = 57,

        AulasTreinamentosExclusivos = 58,

        EncontrosOnline = 59,

        OrientacoesPublicidadeMedica = 60,

        OrientacoesPlanosAcompanhamento = 61,

        RelatoriosAvancados = 62,

        SuportePrioritario = 63,

        AcessoAntecipado = 64,


        // =====================================================
        // RECURSO FUTURO
        // =====================================================

        /*
         * Assistente interno do AlinhaVIDA.
         *
         * Futuramente ajudará o profissional
         * com dúvidas sobre:
         *
         * - uso da plataforma;
         * - agenda;
         * - perfil;
         * - recursos;
         * - financeiro;
         * - organização do atendimento.
         *
         * Não substituirá suporte humano.
         */
        AssistentePlataforma = 70
    }
}