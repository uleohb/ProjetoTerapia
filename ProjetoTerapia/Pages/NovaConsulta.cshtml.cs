using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using ProjetoTerapia.Services;
using System;
using System.Threading.Tasks;

namespace ProjetoTerapia.Pages
{
    public class NovaConsultaModel : PageModel
    {
        private readonly AppDbContext _context;


        public NovaConsultaModel(
            AppDbContext context)
        {
            _context =
                context;
        }


        // =====================================================
        // CONSULTA
        // =====================================================

        [BindProperty]
        public Consulta Consulta { get; set; }
            = new();


        // =====================================================
        // GET
        // =====================================================

        public async Task<IActionResult> OnGetAsync()
        {
            var acesso =
                await ValidarAcessoAgendaAsync();


            if (acesso.Bloqueio != null)
            {
                return acesso.Bloqueio;
            }


            return Page();
        }


        // =====================================================
        // POST
        // =====================================================

        public async Task<IActionResult> OnPostAsync()
        {
            /*
             * A validação também acontece no POST.
             *
             * Dessa forma não é possível burlar
             * o bloqueio enviando uma requisição
             * diretamente para esta página.
             */
            var acesso =
                await ValidarAcessoAgendaAsync();


            if (acesso.Bloqueio != null)
            {
                return acesso.Bloqueio;
            }


            if (!acesso.ClinicaId.HasValue)
            {
                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            // =================================================
            // VALIDAÇÃO DO FORMULÁRIO
            // =================================================

            if (!ModelState.IsValid)
            {
                return Page();
            }


            // =================================================
            // SEGURANÇA
            // =================================================

            /*
             * Nunca confiamos em um ClinicaId
             * vindo do formulário.
             *
             * A consulta sempre será vinculada
             * à clínica presente na sessão.
             */
            Consulta.ClinicaId =
                acesso.ClinicaId.Value;


            // =================================================
            // SALVAR
            // =================================================

            _context
                .Consultas
                .Add(
                    Consulta
                );


            await _context
                .SaveChangesAsync(
                    HttpContext.RequestAborted
                );


            return RedirectToPage(
                "/AgendaClinica"
            );
        }


        // =====================================================
        // VALIDAR ACESSO À AGENDA
        // =====================================================

        private async Task<(
            int? ClinicaId,
            IActionResult? Bloqueio
        )>
            ValidarAcessoAgendaAsync()
        {
            // =================================================
            // SESSÃO
            // =================================================

            var clinicaId =
                ObterClinicaLogadaId();


            if (!clinicaId.HasValue)
            {
                LimparSessaoClinica();


                return (
                    null,
                    RedirectToPage(
                        "/LoginClinica"
                    )
                );
            }


            // =================================================
            // CLÍNICA
            // =================================================

            var clinica =
                await _context
                    .Clinicas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        c =>
                            c.Id ==
                            clinicaId.Value,
                        HttpContext.RequestAborted
                    );


            if (clinica == null)
            {
                LimparSessaoClinica();


                return (
                    null,
                    RedirectToPage(
                        "/LoginClinica"
                    )
                );
            }


            // =================================================
            // PLANO ATIVO
            // =================================================

            if (
                !PlanoProfissionalAcessoService
                    .PlanoEstaAtivo(
                        clinica
                    )
            )
            {
                return (
                    clinicaId,
                    Redirect(
                        "/profissional/painel"
                    )
                );
            }


            // =================================================
            // RECURSO AGENDA
            // =================================================

            if (
                !PlanoProfissionalAcessoService
                    .TemAcesso(
                        clinica,
                        RecursoPlanoProfissional
                            .AgendaInteligente
                    )
            )
            {
                return (
                    clinicaId,
                    Redirect(
                        "/profissional/painel"
                    )
                );
            }


            return (
                clinicaId,
                null
            );
        }


        // =====================================================
        // CLÍNICA LOGADA
        // =====================================================

        private int? ObterClinicaLogadaId()
        {
            var clinicaIdString =
                HttpContext
                    .Session
                    .GetString(
                        "ClinicaLogada"
                    );


            if (string.IsNullOrWhiteSpace(
                clinicaIdString))
            {
                return null;
            }


            if (!int.TryParse(
                clinicaIdString,
                out int clinicaId))
            {
                return null;
            }


            if (clinicaId <= 0)
            {
                return null;
            }


            return clinicaId;
        }


        // =====================================================
        // LIMPAR SESSÃO
        // =====================================================

        private void LimparSessaoClinica()
        {
            HttpContext
                .Session
                .Remove(
                    "ClinicaLogada"
                );
        }
    }
}