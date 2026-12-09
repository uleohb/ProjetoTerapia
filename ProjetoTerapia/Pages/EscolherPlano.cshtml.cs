using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using System.Globalization;

namespace ProjetoTerapia.Pages
{
    public class EscolhaPlanoModel : PageModel
    {
        private readonly AppDbContext _context;

        private const string ChavePlanoSelecionado =
            "PlanoProfissionalSelecionado";


        public Clinica? Clinica { get; set; }


        public List<PlanoCardViewModel> Planos { get; set; } =
            new();


        public EscolhaPlanoModel(
            AppDbContext context)
        {
            _context =
                context;
        }


        // =====================================================
        // GET
        // =====================================================

        public IActionResult OnGet()
        {
            if (!CarregarClinica())
            {
                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            if (PlanoAtualEstaVigente())
            {
                return Redirect(
                    "/profissional/painel"
                );
            }


            CarregarPlanos();


            return Page();
        }


        // =====================================================
        // SELECIONAR PLANO
        // =====================================================

        public IActionResult OnPostSelecionar(
            string codigo)
        {
            if (!CarregarClinica())
            {
                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            if (PlanoAtualEstaVigente())
            {
                return Redirect(
                    "/profissional/painel"
                );
            }


            CarregarPlanos();


            var plano =
                Planos.FirstOrDefault(
                    p =>
                        string.Equals(
                            p.Codigo,
                            codigo,
                            StringComparison.OrdinalIgnoreCase
                        )
                );


            if (plano == null)
            {
                TempData["ErroPlano"] =
                    "O plano selecionado não é válido.";


                return Redirect(
                    "/profissional/planos"
                );
            }


            /*
             * Guardamos apenas o código.
             *
             * A página de pagamento recupera
             * os preços pelo catálogo oficial.
             */
            HttpContext.Session.SetString(
                ChavePlanoSelecionado,
                plano.Codigo
            );


            /*
             * NÃO criamos mais mensagem:
             *
             * "Plano selecionado.
             * Nenhuma cobrança foi realizada."
             *
             * O profissional segue direto
             * para o pagamento.
             */
            return RedirectToPage(
                "/PagamentoClinica"
            );
        }


        // =====================================================
        // CLÍNICA
        // =====================================================

        private bool CarregarClinica()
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
                return false;
            }


            Clinica =
                _context
                    .Clinicas
                    .AsNoTracking()
                    .FirstOrDefault(
                        c =>
                            c.Id ==
                            clinicaId
                    );


            return Clinica != null;
        }


        // =====================================================
        // PLANO ATUAL
        // =====================================================

        private bool PlanoAtualEstaVigente()
        {
            if (Clinica == null ||
                !Clinica.Pago)
            {
                return false;
            }


            if (!Clinica.DataVencimento.HasValue)
            {
                return true;
            }


            return Clinica
                .DataVencimento
                .Value
                .Date
                >=
                DateTime.Today;
        }


        // =====================================================
        // PLANOS
        // =====================================================

        private void CarregarPlanos()
        {
            Planos =
                PlanoProfissionalCatalogo
                    .PlanosDisponiveis
                    .Select(
                        CriarPlanoCard
                    )
                    .ToList();
        }


        // =====================================================
        // CARD
        // =====================================================

        private static PlanoCardViewModel
            CriarPlanoCard(
                PlanoProfissionalDefinicao plano)
        {
            var cultura =
                new CultureInfo(
                    "pt-BR"
                );


            var card =
                new PlanoCardViewModel
                {
                    Codigo =
                        plano.Codigo,

                    Nome =
                        plano.Tipo switch
                        {
                            PlanoProfissionalTipo.Basico =>
                                "Básico",

                            PlanoProfissionalTipo.Intermediario =>
                                "Intermediário",

                            PlanoProfissionalTipo.Premium =>
                                "Premium",

                            _ =>
                                plano.Nome
                        },

                    Chamada =
                        plano.Chamada,

                    Subtitulo =
                        plano.Subtitulo,

                    ValorMensalFormatado =
                        plano
                            .ValorMensal
                            .ToString(
                                "C",
                                cultura
                            ),

                    ValorAnualFormatado =
                        plano
                            .ValorAnual
                            .ToString(
                                "C",
                                cultura
                            ),

                    ValorPixFormatado =
                        plano
                            .ValorPixAVista
                            .ToString(
                                "C",
                                cultura
                            ),

                    EconomiaPixFormatada =
                        plano
                            .EconomiaPix
                            .ToString(
                                "C",
                                cultura
                            ),

                    Destaque =
                        plano.Tipo ==
                        PlanoProfissionalTipo
                            .Intermediario
                };


            /*
             * Todos os planos recebem os mesmos
             * 32 itens.
             *
             * O que muda é se o recurso está
             * liberado ou bloqueado naquele plano.
             */

            var beneficios =
                new (
                    PlanoProfissionalTipo Minimo,
                    string Grupo,
                    string Texto
                )[]
                {
                    // =========================================
                    // BÁSICO - 6
                    // =========================================

                    (
                        PlanoProfissionalTipo.Basico,
                        "Base profissional",
                        "Acesso à plataforma AlinhaVIDA"
                    ),

                    (
                        PlanoProfissionalTipo.Basico,
                        "Base profissional",
                        "Comunidade de profissionais associados"
                    ),

                    (
                        PlanoProfissionalTipo.Basico,
                        "Base profissional",
                        "Agenda inteligente"
                    ),

                    (
                        PlanoProfissionalTipo.Basico,
                        "Base profissional",
                        "Painel de gerenciamento profissional"
                    ),

                    (
                        PlanoProfissionalTipo.Basico,
                        "Base profissional",
                        "Perfil profissional na plataforma"
                    ),

                    (
                        PlanoProfissionalTipo.Basico,
                        "Base profissional",
                        "Ferramenta de avaliação de bem-estar emocional"
                    ),


                    // =========================================
                    // INTERMEDIÁRIO - +11 = 17
                    // =========================================

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Maior destaque nas buscas da plataforma"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Link personalizado do perfil profissional"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Botão de contato pelo WhatsApp"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Cadastro e organização de pacientes"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Lembretes de consultas"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Vídeo de apresentação profissional"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Galeria de fotos do consultório"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "QR Code personalizado"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Relatório de visualizações do perfil"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Relatório de solicitações de contato"
                    ),

                    (
                        PlanoProfissionalTipo.Intermediario,
                        "Visibilidade e gestão",
                        "Materiais educativos para pacientes"
                    ),


                    // =========================================
                    // PREMIUM - +15 = 32
                    // =========================================

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Prioridade nos espaços de destaque publicitário"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Participação em campanhas de divulgação do AlinhaVIDA"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Página profissional personalizada"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Divulgação nas redes sociais do AlinhaVIDA"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Possibilidade de participação em podcasts e entrevistas"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Possibilidade de participação em lives"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Publicação de artigos educativos"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Aulas sobre posicionamento digital médico"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Aulas e treinamentos exclusivos"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Encontros online com profissionais associados"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Orientações sobre publicidade médica"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Orientações para estruturação de planos de acompanhamento de pacientes"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Relatórios avançados de desempenho"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Suporte prioritário"
                    ),

                    (
                        PlanoProfissionalTipo.Premium,
                        "Autoridade e crescimento",
                        "Acesso antecipado a novos recursos"
                    )
                };


            foreach (var beneficio in beneficios)
            {
                card.Beneficios.Add(
                    new BeneficioPlanoViewModel
                    {
                        Grupo =
                            beneficio.Grupo,

                        Texto =
                            beneficio.Texto,

                        Incluido =
                            NivelPlano(
                                plano.Tipo
                            )
                            >=
                            NivelPlano(
                                beneficio.Minimo
                            )
                    }
                );
            }


            return card;
        }


        // =====================================================
        // NÍVEL DO PLANO
        // =====================================================

        private static int NivelPlano(
            PlanoProfissionalTipo tipo)
        {
            return tipo switch
            {
                PlanoProfissionalTipo.Basico =>
                    1,

                PlanoProfissionalTipo.Intermediario =>
                    2,

                PlanoProfissionalTipo.Premium =>
                    3,

                _ =>
                    0
            };
        }


        // =====================================================
        // VIEW MODELS
        // =====================================================

        public class PlanoCardViewModel
        {
            public string Codigo { get; set; } =
                "";


            public string Nome { get; set; } =
                "";


            public string Chamada { get; set; } =
                "";


            public string Subtitulo { get; set; } =
                "";


            public string ValorMensalFormatado { get; set; } =
                "";


            public string ValorAnualFormatado { get; set; } =
                "";


            public string ValorPixFormatado { get; set; } =
                "";


            public string EconomiaPixFormatada { get; set; } =
                "";


            public bool Destaque { get; set; }


            public List<BeneficioPlanoViewModel>
                Beneficios
            { get; set; } =
                new();


            public int TotalBeneficios =>
                Beneficios.Count;


            public int TotalIncluidos =>
                Beneficios.Count(
                    beneficio =>
                        beneficio.Incluido
                );
        }


        public class BeneficioPlanoViewModel
        {
            public string Grupo { get; set; } =
                "";


            public string Texto { get; set; } =
                "";


            public bool Incluido { get; set; }
        }
    }
}