using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using ProjetoTerapia.Services;
using System;
using System.Globalization;
using System.Threading.Tasks;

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


        public PlanoProfissionalTipo TipoPlanoAtual { get; set; } =
            PlanoProfissionalTipo.Nenhum;


        public int NivelPlanoAtual { get; set; }


        // =====================================================
        // ACESSO PRINCIPAL
        // =====================================================

        public bool PlanoLiberado =>
            PlanoProfissionalAcessoService
                .PlanoEstaAtivo(
                    Clinica
                );


        /*
         * Perfil incompleto NÃO bloqueia
         * o painel.
         */
        public bool RecursosLiberados =>
            PlanoLiberado;


        // =====================================================
        // RECURSOS DO PLANO
        // =====================================================

        public bool TemAcesso(
            RecursoPlanoProfissional recurso)
        {
            return PlanoProfissionalAcessoService
                .TemAcesso(
                    Clinica,
                    recurso
                );
        }


        public bool EstaEmBreve(
            RecursoPlanoProfissional recurso)
        {
            return PlanoProfissionalAcessoService
                .EstaEmBreve(
                    Clinica,
                    recurso
                );
        }


        public bool EstaBloqueado(
            RecursoPlanoProfissional recurso)
        {
            return PlanoProfissionalAcessoService
                .EstaBloqueado(
                    Clinica,
                    recurso
                );
        }


        public string TextoDisponibilidade(
            RecursoPlanoProfissional recurso)
        {
            return PlanoProfissionalAcessoService
                .ObterTextoDisponibilidade(
                    Clinica,
                    recurso
                );
        }


        // =====================================================
        // GET
        // =====================================================

        public async Task<IActionResult> OnGetAsync()
        {
            var id =
                HttpContext
                    .Session
                    .GetString(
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
                await _context
                    .Clinicas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        c =>
                            c.Id ==
                            clinicaId,
                        HttpContext
                            .RequestAborted
                    );


            if (Clinica == null)
            {
                HttpContext
                    .Session
                    .Remove(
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
        // RESUMO
        // =====================================================

        private void CarregarResumo()
        {
            if (Clinica == null)
            {
                return;
            }


            // =================================================
            // MÉTRICAS
            // =================================================

            Visualizacoes =
                Clinica.Visualizacoes;


            CliquesWhatsapp =
                Clinica.CliquesWhatsapp;


            TaxaConversao =
                Visualizacoes > 0
                    ? Math.Round(
                        CliquesWhatsapp
                        *
                        100.0
                        /
                        Visualizacoes,
                        1
                    )
                    : 0;


            // =================================================
            // TIPO DO PLANO
            // =================================================

            TipoPlanoAtual =
                PlanoProfissionalAcessoService
                    .ObterTipoPlano(
                        Clinica
                    );


            NivelPlanoAtual =
                PlanoProfissionalAcessoService
                    .ObterNivelPlano(
                        Clinica
                    );


            PlanoVencido =
                PlanoProfissionalAcessoService
                    .PlanoEstaVencido(
                        Clinica
                    );


            // =================================================
            // VENCIMENTO
            // =================================================

            DiasRestantes = null;

            DataVencimentoFormatada =
                "Não informado";


            if (Clinica.DataVencimento.HasValue)
            {
                var vencimento =
                    Clinica
                        .DataVencimento
                        .Value
                        .Date;


                DataVencimentoFormatada =
                    vencimento.ToString(
                        "dd/MM/yyyy"
                    );


                DiasRestantes =
                    (int)Math.Ceiling(
                        (
                            vencimento
                            -
                            DateTime.Today
                        )
                        .TotalDays
                    );
            }


            // =================================================
            // PERFIL PÚBLICO
            // =================================================

            PerfilPublicoAtivo =
                PlanoProfissionalAcessoService
                    .PodeAparecerPublicamente(
                        Clinica
                    );


            // =================================================
            // PLANO / VALOR
            // =================================================

            if (PlanoLiberado)
            {
                NomePlanoPrincipalFormatado =
                    PlanoProfissionalAcessoService
                        .ObterNomePlano(
                            Clinica
                        );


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
                    var plano =
                        PlanoProfissionalAcessoService
                            .ObterPlano(
                                Clinica
                            );


                    if (plano != null)
                    {
                        ValorPlanoFormatado =
                            plano
                                .ValorAnual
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
            }
            else
            {
                if (
                    Clinica.Pago
                    &&
                    PlanoVencido
                )
                {
                    NomePlanoPrincipalFormatado =
                        string.IsNullOrWhiteSpace(
                            Clinica.NomePlano
                        )
                            ? "Plano profissional"
                            : Clinica.NomePlano;


                    ValorPlanoFormatado =
                        Clinica.ValorPlano.HasValue
                            ? Clinica
                                .ValorPlano
                                .Value
                                .ToString(
                                    "C",
                                    new CultureInfo(
                                        "pt-BR"
                                    )
                                )
                            : "Plano vencido";
                }
                else
                {
                    NomePlanoPrincipalFormatado =
                        "Nenhum plano ativo";


                    ValorPlanoFormatado =
                        "Escolha um plano";
                }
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