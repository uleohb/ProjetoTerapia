using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjetoTerapia.Models
{
    public class AssinaturaProfissional
    {
        public int Id { get; set; }


        // =====================================================
        // PROFISSIONAL
        // =====================================================

        public int? ClinicaId { get; set; }


        public Clinica? Clinica { get; set; }


        // =====================================================
        // IDENTIFICAÇÃO INTERNA
        // =====================================================

        [StringLength(100)]
        public string ExternalReference { get; set; } =
            "";


        /*
         * Exemplos novos:
         *
         * Plano Básico
         * Plano Intermediário
         * Plano Premium
         *
         * Compatibilidade:
         *
         * Plano Profissional Anual
         */
        [StringLength(120)]
        public string NomePlano { get; set; } =
            "Plano Profissional Anual";


        // =====================================================
        // TIPO DO PLANO
        // =====================================================

        /*
         * Calculado usando NomePlano.
         *
         * Não cria coluna no banco.
         */
        [NotMapped]
        public PlanoProfissionalTipo TipoPlano =>
            PlanoProfissionalCatalogo
                .IdentificarTipo(
                    NomePlano
                );


        [NotMapped]
        public PlanoProfissionalDefinicao?
            PlanoAtual =>
                PlanoProfissionalCatalogo
                    .ObterPorNome(
                        NomePlano
                    );


        // =====================================================
        // MERCADO PAGO
        // =====================================================

        [StringLength(150)]
        public string?
            MercadoPagoPreapprovalId
        { get; set; }


        [StringLength(150)]
        public string?
            MercadoPagoPlanId
        { get; set; }


        [StringLength(1000)]
        public string?
            LinkAutorizacao
        { get; set; }


        // =====================================================
        // STATUS
        // =====================================================

        [StringLength(50)]
        public string Status { get; set; } =
            "pending";


        public bool Ativa { get; set; } =
            false;


        public bool RenovacaoAutomatica { get; set; } =
            true;


        // =====================================================
        // VALOR
        // =====================================================

        /*
         * O valor será preenchido de acordo
         * com o plano selecionado.
         *
         * O padrão de R$ 450 é mantido
         * somente para compatibilidade
         * com registros antigos.
         */
        public decimal Valor { get; set; } =
            450.00m;


        [StringLength(10)]
        public string Moeda { get; set; } =
            "BRL";


        // =====================================================
        // RECORRÊNCIA
        // =====================================================

        public int Frequencia { get; set; } =
            12;


        [StringLength(20)]
        public string TipoFrequencia { get; set; } =
            "months";


        // =====================================================
        // TESTE GRÁTIS
        // =====================================================

        public int DiasTesteGratis { get; set; } =
            7;


        public DateTime?
            InicioTesteGratisUtc
        { get; set; }


        public DateTime?
            FimTesteGratisUtc
        { get; set; }


        // =====================================================
        // COBRANÇAS
        // =====================================================

        public DateTime?
            ProximaCobrancaUtc
        { get; set; }


        [StringLength(150)]
        public string?
            UltimoPagamentoId
        { get; set; }


        [StringLength(50)]
        public string?
            StatusUltimoPagamento
        { get; set; }


        public DateTime?
            DataUltimoPagamentoUtc
        { get; set; }


        // =====================================================
        // DATAS
        // =====================================================

        public DateTime
            DataCriacaoUtc
        { get; set; }
            =
            DateTime.UtcNow;


        public DateTime?
            DataAutorizacaoUtc
        { get; set; }


        public DateTime?
            DataAtualizacaoUtc
        { get; set; }


        public DateTime?
            DataCancelamentoUtc
        { get; set; }


        // =====================================================
        // OBSERVAÇÕES
        // =====================================================

        [StringLength(1000)]
        public string?
            Observacao
        { get; set; }


        // =====================================================
        // PERMISSÕES
        // =====================================================

        public DisponibilidadeRecursoPlano
            ObterDisponibilidadeRecurso(
                RecursoPlanoProfissional recurso)
        {
            return PlanoProfissionalCatalogo
                .ObterDisponibilidade(
                    NomePlano,
                    recurso
                );
        }


        public bool PodeUsarRecurso(
            RecursoPlanoProfissional recurso)
        {
            if (!Ativa)
            {
                return false;
            }


            return PlanoProfissionalCatalogo
                .TemRecursoLiberado(
                    NomePlano,
                    recurso
                );
        }
    }
}