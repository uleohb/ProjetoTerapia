using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProjetoTerapia.Models;
using ProjetoTerapia.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProjetoTerapia.Pages
{
    public class AgendaClinicaModel : PageModel
    {
        private readonly AppDbContext _context;

        private readonly ILogger<AgendaClinicaModel>
            _logger;


        public AgendaClinicaModel(
            AppDbContext context,
            ILogger<AgendaClinicaModel> logger)
        {
            _context =
                context;

            _logger =
                logger;
        }


        // =====================================================
        // DADOS DA PÁGINA
        // =====================================================

        public List<Consulta> Consultas { get; set; }
            = new();


        public List<Consulta> SolicitacoesPendentes { get; set; }
            = new();


        public int ConsultasHoje { get; set; }


        public int Confirmadas { get; set; }


        public int Pendentes { get; set; }


        public int Canceladas { get; set; }


        [BindProperty(SupportsGet = true)]
        public string? Busca { get; set; }


        public Clinica Clinica { get; set; }
            = new();


        public string? ErroCarregamento { get; set; }


        // =====================================================
        // ABRIR AGENDA
        // =====================================================

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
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


                await CarregarAgendaAsync(
                    acesso.ClinicaId.Value
                );


                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao carregar agenda profissional."
                );


                ErroCarregamento =
                    "Não foi possível carregar sua agenda agora. Tente novamente em alguns instantes.";


                return Page();
            }
        }


        // =====================================================
        // CONFIRMAR CONSULTA
        // =====================================================

        public async Task<IActionResult>
            OnPostConfirmarAsync(
                int id)
        {
            try
            {
                /*
                 * IMPORTANTE:
                 *
                 * Não basta proteger o GET.
                 *
                 * Também validamos o plano antes de
                 * qualquer alteração no banco.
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


                var clinicaId =
                    acesso.ClinicaId.Value;


                /*
                 * Também garantimos que a consulta
                 * realmente pertence à clínica logada.
                 */
                var consulta =
                    await _context
                        .Consultas
                        .FirstOrDefaultAsync(
                            x =>
                                x.Id == id
                                &&
                                x.ClinicaId ==
                                clinicaId
                        );


                if (consulta == null)
                {
                    return RedirectToPage(
                        "/AgendaClinica"
                    );
                }


                consulta.Status =
                    "Confirmado";


                await _context
                    .SaveChangesAsync();


                return RedirectToPage(
                    "/AgendaClinica"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao confirmar consulta {ConsultaId}.",
                    id
                );


                return RedirectToPage(
                    "/AgendaClinica"
                );
            }
        }


        // =====================================================
        // CANCELAR / RECUSAR CONSULTA
        // =====================================================

        public async Task<IActionResult>
            OnPostCancelarAsync(
                int id)
        {
            try
            {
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


                var clinicaId =
                    acesso.ClinicaId.Value;


                var consulta =
                    await _context
                        .Consultas
                        .FirstOrDefaultAsync(
                            x =>
                                x.Id == id
                                &&
                                x.ClinicaId ==
                                clinicaId
                        );


                if (consulta == null)
                {
                    return RedirectToPage(
                        "/AgendaClinica"
                    );
                }


                consulta.Status =
                    "Cancelado";


                await _context
                    .SaveChangesAsync();


                return RedirectToPage(
                    "/AgendaClinica"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao cancelar consulta {ConsultaId}.",
                    id
                );


                return RedirectToPage(
                    "/AgendaClinica"
                );
            }
        }


        // =====================================================
        // EXCLUIR CONSULTA
        // =====================================================

        public async Task<IActionResult>
            OnPostExcluirAsync(
                int id)
        {
            try
            {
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


                var clinicaId =
                    acesso.ClinicaId.Value;


                var consulta =
                    await _context
                        .Consultas
                        .FirstOrDefaultAsync(
                            x =>
                                x.Id == id
                                &&
                                x.ClinicaId ==
                                clinicaId
                        );


                if (consulta == null)
                {
                    return RedirectToPage(
                        "/AgendaClinica"
                    );
                }


                _context
                    .Consultas
                    .Remove(
                        consulta
                    );


                await _context
                    .SaveChangesAsync();


                return RedirectToPage(
                    "/AgendaClinica"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao excluir consulta {ConsultaId}.",
                    id
                );


                return RedirectToPage(
                    "/AgendaClinica"
                );
            }
        }


        // =====================================================
        // VALIDAR ACESSO À AGENDA
        // =====================================================

        /*
         * Esta é a proteção central da página.
         *
         * A ordem é:
         *
         * 1. precisa estar logado;
         * 2. clínica precisa existir;
         * 3. plano precisa estar ativo;
         * 4. plano precisa liberar AgendaInteligente.
         *
         * Essa mesma função é utilizada no GET
         * e nos POSTs.
         */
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
                            clinicaId.Value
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


            Clinica =
                clinica;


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
                /*
                 * Não mandamos direto ao pagamento
                 * porque o próprio painel já sabe
                 * diferenciar:
                 *
                 * - sem plano;
                 * - plano vencido;
                 * - regularização.
                 */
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
                /*
                 * Mesmo que alguém tente digitar
                 * /profissional/agenda diretamente,
                 * o backend impede o acesso.
                 */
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
        // CARREGAR AGENDA
        // =====================================================

        private async Task CarregarAgendaAsync(
            int clinicaId)
        {
            /*
             * Continuamos carregando somente Consulta.
             *
             * Não precisamos trazer relacionamentos
             * adicionais para montar esta tela.
             */
            IQueryable<Consulta> query =
                _context
                    .Consultas
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.ClinicaId ==
                            clinicaId
                    );


            // =================================================
            // BUSCA
            // =================================================

            if (!string.IsNullOrWhiteSpace(
                Busca))
            {
                var busca =
                    Busca.Trim();


                query =
                    query.Where(
                        x =>
                            (
                                x.NomePaciente != null
                                &&
                                EF.Functions.Like(
                                    x.NomePaciente,
                                    $"%{busca}%"
                                )
                            )
                            ||
                            (
                                x.EmailPaciente != null
                                &&
                                EF.Functions.Like(
                                    x.EmailPaciente,
                                    $"%{busca}%"
                                )
                            )
                    );
            }


            /*
             * Uma única consulta ao banco.
             *
             * Depois separamos os registros
             * em memória.
             */
            var todas =
                await query
                    .OrderBy(
                        x =>
                            x.DataConsulta
                    )
                    .ToListAsync();


            // =================================================
            // PENDENTES
            // =================================================

            SolicitacoesPendentes =
                todas
                    .Where(
                        x =>
                            string.Equals(
                                x.Status,
                                "Pendente",
                                StringComparison
                                    .OrdinalIgnoreCase
                            )
                    )
                    .OrderBy(
                        x =>
                            x.DataConsulta
                    )
                    .ToList();


            // =================================================
            // CONFIRMADAS
            // =================================================

            Consultas =
                todas
                    .Where(
                        x =>
                            string.Equals(
                                x.Status,
                                "Confirmado",
                                StringComparison
                                    .OrdinalIgnoreCase
                            )
                    )
                    .OrderBy(
                        x =>
                            x.DataConsulta
                    )
                    .ToList();


            // =================================================
            // CONTADORES
            // =================================================

            var hoje =
                DateTime.Today;


            ConsultasHoje =
                Consultas.Count(
                    x =>
                        x.DataConsulta.HasValue
                        &&
                        x.DataConsulta
                            .Value
                            .Date
                        ==
                        hoje
                );


            Confirmadas =
                todas.Count(
                    x =>
                        string.Equals(
                            x.Status,
                            "Confirmado",
                            StringComparison
                                .OrdinalIgnoreCase
                        )
                );


            Pendentes =
                todas.Count(
                    x =>
                        string.Equals(
                            x.Status,
                            "Pendente",
                            StringComparison
                                .OrdinalIgnoreCase
                        )
                );


            Canceladas =
                todas.Count(
                    x =>
                        string.Equals(
                            x.Status,
                            "Cancelado",
                            StringComparison
                                .OrdinalIgnoreCase
                        )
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
                out var clinicaId))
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