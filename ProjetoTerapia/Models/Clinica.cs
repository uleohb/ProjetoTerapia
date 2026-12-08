using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjetoTerapia.Models
{
    public class Clinica
    {
        public int Id { get; set; }


        public string Nome { get; set; } = "";


        [StringLength(1000)]
        public string Descricao { get; set; } = "";


        public decimal Valor { get; set; }


        public string Endereco { get; set; } = "";


        public string Telefone { get; set; } = "";


        // =====================================================
        // STATUS DA CONTA
        // =====================================================

        public bool Aprovado { get; set; } = false;


        public bool ClinicaAlteracaoPendente { get; set; } =
            false;


        /*
         * Indicador rápido de acesso financeiro.
         *
         * A fonte detalhada do status financeiro
         * permanece na tabela AssinaturasProfissionais.
         */
        public bool Pago { get; set; } = false;


        // =====================================================
        // VISIBILIDADE PÚBLICA
        // =====================================================

        public bool ExibirPublicamente { get; set; } =
            true;


        // =====================================================
        // LOGIN / CONTA
        // =====================================================

        public string Email { get; set; } = "";


        public string SenhaHash { get; set; } = "";


        [NotMapped]
        public string Senha { get; set; } = "";


        [NotMapped]
        public string ConfirmarSenha { get; set; } = "";


        // =====================================================
        // DADOS PROFISSIONAIS
        // =====================================================

        public string Especialidades { get; set; } = "";


        public string Documento { get; set; } = "";


        public string CEP { get; set; } = "";


        public bool AtendimentoPresencial { get; set; } =
            false;


        public bool AtendimentoOnline { get; set; } =
            false;


        public string Cidade { get; set; } = "";


        public string? Instagram { get; set; }


        public string? Site { get; set; }


        public string CPF { get; set; } = "";


        // =====================================================
        // APROVAÇÃO
        // =====================================================

        public DateTime? DataAprovacao { get; set; }


        // =====================================================
        // PLANO
        // =====================================================

        /*
         * Continuamos usando estes campos
         * para compatibilidade.
         *
         * NomePlano passará a receber:
         *
         * Plano Básico
         * Plano Intermediário
         * Plano Premium
         *
         * Contas antigas podem continuar com:
         *
         * Plano Profissional Anual
         */

        public string? NomePlano { get; set; }


        public decimal? ValorPlano { get; set; }


        public DateTime? DataPagamento { get; set; }


        public DateTime? DataVencimento { get; set; }


        // =====================================================
        // PLANO - PROPRIEDADES CALCULADAS
        // =====================================================

        /*
         * Não cria coluna no banco.
         */
        [NotMapped]
        public PlanoProfissionalTipo TipoPlano =>
            PlanoProfissionalCatalogo
                .IdentificarTipo(
                    NomePlano
                );


        /*
         * Não cria coluna no banco.
         */
        [NotMapped]
        public PlanoProfissionalDefinicao?
            PlanoAtual =>
                PlanoProfissionalCatalogo
                    .ObterPorNome(
                        NomePlano
                    );


        [NotMapped]
        public bool PossuiPlanoReconhecido =>
            TipoPlano !=
            PlanoProfissionalTipo
                .Nenhum;


        // =====================================================
        // PERMISSÕES DO PLANO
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
            if (!Pago)
            {
                return false;
            }


            if (DataVencimento.HasValue &&
                DataVencimento.Value.Date <
                DateTime.Today)
            {
                return false;
            }


            return PlanoProfissionalCatalogo
                .TemRecursoLiberado(
                    NomePlano,
                    recurso
                );
        }


        // =====================================================
        // PERFIL
        // =====================================================

        public bool PerfilCompleto { get; set; } =
            false;


        public int Visualizacoes { get; set; }


        public int CliquesWhatsapp { get; set; }


        public string? FotoPerfil { get; set; }


        // =====================================================
        // VENDEDOR / INDICAÇÃO
        // =====================================================

        public int? VendedorId { get; set; }


        public Vendedor? Vendedor { get; set; }


        public string? CodigoVendedorIndicacao { get; set; }


        // =====================================================
        // MERCADO PAGO - CAMPOS LEGADOS
        // =====================================================

        public string?
            MercadoPagoPlanoPaymentId
        { get; set; }


        public string?
            MercadoPagoPlanoStatus
        { get; set; }


        // =====================================================
        // IDENTIFICAÇÃO PROFISSIONAL
        // =====================================================

        [StringLength(50)]
        public string? Profissao { get; set; }


        [StringLength(20)]
        public string?
            ConselhoProfissional
        { get; set; }


        [StringLength(50)]
        public string?
            NumeroRegistroProfissional
        { get; set; }


        [StringLength(2)]
        public string?
            UfRegistroProfissional
        { get; set; }


        [StringLength(50)]
        public string? RQE { get; set; }


        // =====================================================
        // VALIDAÇÃO PROFISSIONAL
        // =====================================================

        public bool
            RegistroProfissionalValidado
        { get; set; } = false;


        [StringLength(30)]
        public string
            StatusValidacaoProfissional
        { get; set; } = "Pendente";


        public DateTime?
            DataValidacaoProfissional
        { get; set; }


        [StringLength(200)]
        public string?
            NomeRetornadoConselho
        { get; set; }


        [StringLength(50)]
        public string?
            OrigemValidacaoProfissional
        { get; set; }


        // =====================================================
        // ASSINATURAS
        // =====================================================

        public ICollection<
            AssinaturaProfissional>
            AssinaturasProfissionais
        { get; set; }
            =
            new List<
                AssinaturaProfissional>();


        // =====================================================
        // ACEITES DOS TERMOS
        // =====================================================

        public ICollection<
            AceiteTermoProfissional>
            AceitesTermosProfissionais
        { get; set; }
            =
            new List<
                AceiteTermoProfissional>();
    }
}