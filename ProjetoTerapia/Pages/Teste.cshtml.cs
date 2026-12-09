using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using System.Globalization;

namespace ProjetoTerapia.Pages
{
    public class TesteModel : PageModel
    {
        private readonly AppDbContext
            _context;


        // =====================================================
        // CHAVES DO RESULTADO TEMPORÁRIO
        // =====================================================

        private const string SessionNivel =
            "TesteResultadoNivel";

        private const string SessionScoreFinal =
            "TesteResultadoScoreFinal";

        private const string SessionAnsiedade =
            "TesteResultadoAnsiedade";

        private const string SessionDepressao =
            "TesteResultadoDepressao";

        private const string SessionMensagem =
            "TesteResultadoMensagem";

        private const string SessionRecomendacao =
            "TesteResultadoRecomendacao";

        private const string SessionResultadoSalvo =
            "TesteResultadoSalvo";


        // =====================================================
        // CONSTRUTOR
        // =====================================================

        public TesteModel(
            AppDbContext context)
        {
            _context =
                context;
        }


        // =====================================================
        // DADOS
        // =====================================================

        public bool PacienteLogado { get; set; }


        public string NomePaciente { get; set; } =
            "";


        public List<Pergunta> Perguntas { get; set; } =
            new();


        [BindProperty]
        public List<bool> Respostas { get; set; } =
            new();


        public bool MostrarResultado { get; set; }


        public string Nivel { get; set; } =
            "";


        public double ScoreFinal { get; set; }


        public double PorcentagemAnsiedade { get; set; }


        public double PorcentagemDepressao { get; set; }


        public string Mensagem { get; set; } =
            "";


        public string Recomendacao { get; set; } =
            "";


        public bool ResultadoSalvo { get; set; }


        // =====================================================
        // GET
        // =====================================================

        public IActionResult OnGet(
            bool resultado = false)
        {
            /*
             * A home não consulta o Azure SQL apenas para
             * descobrir se existe uma sessão de paciente.
             */
            CarregarPacienteLogadoDaSessao();


            var teste =
                new Teste();


            Perguntas =
                teste.Perguntas;


            if (!resultado)
            {
                MostrarResultado =
                    false;


                ResultadoSalvo =
                    false;


                LimparResultadoDaSessao();


                return Page();
            }


            var resultadoEncontrado =
                CarregarResultadoDaSessao();


            if (!resultadoEncontrado)
            {
                return RedirectToPage(
                    "/Teste"
                );
            }


            MostrarResultado =
                true;


            return Page();
        }


        // =====================================================
        // POST
        // =====================================================

        public async Task<IActionResult> OnPostAsync()
        {
            var teste =
                new Teste();


            Perguntas =
                teste.Perguntas;


            if (Respostas == null ||
                Respostas.Count != Perguntas.Count)
            {
                CarregarPacienteLogadoDaSessao();


                MostrarResultado =
                    false;


                ModelState.AddModelError(
                    "",
                    "Responda todas as perguntas antes de finalizar o teste."
                );


                return Page();
            }


            int ansiedade =
                0;

            int depressao =
                0;

            int maxAnsiedade =
                0;

            int maxDepressao =
                0;


            for (
                int i = 0;
                i < Perguntas.Count;
                i++)
            {
                int pontos =
                    Respostas[i]
                        ? 10
                        : 0;


                if (Perguntas[i].Tipo == "A")
                {
                    ansiedade +=
                        pontos;

                    maxAnsiedade +=
                        10;
                }
                else
                {
                    depressao +=
                        pontos;

                    maxDepressao +=
                        10;
                }
            }


            PorcentagemAnsiedade =
                maxAnsiedade > 0
                    ? Math.Round(
                        ansiedade
                        *
                        100.0
                        /
                        maxAnsiedade,
                        1
                    )
                    : 0;


            PorcentagemDepressao =
                maxDepressao > 0
                    ? Math.Round(
                        depressao
                        *
                        100.0
                        /
                        maxDepressao,
                        1
                    )
                    : 0;


            ScoreFinal =
                Math.Round(
                    (
                        PorcentagemAnsiedade
                        +
                        PorcentagemDepressao
                    )
                    /
                    2.0,
                    1
                );


            DefinirClassificacao();


            ResultadoSalvo =
                await SalvarResultadoSePacienteLogadoAsync(
                    ansiedade,
                    depressao
                );


            SalvarResultadoNaSessao();


            return RedirectToPage(
                "/Teste",
                new
                {
                    resultado =
                        true
                }
            );
        }


        // =====================================================
        // CLASSIFICAÇÃO
        // =====================================================

        private void DefinirClassificacao()
        {
            if (ScoreFinal >= 80)
            {
                Nivel =
                    "Muito Alto";


                Mensagem =
                    "Seu resultado indica sinais emocionais intensos que merecem atenção prioritária.";


                Recomendacao =
                    "Considere buscar apoio profissional o quanto antes para avaliar seu momento com mais profundidade e receber orientação adequada.";


                return;
            }


            if (ScoreFinal >= 60)
            {
                Nivel =
                    "Alto";


                Mensagem =
                    "Seu resultado sugere sinais importantes de sofrimento emocional.";


                Recomendacao =
                    "Buscar acompanhamento profissional pode ajudar você a compreender melhor esses sinais e construir estratégias de cuidado.";


                return;
            }


            if (ScoreFinal >= 40)
            {
                Nivel =
                    "Moderado";


                Mensagem =
                    "Alguns sinais emocionais merecem atenção.";


                Recomendacao =
                    "Uma conversa com um profissional pode ajudar a entender o que está acontecendo e orientar próximos passos.";


                return;
            }


            if (ScoreFinal >= 25)
            {
                Nivel =
                    "Levemente Moderado";


                Mensagem =
                    "Seu resultado demonstra sinais leves de atenção emocional.";


                Recomendacao =
                    "Cuidados com a rotina, autocuidado e orientação profissional quando necessário podem ajudar a preservar seu bem-estar.";


                return;
            }


            Nivel =
                "Leve";


            Mensagem =
                "Seu resultado indica poucos sinais de sofrimento emocional no momento.";


            Recomendacao =
                "Continue observando seu bem-estar, mantendo hábitos saudáveis e buscando apoio sempre que sentir necessidade.";
        }


        // =====================================================
        // SALVAR HISTÓRICO
        // =====================================================

        private async Task<bool>
            SalvarResultadoSePacienteLogadoAsync(
                int ansiedade,
                int depressao)
        {
            var pacienteIdSessao =
                HttpContext
                    .Session
                    .GetString(
                        "PacienteLogado"
                    );


            if (!int.TryParse(
                pacienteIdSessao,
                out int pacienteId))
            {
                return false;
            }


            var pacienteExiste =
                await _context
                    .Pacientes
                    .AsNoTracking()
                    .AnyAsync(
                        p =>
                            p.Id ==
                            pacienteId,
                        HttpContext
                            .RequestAborted
                    );


            if (!pacienteExiste)
            {
                HttpContext
                    .Session
                    .Remove(
                        "PacienteLogado"
                    );


                return false;
            }


            var resultado =
                new ResultadoTestePaciente
                {
                    PacienteId =
                        pacienteId,

                    PontuacaoAnsiedade =
                        ansiedade,

                    PontuacaoDepressao =
                        depressao,

                    PercentualAnsiedade =
                        Convert.ToDecimal(
                            PorcentagemAnsiedade
                        ),

                    PercentualDepressao =
                        Convert.ToDecimal(
                            PorcentagemDepressao
                        ),

                    ResultadoFinal =
                        DefinirResultadoFinal(),

                    Nivel =
                        Nivel,

                    Mensagem =
                        Mensagem,

                    DataResultado =
                        DateTime.Now
                };


            _context
                .ResultadosTestePacientes
                .Add(
                    resultado
                );


            await _context
                .SaveChangesAsync(
                    HttpContext
                        .RequestAborted
                );


            return true;
        }


        // =====================================================
        // RESULTADO FINAL
        // =====================================================

        private string DefinirResultadoFinal()
        {
            if (ScoreFinal < 25)
            {
                return
                    "Bem-estar preservado";
            }


            var diferenca =
                Math.Abs(
                    PorcentagemAnsiedade
                    -
                    PorcentagemDepressao
                );


            if (PorcentagemAnsiedade >= 40 &&
                PorcentagemDepressao >= 40 &&
                diferenca <= 20)
            {
                return
                    "Sinais mistos";
            }


            if (PorcentagemAnsiedade >
                PorcentagemDepressao)
            {
                return
                    "Sinais predominantes de ansiedade";
            }


            if (PorcentagemDepressao >
                PorcentagemAnsiedade)
            {
                return
                    "Sinais predominantes de depressão";
            }


            return
                "Atenção emocional";
        }


        // =====================================================
        // SALVAR RESULTADO NA SESSÃO
        // =====================================================

        private void SalvarResultadoNaSessao()
        {
            HttpContext.Session.SetString(
                SessionNivel,
                Nivel
            );


            HttpContext.Session.SetString(
                SessionScoreFinal,
                ScoreFinal.ToString(
                    CultureInfo.InvariantCulture
                )
            );


            HttpContext.Session.SetString(
                SessionAnsiedade,
                PorcentagemAnsiedade.ToString(
                    CultureInfo.InvariantCulture
                )
            );


            HttpContext.Session.SetString(
                SessionDepressao,
                PorcentagemDepressao.ToString(
                    CultureInfo.InvariantCulture
                )
            );


            HttpContext.Session.SetString(
                SessionMensagem,
                Mensagem
            );


            HttpContext.Session.SetString(
                SessionRecomendacao,
                Recomendacao
            );


            HttpContext.Session.SetString(
                SessionResultadoSalvo,
                ResultadoSalvo
                    ? "true"
                    : "false"
            );
        }


        // =====================================================
        // CARREGAR RESULTADO DA SESSÃO
        // =====================================================

        private bool CarregarResultadoDaSessao()
        {
            var nivel =
                HttpContext.Session.GetString(
                    SessionNivel
                );


            var score =
                HttpContext.Session.GetString(
                    SessionScoreFinal
                );


            var ansiedade =
                HttpContext.Session.GetString(
                    SessionAnsiedade
                );


            var depressao =
                HttpContext.Session.GetString(
                    SessionDepressao
                );


            if (string.IsNullOrWhiteSpace(nivel) ||
                string.IsNullOrWhiteSpace(score) ||
                string.IsNullOrWhiteSpace(ansiedade) ||
                string.IsNullOrWhiteSpace(depressao))
            {
                return false;
            }


            if (!double.TryParse(
                score,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var scoreFinal))
            {
                return false;
            }


            if (!double.TryParse(
                ansiedade,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var percentualAnsiedade))
            {
                return false;
            }


            if (!double.TryParse(
                depressao,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var percentualDepressao))
            {
                return false;
            }


            Nivel =
                nivel;


            ScoreFinal =
                scoreFinal;


            PorcentagemAnsiedade =
                percentualAnsiedade;


            PorcentagemDepressao =
                percentualDepressao;


            Mensagem =
                HttpContext.Session.GetString(
                    SessionMensagem
                )
                ?? "";


            Recomendacao =
                HttpContext.Session.GetString(
                    SessionRecomendacao
                )
                ?? "";


            ResultadoSalvo =
                string.Equals(
                    HttpContext.Session.GetString(
                        SessionResultadoSalvo
                    ),
                    "true",
                    StringComparison.OrdinalIgnoreCase
                );


            return true;
        }


        // =====================================================
        // LIMPAR RESULTADO
        // =====================================================

        private void LimparResultadoDaSessao()
        {
            HttpContext.Session.Remove(
                SessionNivel
            );


            HttpContext.Session.Remove(
                SessionScoreFinal
            );


            HttpContext.Session.Remove(
                SessionAnsiedade
            );


            HttpContext.Session.Remove(
                SessionDepressao
            );


            HttpContext.Session.Remove(
                SessionMensagem
            );


            HttpContext.Session.Remove(
                SessionRecomendacao
            );


            HttpContext.Session.Remove(
                SessionResultadoSalvo
            );
        }


        // =====================================================
        // PACIENTE LOGADO
        // =====================================================

        private void CarregarPacienteLogadoDaSessao()
        {
            var pacienteIdSessao =
                HttpContext
                    .Session
                    .GetString(
                        "PacienteLogado"
                    );


            if (!int.TryParse(
                pacienteIdSessao,
                out _))
            {
                PacienteLogado =
                    false;


                NomePaciente =
                    "";


                if (!string.IsNullOrWhiteSpace(
                    pacienteIdSessao))
                {
                    HttpContext
                        .Session
                        .Remove(
                            "PacienteLogado"
                        );
                }


                return;
            }


            PacienteLogado =
                true;


            NomePaciente =
                "";
        }
    }
}