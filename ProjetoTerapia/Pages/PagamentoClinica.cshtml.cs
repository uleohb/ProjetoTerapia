using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ProjetoTerapia.Models;
using ProjetoTerapia.Services;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ProjetoTerapia.Pages
{
    public class PagamentoClinicaModel : PageModel
    {
        // =====================================================
        // SESSÃO
        // =====================================================

        private const string CHAVE_PLANO =
            "PlanoProfissionalSelecionado";


        private const string CHAVE_PIX =
            "PixPlanoPendenteId";


        // =====================================================
        // TERMOS
        // =====================================================

        private const string VERSAO_TERMOS =
            "1.0";


        private const string VERSAO_PRIVACIDADE =
            "1.0";


        // =====================================================
        // DEPENDÊNCIAS
        // =====================================================

        private readonly AppDbContext _context;


        private readonly PagamentoPlanoAnualService
            _pagamentoService;


        private readonly IConfiguration
            _config;


        private readonly IWebHostEnvironment
            _environment;


        // =====================================================
        // CONSTRUTOR
        // =====================================================

        public PagamentoClinicaModel(
            AppDbContext context,
            PagamentoPlanoAnualService pagamentoService,
            IConfiguration config,
            IWebHostEnvironment environment)
        {
            _context =
                context;


            _pagamentoService =
                pagamentoService;


            _config =
                config;


            _environment =
                environment;
        }


        // =====================================================
        // PROPRIEDADES DA PÁGINA
        // =====================================================

        public Clinica? Clinica { get; set; }


        public PlanoProfissionalDefinicao?
            PlanoSelecionado
        { get; set; }


        public bool PlanoAtualVigente { get; set; }


        public bool PlanoVencido { get; set; }


        public string NomePlanoAtual { get; set; } =
            "";


        public string ValorPlanoAtualFormatado { get; set; } =
            "";


        public string DataVencimentoFormatada { get; set; } =
            "";


        public string ValorAnualFormatado { get; set; } =
            "";


        public string ValorPixFormatado { get; set; } =
            "";


        public string EconomiaPixFormatada { get; set; } =
            "";


        // =====================================================
        // FORMULÁRIO
        // =====================================================

        [BindProperty]
        public bool AceitouTermosEPrivacidade { get; set; }


        [BindProperty]
        public bool AceitouCondicoesPagamento { get; set; }


        [BindProperty]
        public string NomePagador { get; set; } =
            "";


        [BindProperty]
        public string CpfPagador { get; set; } =
            "";


        // =====================================================
        // PIX
        // =====================================================

        public string PixPaymentId { get; set; } =
            "";


        public string PixQrCode { get; set; } =
            "";


        public string PixQrCodeBase64 { get; set; } =
            "";


        public string PixTicketUrl { get; set; } =
            "";


        public bool PixGerado =>
            !string.IsNullOrWhiteSpace(
                PixPaymentId
            );


        // =====================================================
        // GET
        // =====================================================

        public async Task<IActionResult> OnGetAsync()
        {
            var carregouClinica =
                await CarregarClinicaAsync();


            if (!carregouClinica)
            {
                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            // =================================================
            // RETORNO DO CHECKOUT PRO
            // =================================================

            var paymentId =
                Request.Query[
                    "payment_id"
                ]
                .ToString();


            /*
             * Alguns retornos também podem utilizar
             * collection_id.
             */
            if (string.IsNullOrWhiteSpace(
                paymentId))
            {
                paymentId =
                    Request.Query[
                        "collection_id"
                    ]
                    .ToString();
            }


            if (!string.IsNullOrWhiteSpace(
                paymentId))
            {
                var resultado =
                    await _pagamentoService
                        .ProcessarPagamentoPorIdAsync(
                            paymentId
                        );


                if (resultado.ClinicaId.HasValue &&
                    resultado.ClinicaId.Value ==
                    Clinica!.Id)
                {
                    if (resultado.Aprovado)
                    {
                        LimparPagamentoPendente();


                        TempData["Sucesso"] =
                            "Pagamento aprovado! Seu plano profissional foi ativado por 12 meses.";


                        return RedirectToPage(
                            "/PagamentoClinica"
                        );
                    }


                    if (resultado.Pendente)
                    {
                        TempData["Aviso"] =
                            "Seu pagamento está sendo processado pelo Mercado Pago.";
                    }
                }
            }


            // =================================================
            // STATUS ATUAL
            // =================================================

            AtualizarStatusPlano();


            if (PlanoAtualVigente)
            {
                return Page();
            }


            // =================================================
            // PLANO ESCOLHIDO
            // =================================================

            if (!CarregarPlanoSelecionado())
            {
                return Redirect("/profissional/planos");
            }


            PrepararDadosFormulario();


            // =================================================
            // PIX PENDENTE
            // =================================================

            await CarregarPixPendenteAsync();


            /*
             * O processamento acima pode ter
             * ativado o plano.
             */
            AtualizarStatusPlano();


            return Page();
        }


        // =====================================================
        // POST - INICIAR PAGAMENTO
        // =====================================================

        public async Task<IActionResult> OnPostIniciarAsync(
            string formaPagamento)
        {
            var carregouClinica =
                await CarregarClinicaAsync();


            if (!carregouClinica)
            {
                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            AtualizarStatusPlano();


            /*
             * Segurança:
             * não cria nova cobrança para
             * plano ainda vigente.
             */
            if (PlanoAtualVigente)
            {
                return RedirectToPage(
                    "/PainelClinica"
                );
            }


            if (!CarregarPlanoSelecionado())
            {
                return Redirect("/profissional/planos");
            }


            formaPagamento =
                (
                    formaPagamento
                    ??
                    ""
                )
                .Trim()
                .ToUpperInvariant();


            if (formaPagamento != "CARTAO" &&
                formaPagamento != "PIX")
            {
                TempData["Erro"] =
                    "Forma de pagamento inválida.";


                return RedirectToPage(
                    "/PagamentoClinica"
                );
            }


            // =================================================
            // ACEITES
            // =================================================

            if (!AceitouTermosEPrivacidade ||
                !AceitouCondicoesPagamento)
            {
                TempData["Erro"] =
                    "Leia e aceite os Termos de Uso, a Política de Privacidade e as condições de pagamento.";


                return RedirectToPage(
                    "/PagamentoClinica"
                );
            }


            // =================================================
            // CPF PARA PIX
            // =================================================

            if (formaPagamento == "PIX" &&
                !CpfValido(
                    CpfPagador
                ))
            {
                TempData["Erro"] =
                    "Informe um CPF válido para gerar o PIX.";


                return RedirectToPage(
                    "/PagamentoClinica"
                );
            }


            var valorInformado =
                formaPagamento == "PIX"

                    ? PlanoSelecionado!
                        .ValorPixAVista

                    : PlanoSelecionado!
                        .ValorAnual;


            try
            {
                // =================================================
                // REGISTRAR ACEITE
                // =================================================

                await RegistrarAceiteAsync(
                    Clinica!,
                    PlanoSelecionado!,
                    formaPagamento,
                    valorInformado
                );


                var baseUrl =
                    ObterBaseUrlPublica();


                // =================================================
                // CARTÃO
                // =================================================

                if (formaPagamento == "CARTAO")
                {
                    /*
                     * Remove eventual PIX antigo
                     * salvo na sessão.
                     */
                    HttpContext.Session.Remove(
                        CHAVE_PIX
                    );


                    var checkout =
                        await _pagamentoService
                            .CriarCheckoutCartaoAsync(
                                Clinica!,
                                PlanoSelecionado!,
                                baseUrl
                            );


                    return Redirect(
                        checkout.InitPoint
                    );
                }


                // =================================================
                // PIX
                // =================================================

                var pix =
                    await _pagamentoService
                        .CriarPixAsync(
                            Clinica!,
                            PlanoSelecionado!,
                            NomePagador,
                            CpfPagador,
                            baseUrl
                        );


                HttpContext.Session.SetString(
                    CHAVE_PIX,
                    pix.PaymentId
                );


                PixPaymentId =
                    pix.PaymentId;


                PixQrCode =
                    pix.QrCode
                    ??
                    "";


                PixQrCodeBase64 =
                    pix.QrCodeBase64
                    ??
                    "";


                PixTicketUrl =
                    pix.TicketUrl
                    ??
                    "";


                PrepararValoresPlano();


                return Page();
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "=============================================="
                );


                Console.WriteLine(
                    "ERRO AO INICIAR PAGAMENTO ALINHAVIDA"
                );


                Console.WriteLine(
                    ex.ToString()
                );


                Console.WriteLine(
                    "=============================================="
                );


                TempData["Erro"] =
                    ex.Message;


                return RedirectToPage(
                    "/PagamentoClinica"
                );
            }
        }


        // =====================================================
        // STATUS DO PIX
        // =====================================================

        public async Task<IActionResult>
            OnGetStatusPagamentoAsync(
                string id)
        {
            var carregouClinica =
                await CarregarClinicaAsync();


            if (!carregouClinica ||
                Clinica == null)
            {
                return new JsonResult(
                    new
                    {
                        aprovado =
                            false,

                        status =
                            "unauthorized"
                    }
                )
                {
                    StatusCode =
                        StatusCodes
                            .Status401Unauthorized
                };
            }


            if (string.IsNullOrWhiteSpace(
                id))
            {
                return new JsonResult(
                    new
                    {
                        aprovado =
                            false,

                        status =
                            "invalid"
                    }
                )
                {
                    StatusCode =
                        StatusCodes
                            .Status400BadRequest
                };
            }


            var consulta =
                await _pagamentoService
                    .ConsultarPagamentoPlanoAsync(
                        id
                    );


            /*
             * Impede uma conta de consultar
             * pagamento pertencente a outra.
             */
            if (consulta == null ||
                consulta.ClinicaId !=
                Clinica.Id)
            {
                return new JsonResult(
                    new
                    {
                        aprovado =
                            false,

                        status =
                            "not_found"
                    }
                )
                {
                    StatusCode =
                        StatusCodes
                            .Status404NotFound
                };
            }


            var resultado =
                await _pagamentoService
                    .ProcessarPagamentoPorIdAsync(
                        id
                    );


            if (resultado.Aprovado)
            {
                LimparPagamentoPendente();


                return new JsonResult(
                    new
                    {
                        aprovado =
                            true,

                        status =
                            "approved",

                        redirect =
                            "/PagamentoClinica"
                    }
                );
            }


            return new JsonResult(
                new
                {
                    aprovado =
                        false,

                    status =
                        consulta.Status
                }
            );
        }


        // =====================================================
        // CARREGAR CLÍNICA
        // =====================================================

        private async Task<bool>
            CarregarClinicaAsync()
        {
            var id =
                HttpContext
                    .Session
                    .GetString(
                        "ClinicaLogada"
                    );


            if (string.IsNullOrWhiteSpace(
                    id)
                ||
                !int.TryParse(
                    id,
                    out int clinicaId))
            {
                return false;
            }


            Clinica =
                await _context
                    .Clinicas
                    .FirstOrDefaultAsync(
                        c =>
                            c.Id ==
                            clinicaId
                    );


            if (Clinica == null)
            {
                HttpContext.Session.Remove(
                    "ClinicaLogada"
                );


                return false;
            }


            return true;
        }


        // =====================================================
        // STATUS DO PLANO ATUAL
        // =====================================================

        private void AtualizarStatusPlano()
        {
            if (Clinica == null)
            {
                PlanoVencido =
                    false;


                PlanoAtualVigente =
                    false;


                NomePlanoAtual =
                    "";


                ValorPlanoAtualFormatado =
                    "";


                DataVencimentoFormatada =
                    "";


                return;
            }


            PlanoVencido =
                Clinica
                    .DataVencimento
                    .HasValue
                &&
                Clinica
                    .DataVencimento
                    .Value
                    .Date
                <
                DateTime.Today;


            PlanoAtualVigente =
                Clinica.Pago
                &&
                !PlanoVencido;


            NomePlanoAtual =
                string.IsNullOrWhiteSpace(
                    Clinica.NomePlano
                )

                    ? "Plano profissional"

                    : Clinica.NomePlano;


            var cultura =
                new CultureInfo(
                    "pt-BR"
                );


            ValorPlanoAtualFormatado =
                Clinica
                    .ValorPlano
                    .HasValue

                    ? Clinica
                        .ValorPlano
                        .Value
                        .ToString(
                            "C",
                            cultura
                        )

                    : "Não informado";


            DataVencimentoFormatada =
                Clinica
                    .DataVencimento
                    .HasValue

                    ? Clinica
                        .DataVencimento
                        .Value
                        .ToString(
                            "dd/MM/yyyy"
                        )

                    : "Não informado";
        }


        // =====================================================
        // PLANO ESCOLHIDO
        // =====================================================

        private bool CarregarPlanoSelecionado()
        {
            var codigo =
                HttpContext
                    .Session
                    .GetString(
                        CHAVE_PLANO
                    );


            if (string.IsNullOrWhiteSpace(
                codigo))
            {
                PlanoSelecionado =
                    null;


                return false;
            }


            PlanoSelecionado =
                PlanoProfissionalCatalogo
                    .PlanosDisponiveis
                    .FirstOrDefault(
                        plano =>
                            string.Equals(
                                plano.Codigo,
                                codigo,
                                StringComparison
                                    .OrdinalIgnoreCase
                            )
                    );


            if (PlanoSelecionado == null)
            {
                HttpContext.Session.Remove(
                    CHAVE_PLANO
                );


                return false;
            }


            PrepararValoresPlano();


            return true;
        }


        // =====================================================
        // PREÇOS
        // =====================================================

        private void PrepararValoresPlano()
        {
            if (PlanoSelecionado == null)
            {
                ValorAnualFormatado =
                    "";


                ValorPixFormatado =
                    "";


                EconomiaPixFormatada =
                    "";


                return;
            }


            var cultura =
                new CultureInfo(
                    "pt-BR"
                );


            ValorAnualFormatado =
                PlanoSelecionado
                    .ValorAnual
                    .ToString(
                        "C",
                        cultura
                    );


            ValorPixFormatado =
                PlanoSelecionado
                    .ValorPixAVista
                    .ToString(
                        "C",
                        cultura
                    );


            EconomiaPixFormatada =
                PlanoSelecionado
                    .EconomiaPix
                    .ToString(
                        "C",
                        cultura
                    );
        }


        // =====================================================
        // DADOS DO PAGADOR
        // =====================================================

        private void PrepararDadosFormulario()
        {
            if (Clinica == null)
            {
                return;
            }


            if (string.IsNullOrWhiteSpace(
                NomePagador))
            {
                NomePagador =
                    Clinica.Nome
                    ??
                    "";
            }


            if (string.IsNullOrWhiteSpace(
                CpfPagador))
            {
                CpfPagador =
                    Clinica.CPF
                    ??
                    "";
            }
        }


        // =====================================================
        // PIX PENDENTE
        // =====================================================

        private async Task
            CarregarPixPendenteAsync()
        {
            if (Clinica == null)
            {
                return;
            }


            var paymentId =
                HttpContext
                    .Session
                    .GetString(
                        CHAVE_PIX
                    );


            if (string.IsNullOrWhiteSpace(
                paymentId))
            {
                return;
            }


            var consulta =
                await _pagamentoService
                    .ConsultarPagamentoPlanoAsync(
                        paymentId
                    );


            /*
             * PIX inexistente ou pertencente
             * a outra clínica.
             */
            if (consulta == null ||
                consulta.ClinicaId !=
                Clinica.Id)
            {
                HttpContext.Session.Remove(
                    CHAVE_PIX
                );


                return;
            }


            // =================================================
            // APROVADO
            // =================================================

            if (string.Equals(
                consulta.Status,
                "approved",
                StringComparison.OrdinalIgnoreCase))
            {
                await _pagamentoService
                    .ProcessarPagamentoPorIdAsync(
                        paymentId
                    );


                LimparPagamentoPendente();


                return;
            }


            // =================================================
            // FINALIZADO SEM PAGAMENTO
            // =================================================

            if (string.Equals(
                    consulta.Status,
                    "rejected",
                    StringComparison.OrdinalIgnoreCase)
                ||
                string.Equals(
                    consulta.Status,
                    "cancelled",
                    StringComparison.OrdinalIgnoreCase))
            {
                HttpContext.Session.Remove(
                    CHAVE_PIX
                );


                return;
            }


            // =================================================
            // PENDENTE
            // =================================================

            PixPaymentId =
                consulta.PaymentId;


            PixQrCode =
                consulta.QrCode
                ??
                "";


            PixQrCodeBase64 =
                consulta.QrCodeBase64
                ??
                "";


            PixTicketUrl =
                consulta.TicketUrl
                ??
                "";
        }


        // =====================================================
        // REGISTRAR ACEITE
        // =====================================================

        private async Task RegistrarAceiteAsync(
            Clinica clinica,
            PlanoProfissionalDefinicao plano,
            string formaPagamento,
            decimal valor)
        {
            var hashTermos =
                await CalcularHashArquivoAsync(
                    Path.Combine(
                        "Pages",
                        "TermosProfissional.cshtml"
                    ),
                    $"AlinhaVIDA-TermosProfissionais-{VERSAO_TERMOS}"
                );


            var hashPrivacidade =
                await CalcularHashArquivoAsync(
                    Path.Combine(
                        "Pages",
                        "PoliticaPrivacidade.cshtml"
                    ),
                    $"AlinhaVIDA-PoliticaPrivacidade-{VERSAO_PRIVACIDADE}"
                );


            var aceite =
                new AceiteTermoProfissional
                {
                    ClinicaId =
                        clinica.Id,


                    VersaoTermos =
                        VERSAO_TERMOS,


                    HashTermos =
                        hashTermos,


                    AceitouTermos =
                        true,


                    VersaoPoliticaPrivacidade =
                        VERSAO_PRIVACIDADE,


                    HashPoliticaPrivacidade =
                        hashPrivacidade,


                    AceitouPoliticaPrivacidade =
                        true,


                    /*
                     * NOVO MODELO:
                     * sem cobrança recorrente automática.
                     */
                    AceitouCobrancaRecorrente =
                        false,


                    ValorInformado =
                        valor,


                    DiasTesteGratisInformados =
                        0,


                    PeriodicidadeInformada =
                        formaPagamento == "PIX"

                            ? "Anual - PIX à vista"

                            : "Anual - Cartão",


                    DataAceiteUtc =
                        DateTime.UtcNow,


                    IpAceite =
                        HttpContext
                            .Connection
                            .RemoteIpAddress?
                            .ToString(),


                    UserAgent =
                        LimitarTexto(
                            Request
                                .Headers[
                                    "User-Agent"
                                ]
                                .ToString(),
                            1000
                        ),


                    OrigemAceite =
                        $"PagamentoClinica-{plano.Codigo}-{formaPagamento}",


                    NomeProfissionalSnapshot =
                        LimitarTexto(
                            string.IsNullOrWhiteSpace(
                                clinica.Nome
                            )

                                ? NomePagador

                                : clinica.Nome,
                            200
                        ),


                    EmailSnapshot =
                        LimitarTexto(
                            clinica.Email,
                            320
                        ),


                    DocumentoSnapshot =
                        LimitarTexto(
                            clinica.Documento,
                            50
                        ),


                    CpfSnapshot =
                        LimitarTexto(
                            string.IsNullOrWhiteSpace(
                                clinica.CPF
                            )

                                ? CpfPagador

                                : clinica.CPF,
                            30
                        )
                };


            _context
                .AceitesTermosProfissionais
                .Add(
                    aceite
                );


            await _context
                .SaveChangesAsync();
        }


        // =====================================================
        // HASH DO DOCUMENTO
        // =====================================================

        private async Task<string>
            CalcularHashArquivoAsync(
                string caminhoRelativo,
                string fallback)
        {
            try
            {
                var caminhoCompleto =
                    Path.Combine(
                        _environment
                            .ContentRootPath,
                        caminhoRelativo
                    );


                if (System.IO.File.Exists(
                    caminhoCompleto))
                {
                    var bytes =
                        await System.IO.File
                            .ReadAllBytesAsync(
                                caminhoCompleto
                            );


                    return Convert
                        .ToHexString(
                            SHA256.HashData(
                                bytes
                            )
                        );
                }
            }
            catch
            {
                /*
                 * Usa fallback abaixo.
                 */
            }


            var fallbackBytes =
                Encoding.UTF8
                    .GetBytes(
                        fallback
                    );


            return Convert
                .ToHexString(
                    SHA256.HashData(
                        fallbackBytes
                    )
                );
        }


        // =====================================================
        // URL PÚBLICA
        // =====================================================

        private string ObterBaseUrlPublica()
        {
            var configurada =
                _config[
                    "MercadoPago:BaseUrl"
                ];


            if (!string.IsNullOrWhiteSpace(
                configurada))
            {
                return configurada
                    .Trim()
                    .TrimEnd('/');
            }


            var atual =
                $"{Request.Scheme}://{Request.Host}"
                    .TrimEnd('/');


            /*
             * Mercado Pago não consegue
             * retornar para localhost.
             */
            if (atual.Contains(
                "localhost",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception(
                    "Configure MercadoPago:BaseUrl com a URL pública do ngrok antes de testar pagamentos."
                );
            }


            return atual;
        }


        // =====================================================
        // CPF
        // =====================================================

        private static bool CpfValido(
            string? cpf)
        {
            var numeros =
                new string(
                    (
                        cpf
                        ??
                        ""
                    )
                    .Where(
                        char.IsDigit
                    )
                    .ToArray()
                );


            if (numeros.Length != 11)
            {
                return false;
            }


            /*
             * Impede CPFs com todos os
             * números iguais.
             */
            if (numeros
                .Distinct()
                .Count()
                == 1)
            {
                return false;
            }


            var soma =
                0;


            for (
                var i = 0;
                i < 9;
                i++)
            {
                soma +=
                    (
                        numeros[i]
                        -
                        '0'
                    )
                    *
                    (
                        10
                        -
                        i
                    );
            }


            var resto =
                soma % 11;


            var primeiroDigito =
                resto < 2

                    ? 0

                    : 11 - resto;


            if (primeiroDigito !=
                numeros[9] - '0')
            {
                return false;
            }


            soma =
                0;


            for (
                var i = 0;
                i < 10;
                i++)
            {
                soma +=
                    (
                        numeros[i]
                        -
                        '0'
                    )
                    *
                    (
                        11
                        -
                        i
                    );
            }


            resto =
                soma % 11;


            var segundoDigito =
                resto < 2

                    ? 0

                    : 11 - resto;


            return segundoDigito ==
                numeros[10] - '0';
        }


        // =====================================================
        // LIMPAR PAGAMENTO
        // =====================================================

        private void LimparPagamentoPendente()
        {
            HttpContext.Session.Remove(
                CHAVE_PLANO
            );


            HttpContext.Session.Remove(
                CHAVE_PIX
            );
        }


        // =====================================================
        // LIMITAR TEXTO
        // =====================================================

        private static string? LimitarTexto(
            string? texto,
            int tamanhoMaximo)
        {
            if (string.IsNullOrWhiteSpace(
                texto))
            {
                return texto;
            }


            if (texto.Length <=
                tamanhoMaximo)
            {
                return texto;
            }


            return texto.Substring(
                0,
                tamanhoMaximo
            );
        }
    

        // =====================================================
        // TROCAR FORMA DE PAGAMENTO
        // =====================================================

        public IActionResult OnPostTrocarFormaPagamento()
        {
            /*
             * Remove somente o PIX pendente da sessão.
             * O plano escolhido continua salvo para permitir
             * que o usuário escolha cartão ou gere outro PIX.
             */
            HttpContext.Session.Remove(
                CHAVE_PIX
            );


            return RedirectToPage(
                "/PagamentoClinica"
            );
        }

    }
}
