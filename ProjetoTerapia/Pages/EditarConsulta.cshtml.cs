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
    public class EditarConsultaModel : PageModel
    {
        private readonly AppDbContext _context;


        public EditarConsultaModel(
            AppDbContext context)
        {
            _context =
                context;
        }


        // =====================================================
        // CONSULTA
        // =====================================================

        public Consulta Consulta { get; set; }
            = new();


        // =====================================================
        // CAMPOS EDITÁVEIS
        // =====================================================

        [BindProperty]
        public int Id { get; set; }


        [BindProperty]
        public DateTime? DataConsulta { get; set; }


        [BindProperty]
        public string TipoAtendimento { get; set; }
            = "";


        [BindProperty]
        public string Status { get; set; }
            = "";


        [BindProperty]
        public string? AnotacoesProfissional { get; set; }


        // =====================================================
        // GET
        // =====================================================

        public async Task<IActionResult> OnGetAsync(
            int id)
        {
            // =================================================
            // ACESSO
            // =================================================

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
            // CONSULTA
            // =================================================

            /*
             * Mantemos ResultadoTestePaciente
             * porque a versão atual da página já
             * utilizava esse relacionamento.
             */
            var consulta =
                await _context
                    .Consultas
                    .AsNoTracking()
                    .Include(
                        c =>
                            c.ResultadoTestePaciente
                    )
                    .FirstOrDefaultAsync(
                        c =>
                            c.Id == id
                            &&
                            c.ClinicaId ==
                            acesso.ClinicaId.Value,
                        HttpContext.RequestAborted
                    );


            /*
             * A clínica somente consegue editar
             * consultas pertencentes à própria conta.
             */
            if (consulta == null)
            {
                return NotFound();
            }


            Consulta =
                consulta;


            // =================================================
            // PREENCHER FORMULÁRIO
            // =================================================

            Id =
                Consulta.Id;


            DataConsulta =
                Consulta.DataConsulta;


            TipoAtendimento =
                Consulta.TipoAtendimento
                ?? "";


            Status =
                Consulta.Status
                ?? "";


            AnotacoesProfissional =
                Consulta.AnotacoesProfissional;


            return Page();
        }


        // =====================================================
        // POST
        // =====================================================

        public async Task<IActionResult> OnPostAsync()
        {
            // =================================================
            // ACESSO
            // =================================================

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
            // LOCALIZAR CONSULTA
            // =================================================

            var consulta =
                await _context
                    .Consultas
                    .FirstOrDefaultAsync(
                        c =>
                            c.Id == Id
                            &&
                            c.ClinicaId ==
                            acesso.ClinicaId.Value,
                        HttpContext.RequestAborted
                    );


            if (consulta == null)
            {
                return NotFound();
            }


            // =================================================
            // VALIDAÇÃO
            // =================================================

            if (!ModelState.IsValid)
            {
                /*
                 * Precisamos devolver Consulta preenchida
                 * para o formulário continuar funcionando
                 * caso exista algum erro de validação.
                 */
                Consulta =
                    consulta;


                return Page();
            }


            // =================================================
            // ATUALIZAR SOMENTE CAMPOS PERMITIDOS
            // =================================================

            /*
             * Não substituímos o objeto inteiro vindo
             * do navegador.
             *
             * Apenas os campos permitidos são alterados.
             *
             * Isso evita que ClinicaId ou outros campos
             * internos sejam modificados pelo formulário.
             */
            consulta.DataConsulta =
                DataConsulta;


            consulta.TipoAtendimento =
                TipoAtendimento;


            consulta.Status =
                Status;


            consulta.AnotacoesProfissional =
                AnotacoesProfissional;


            // =================================================
            // SALVAR
            // =================================================

            await _context
                .SaveChangesAsync(
                    HttpContext.RequestAborted
                );


            TempData["Sucesso"] =
                "Consulta atualizada com sucesso.";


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
        // OBTER CLÍNICA LOGADA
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