namespace ProjetoTerapia.Models
{
    public class PlanoProfissionalDefinicao
    {
        public PlanoProfissionalTipo Tipo { get; set; }


        public string Codigo { get; set; } = "";


        public string Nome { get; set; } = "";


        public string Subtitulo { get; set; } = "";


        public string Chamada { get; set; } = "";


        // =====================================================
        // PREÇOS
        // =====================================================

        /*
         * Valor mensal utilizado para apresentação comercial.
         *
         * O pagamento no cartão será feito pelo valor anual,
         * podendo posteriormente ser parcelado.
         */
        public decimal ValorMensal { get; set; }


        /*
         * Valor cheio anual.
         *
         * Utilizado para pagamento no cartão.
         */
        public decimal ValorAnual { get; set; }


        /*
         * Valor fixo do PIX anual à vista conforme a
         * tabela comercial oficial do AlinhaVIDA.
         *
         * Quando não houver valor fixo informado,
         * mantemos o cálculo de 10% apenas como fallback
         * para compatibilidade com planos legados.
         */
        public decimal? ValorPixFixo { get; set; }


        public decimal ValorPixAVista =>
            ValorPixFixo ??
            Math.Round(
                ValorAnual * 0.90m,
                2,
                MidpointRounding.AwayFromZero
            );


        public decimal EconomiaPix =>
            ValorAnual -
            ValorPixAVista;


        // =====================================================
        // TRIAL
        // =====================================================

        public int DiasTesteGratis { get; set; } = 7;


        // =====================================================
        // VENDA
        // =====================================================

        /*
         * false para planos internos/legados.
         */
        public bool DisponivelParaVenda { get; set; } = true;


        // =====================================================
        // RECURSOS
        // =====================================================

        public HashSet<RecursoPlanoProfissional>
            Recursos
        { get; set; }
            = new();


        /*
         * O recurso pertence ao plano,
         * porém ainda não está disponível
         * no lançamento.
         */
        public HashSet<RecursoPlanoProfissional>
            RecursosEmBreve
        { get; set; }
            = new();


        // =====================================================
        // MÉTODOS
        // =====================================================

        public bool PossuiRecurso(
            RecursoPlanoProfissional recurso)
        {
            return Recursos.Contains(
                recurso
            );
        }


        public bool RecursoEstaEmBreve(
            RecursoPlanoProfissional recurso)
        {
            return RecursosEmBreve.Contains(
                recurso
            );
        }


        public DisponibilidadeRecursoPlano
            ObterDisponibilidade(
                RecursoPlanoProfissional recurso)
        {
            if (!PossuiRecurso(
                recurso))
            {
                return DisponibilidadeRecursoPlano
                    .Bloqueado;
            }


            if (RecursoEstaEmBreve(
                recurso))
            {
                return DisponibilidadeRecursoPlano
                    .EmBreve;
            }


            return DisponibilidadeRecursoPlano
                .Liberado;
        }
    }
}