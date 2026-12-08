using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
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


        public string? CodigoPlanoSelecionado { get; set; }


        public PlanoCardViewModel? PlanoSelecionadoAtual { get; set; }


        public EscolhaPlanoModel(
            AppDbContext context)
        {
            _context = context;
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


            /*
             * Quem possui plano vigente não precisa
             * entrar novamente na seleção.
             *
             * Troca/upgrade de plano será criada depois.
             */
            if (PlanoAtualEstaVigente())
            {
                return RedirectToPage(
                    "/PainelClinica"
                );
            }


            CarregarPlanos();


            CarregarPlanoSelecionado();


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
                return RedirectToPage(
                    "/PainelClinica"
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


                return RedirectToPage(
                    "/EscolhaPlano"
                );
            }


            HttpContext.Session.SetString(
                ChavePlanoSelecionado,
                plano.Codigo
            );


            TempData["SucessoPlano"] =
                $"{plano.Nome} selecionado. " +
                "Nenhuma cobrança foi realizada.";


            return RedirectToPage(
                "/EscolhaPlano"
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
                _context.Clinicas
                    .FirstOrDefault(
                        c =>
                            c.Id == clinicaId
                    );


            return Clinica != null;
        }


        // =====================================================
        // PLANO VIGENTE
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
        // CARREGAR PLANOS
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
        // SELEÇÃO ATUAL
        // =====================================================

        private void CarregarPlanoSelecionado()
        {
            CodigoPlanoSelecionado =
                HttpContext.Session.GetString(
                    ChavePlanoSelecionado
                );


            if (string.IsNullOrWhiteSpace(
                CodigoPlanoSelecionado))
            {
                PlanoSelecionadoAtual =
                    null;

                return;
            }


            PlanoSelecionadoAtual =
                Planos.FirstOrDefault(
                    p =>
                        string.Equals(
                            p.Codigo,
                            CodigoPlanoSelecionado,
                            StringComparison.OrdinalIgnoreCase
                        )
                );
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

                    Subtitulo =
                        plano.Subtitulo,

                    Chamada =
                        plano.Chamada,

                    ValorMensalFormatado =
                        plano.ValorMensal.ToString(
                            "C",
                            cultura
                        ),

                    ValorAnualFormatado =
                        plano.ValorAnual.ToString(
                            "C",
                            cultura
                        ),

                    ValorPixFormatado =
                        plano.ValorPixAVista.ToString(
                            "C",
                            cultura
                        ),

                    EconomiaPixFormatada =
                        plano.EconomiaPix.ToString(
                            "C",
                            cultura
                        ),

                    Destaque =
                        plano.Tipo ==
                        PlanoProfissionalTipo
                            .Intermediario
                };


            // =================================================
            // BÁSICO
            // =================================================

            card.Beneficios.Add(
                CriarBeneficio(
                    plano,
                    RecursoPlanoProfissional.AcessoPlataforma,
                    "Acesso à plataforma AlinhaVIDA"
                )
            );


            card.Beneficios.Add(
                CriarBeneficio(
                    plano,
                    RecursoPlanoProfissional.ComunidadeProfissionais,
                    "Comunidade de profissionais associados"
                )
            );


            card.Beneficios.Add(
                CriarBeneficio(
                    plano,
                    RecursoPlanoProfissional.AgendaInteligente,
                    "Agenda inteligente"
                )
            );


            card.Beneficios.Add(
                CriarBeneficio(
                    plano,
                    RecursoPlanoProfissional.PainelGerenciamento,
                    "Painel de gerenciamento profissional"
                )
            );


            card.Beneficios.Add(
                CriarBeneficio(
                    plano,
                    RecursoPlanoProfissional.PerfilProfissional,
                    "Perfil profissional na plataforma"
                )
            );


            card.Beneficios.Add(
                CriarBeneficio(
                    plano,
                    RecursoPlanoProfissional.AvaliacaoBemEstarEmocional,
                    "Ferramenta de avaliação de bem-estar emocional"
                )
            );


            // =================================================
            // INTERMEDIÁRIO
            // =================================================

            if (plano.Tipo ==
                    PlanoProfissionalTipo.Intermediario ||
                plano.Tipo ==
                    PlanoProfissionalTipo.Premium)
            {
                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.DestaqueBuscas,
                        "Maior destaque nas buscas da plataforma"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.LinkPersonalizado,
                        "Link personalizado do perfil profissional"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.WhatsApp,
                        "Botão de contato pelo WhatsApp"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.CadastroPacientes,
                        "Cadastro e organização de pacientes"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.LembretesConsultas,
                        "Lembretes de consultas"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.VideoApresentacao,
                        "Vídeo de apresentação profissional"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.GaleriaFotos,
                        "Galeria de fotos do consultório"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.QrCodePersonalizado,
                        "QR Code personalizado"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.RelatorioVisualizacoes,
                        "Relatório de visualizações do perfil"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.RelatorioContatos,
                        "Relatório de solicitações de contato"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.MateriaisEducativos,
                        "Materiais educativos para pacientes"
                    )
                );
            }


            // =================================================
            // PREMIUM
            // =================================================

            if (plano.Tipo ==
                PlanoProfissionalTipo.Premium)
            {
                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.PrioridadeDestaquePublicitario,
                        "Prioridade nos espaços de destaque publicitário"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.CampanhasAlinhaVida,
                        "Participação em campanhas de divulgação do AlinhaVIDA"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.PaginaProfissionalPersonalizada,
                        "Página profissional personalizada"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.DivulgacaoRedesSociais,
                        "Divulgação nas redes sociais do AlinhaVIDA"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.PodcastsEntrevistas,
                        "Possibilidade de participação em podcasts e entrevistas"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.Lives,
                        "Possibilidade de participação em lives"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.ArtigosEducativos,
                        "Publicação de artigos educativos"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.AulasPosicionamentoDigital,
                        "Aulas sobre posicionamento digital médico"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.AulasTreinamentosExclusivos,
                        "Aulas e treinamentos exclusivos"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.EncontrosOnline,
                        "Encontros online com profissionais associados"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.OrientacoesPublicidadeMedica,
                        "Orientações sobre publicidade médica"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.OrientacoesPlanosAcompanhamento,
                        "Orientações para estruturação de planos de acompanhamento de pacientes"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.RelatoriosAvancados,
                        "Relatórios avançados de desempenho"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.SuportePrioritario,
                        "Suporte prioritário"
                    )
                );


                card.Beneficios.Add(
                    CriarBeneficio(
                        plano,
                        RecursoPlanoProfissional.AcessoAntecipado,
                        "Acesso antecipado a novos recursos"
                    )
                );
            }


            return card;
        }


        // =====================================================
        // BENEFÍCIO
        // =====================================================

        private static BeneficioPlanoViewModel
            CriarBeneficio(
                PlanoProfissionalDefinicao plano,
                RecursoPlanoProfissional recurso,
                string texto)
        {
            return new BeneficioPlanoViewModel
            {
                Texto =
                    texto,

                EmBreve =
                    plano.RecursoEstaEmBreve(
                        recurso
                    )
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
        }


        public class BeneficioPlanoViewModel
        {
            public string Texto { get; set; } =
                "";


            public bool EmBreve { get; set; }
        }
    }
}