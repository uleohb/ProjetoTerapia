using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;

namespace ProjetoTerapia.Pages
{
    public class ClinicasModel : PageModel
    {
        private readonly AppDbContext
            _context;


        // =====================================================
        // PAGINAÇÃO
        // =====================================================

        private const int TAMANHO_PAGINA =
            24;


        public ClinicasModel(
            AppDbContext context)
        {
            _context =
                context;
        }


        // =====================================================
        // DADOS
        // =====================================================

        public List<Clinica> Clinicas { get; set; } =
            new();


        public bool PacienteLogado { get; set; }


        public bool TemPaginaAnterior =>
            Pagina > 1;


        public bool TemProximaPagina { get; set; }


        public int PaginaAnterior =>
            Math.Max(
                1,
                Pagina - 1
            );


        public int ProximaPagina =>
            Pagina + 1;


        // =====================================================
        // FILTROS
        // =====================================================

        [BindProperty(SupportsGet = true)]
        public string Busca { get; set; } =
            "";


        [BindProperty(SupportsGet = true)]
        public string Perfil { get; set; } =
            "";


        [BindProperty(SupportsGet = true)]
        public string Cidade { get; set; } =
            "";


        [BindProperty(SupportsGet = true)]
        public string Atendimento { get; set; } =
            "";


        [BindProperty(SupportsGet = true)]
        public int Pagina { get; set; } =
            1;


        // =====================================================
        // GET
        // =====================================================

        public async Task OnGetAsync()
        {
            /*
             * Não consulta Pacientes no Azure apenas
             * para descobrir se existe sessão.
             */
            PacienteLogado =
                int.TryParse(
                    HttpContext
                        .Session
                        .GetString(
                            "PacienteLogado"
                        ),
                    out _
                );


            if (Pagina < 1)
            {
                Pagina =
                    1;
            }


            var hoje =
                DateTime.Today;


            /*
             * O campo Aprovado não é mais uma trava
             * do fluxo novo.
             *
             * Para aparecer publicamente:
             *
             * - plano ativo;
             * - perfil completo;
             * - exibição pública;
             * - plano não vencido.
             */
            IQueryable<Clinica> query =
                _context
                    .Clinicas
                    .AsNoTracking()
                    .Where(
                        c =>
                            c.Pago
                            &&
                            c.PerfilCompleto
                            &&
                            c.ExibirPublicamente
                            &&
                            (
                                !c.DataVencimento.HasValue
                                ||
                                c.DataVencimento.Value >=
                                    hoje
                            )
                    );


            // =================================================
            // ATENDIMENTO
            // =================================================

            if (!string.IsNullOrWhiteSpace(
                Atendimento))
            {
                var atendimento =
                    Atendimento.Trim();


                if (atendimento.Equals(
                    "Online",
                    StringComparison.OrdinalIgnoreCase))
                {
                    query =
                        query.Where(
                            c =>
                                c.AtendimentoOnline
                        );
                }
                else if (atendimento.Equals(
                    "Presencial",
                    StringComparison.OrdinalIgnoreCase))
                {
                    query =
                        query.Where(
                            c =>
                                c.AtendimentoPresencial
                        );
                }
            }


            // =================================================
            // ESPECIALIDADE
            // =================================================

            if (!string.IsNullOrWhiteSpace(
                Perfil))
            {
                var perfil =
                    Perfil.Trim();


                query =
                    query.Where(
                        c =>
                            c.Especialidades != null
                            &&
                            EF.Functions.Like(
                                c.Especialidades,
                                $"%{perfil}%"
                            )
                    );
            }


            // =================================================
            // CIDADE
            // =================================================

            if (!string.IsNullOrWhiteSpace(
                Cidade))
            {
                var cidade =
                    Cidade.Trim();


                query =
                    query.Where(
                        c =>
                            EF.Functions.Like(
                                c.Cidade,
                                $"%{cidade}%"
                            )
                            ||
                            EF.Functions.Like(
                                c.Endereco,
                                $"%{cidade}%"
                            )
                    );
            }


            // =================================================
            // BUSCA LIVRE
            // =================================================

            if (!string.IsNullOrWhiteSpace(
                Busca))
            {
                var busca =
                    Busca.Trim();


                query =
                    query.Where(
                        c =>
                            EF.Functions.Like(
                                c.Nome,
                                $"%{busca}%"
                            )
                            ||
                            EF.Functions.Like(
                                c.Descricao,
                                $"%{busca}%"
                            )
                            ||
                            EF.Functions.Like(
                                c.Cidade,
                                $"%{busca}%"
                            )
                            ||
                            EF.Functions.Like(
                                c.Endereco,
                                $"%{busca}%"
                            )
                            ||
                            EF.Functions.Like(
                                c.Especialidades,
                                $"%{busca}%"
                            )
                    );
            }


            // =================================================
            // ORDENAÇÃO
            // =================================================

            query =
                query
                    .OrderByDescending(
                        c =>
                            c.AtendimentoOnline
                    )
                    .ThenBy(
                        c =>
                            c.Nome
                    );


            // =================================================
            // PAGINAÇÃO
            // =================================================

            /*
             * Carregamos somente 24 profissionais.
             *
             * O 25º serve para descobrir se existe
             * próxima página.
             *
             * Isso evita carregar todos os profissionais
             * do Brasil de uma vez.
             */
            var pular =
                (Pagina - 1)
                *
                TAMANHO_PAGINA;


            var itens =
                await query

                    /*
                     * Busca somente campos utilizados
                     * na tela.
                     */
                    .Select(
                        c =>
                            new Clinica
                            {
                                Id =
                                    c.Id,

                                Nome =
                                    c.Nome,

                                Descricao =
                                    c.Descricao,

                                Valor =
                                    c.Valor,

                                Endereco =
                                    c.Endereco,

                                Telefone =
                                    c.Telefone,

                                Especialidades =
                                    c.Especialidades,

                                Cidade =
                                    c.Cidade,

                                Instagram =
                                    c.Instagram,

                                Site =
                                    c.Site,

                                AtendimentoPresencial =
                                    c.AtendimentoPresencial,

                                AtendimentoOnline =
                                    c.AtendimentoOnline,

                                FotoPerfil =
                                    c.FotoPerfil,

                                ExibirPublicamente =
                                    c.ExibirPublicamente,

                                RegistroProfissionalValidado =
                                    c.RegistroProfissionalValidado
                            }
                    )
                    .Skip(
                        pular
                    )
                    .Take(
                        TAMANHO_PAGINA + 1
                    )
                    .ToListAsync(
                        HttpContext
                            .RequestAborted
                    );


            TemProximaPagina =
                itens.Count >
                TAMANHO_PAGINA;


            Clinicas =
                itens
                    .Take(
                        TAMANHO_PAGINA
                    )
                    .ToList();
        }
    }
}