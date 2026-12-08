using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProjetoTerapia.Models;
using System.Globalization;

namespace ProjetoTerapia.Pages
{
    public class PainelClinicaModel : PageModel
    {
        private readonly AppDbContext _context;

        public PainelClinicaModel(
            AppDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // DADOS PRINCIPAIS
        // =====================================================

        public Clinica? Clinica { get; set; }


        public int Visualizacoes { get; set; }


        public int CliquesWhatsapp { get; set; }


        public double TaxaConversao { get; set; }


        public string StatusPlano { get; set; } =
            "Aguardando ativação";


        public string NomePlanoPrincipalFormatado { get; set; } =
            "Nenhum plano ativo";


        public string ValorPlanoFormatado { get; set; } =
            "Escolha um plano";


        public string DataVencimentoFormatada { get; set; } =
            "Não informado";


        public int? DiasRestantes { get; set; }


        public bool PlanoVencido { get; set; }


        public bool PerfilPublicoAtivo { get; set; }


        public bool PlanoLiberado =>
            Clinica != null &&
            Clinica.Pago &&
            !PlanoVencido;


        /*
         * O painel é liberado assim que
         * o plano estiver ativo.
         *
         * Perfil incompleto NÃO bloqueia
         * mais o painel.
         *
         * O perfil público continua dependendo
         * de PerfilCompleto.
         */

        public bool RecursosLiberados =>
            PlanoLiberado;


        // =====================================================
        // GET
        // =====================================================

        public IActionResult OnGet()
        {
            var id =
                HttpContext.Session.GetString(
                    "ClinicaLogada"
                );


            if (string.IsNullOrWhiteSpace(id) ||
                !int.TryParse(
                    id,
                    out int clinicaId))
            {
                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            Clinica =
                _context.Clinicas
                    .FirstOrDefault(
                        c =>
                            c.Id ==
                            clinicaId
                    );


            if (Clinica == null)
            {
                HttpContext.Session.Remove(
                    "ClinicaLogada"
                );


                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            CarregarResumo();


            return Page();
        }


        // =====================================================
        // RESUMO DO PAINEL
        // =====================================================

        private void CarregarResumo()
        {
            if (Clinica == null)
            {
                return;
            }


            Visualizacoes =
                Clinica.Visualizacoes;


            CliquesWhatsapp =
                Clinica.CliquesWhatsapp;


            TaxaConversao =
                Visualizacoes > 0

                    ? Math.Round(
                        (
                            CliquesWhatsapp *
                            100.0
                        )
                        /
                        Visualizacoes,
                        1
                    )

                    : 0;


            DiasRestantes =
                null;


            PlanoVencido =
                false;


            // =================================================
            // VENCIMENTO
            // =================================================

            if (Clinica.DataVencimento.HasValue)
            {
                DataVencimentoFormatada =
                    Clinica
                        .DataVencimento
                        .Value
                        .ToString(
                            "dd/MM/yyyy"
                        );


                DiasRestantes =
                    (int)Math.Ceiling(
                        (
                            Clinica
                                .DataVencimento
                                .Value
                                .Date

                            -

                            DateTime.Today
                        )
                        .TotalDays
                    );


                PlanoVencido =
                    DiasRestantes <
                    0;
            }


            // =================================================
            // PERFIL PÚBLICO
            // =================================================

            PerfilPublicoAtivo =
                Clinica.Pago &&
                !PlanoVencido &&
                Clinica.PerfilCompleto &&
                Clinica.ExibirPublicamente;


            // =================================================
            // PLANO
            // =================================================

            if (Clinica.Pago)
            {
                NomePlanoPrincipalFormatado =
                    string.IsNullOrWhiteSpace(
                        Clinica.NomePlano
                    )

                        ? "Plano profissional"

                        : Clinica.NomePlano;


                if (Clinica.ValorPlano.HasValue)
                {
                    ValorPlanoFormatado =
                        Clinica
                            .ValorPlano
                            .Value
                            .ToString(
                                "C",
                                new CultureInfo(
                                    "pt-BR"
                                )
                            );
                }
                else
                {
                    ValorPlanoFormatado =
                        "Plano ativo";
                }
            }
            else
            {
                NomePlanoPrincipalFormatado =
                    "Nenhum plano ativo";


                ValorPlanoFormatado =
                    "Escolha um plano";
            }


            // =================================================
            // STATUS
            // =================================================

            if (!Clinica.Pago)
            {
                StatusPlano =
                    "Aguardando ativação";
            }
            else if (PlanoVencido)
            {
                StatusPlano =
                    "Plano vencido";
            }
            else
            {
                StatusPlano =
                    "Plano ativo";
            }
        }
    }
}