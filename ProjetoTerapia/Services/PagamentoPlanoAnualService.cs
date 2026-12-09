using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjetoTerapia.Services
{
    public class PagamentoPlanoAnualService
    {
        private const string PREFIXO_REFERENCIA =
            "ALINHAVIDA-ANUAL-";


        private readonly AppDbContext _context;

        private readonly IHttpClientFactory
            _httpClientFactory;

        private readonly IConfiguration
            _config;

        private readonly EmailService
            _emailService;

        private readonly ILogger<
            PagamentoPlanoAnualService>
            _logger;


        public PagamentoPlanoAnualService(
            AppDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration config,
            EmailService emailService,
            ILogger<PagamentoPlanoAnualService> logger)
        {
            _context =
                context;

            _httpClientFactory =
                httpClientFactory;

            _config =
                config;

            _emailService =
                emailService;

            _logger =
                logger;
        }


        // =====================================================
        // CRIAR CHECKOUT DO CARTÃO
        // =====================================================

        public async Task<CheckoutCartaoResultado>
            CriarCheckoutCartaoAsync(
                Clinica clinica,
                PlanoProfissionalDefinicao plano,
                string baseUrl)
        {
            baseUrl =
                NormalizarBaseUrl(
                    baseUrl
                );


            var externalReference =
                CriarExternalReference(
                    clinica.Id,
                    plano.Codigo,
                    "CARTAO"
                );


            var payload =
                new
                {
                    items =
                        new[]
                        {
                            new
                            {
                                id =
                                    plano.Codigo,

                                title =
                                    $"AlinhaVIDA - {plano.Nome}",

                                description =
                                    "Plano profissional anual AlinhaVIDA",

                                currency_id =
                                    "BRL",

                                quantity =
                                    1,

                                unit_price =
                                    plano.ValorAnual
                            }
                        },


                    payer =
                        new
                        {
                            email =
                                clinica.Email
                        },


                    external_reference =
                        externalReference,


                    notification_url =
                        $"{baseUrl}/webhooks/mercadopago/planos",


                    back_urls =
                        new
                        {
                            success =
                                $"{baseUrl}/PagamentoClinica?retorno=sucesso",

                            pending =
                                $"{baseUrl}/PagamentoClinica?retorno=pendente",

                            failure =
                                $"{baseUrl}/PagamentoClinica?retorno=falha"
                        },


                    auto_return =
                        "approved",


                    statement_descriptor =
                        "ALINHAVIDA",


                    /*
                     * O valor desta preferência é SEMPRE
                     * o valor anual cheio.
                     *
                     * PIX não é oferecido neste checkout,
                     * pois o PIX possui desconto próprio
                     * e será criado separadamente.
                     */
                    payment_methods =
                        new
                        {
                            excluded_payment_types =
                                new[]
                                {
                                    new
                                    {
                                        id =
                                            "ticket"
                                    },

                                    new
                                    {
                                        id =
                                            "bank_transfer"
                                    },

                                    new
                                    {
                                        id =
                                            "debit_card"
                                    },

                                    new
                                    {
                                        id =
                                            "prepaid_card"
                                    }
                                },


                            /*
                             * Permitimos que o Mercado Pago
                             * ofereça até 12 parcelas.
                             *
                             * Juros e condições finais são
                             * apresentados pelo próprio
                             * Mercado Pago.
                             */
                            installments =
                                12
                        }
                };


            var client =
                _httpClientFactory
                    .CreateClient();


            using var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.mercadopago.com/checkout/preferences"
                );


            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    ObterAccessToken()
                );


            request.Content =
                new StringContent(
                    JsonSerializer.Serialize(
                        payload
                    ),
                    Encoding.UTF8,
                    "application/json"
                );


            using var response =
                await client.SendAsync(
                    request
                );


            var json =
                await response
                    .Content
                    .ReadAsStringAsync();


            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    "Erro ao criar checkout do cartão no Mercado Pago: "
                    +
                    json
                );
            }


            var retorno =
                JsonSerializer.Deserialize<
                    MercadoPagoPreferenceResponse>(
                        json
                    );


            if (retorno == null ||
                string.IsNullOrWhiteSpace(
                    retorno.InitPoint))
            {
                throw new Exception(
                    "O Mercado Pago não retornou o link do checkout."
                );
            }


            return new CheckoutCartaoResultado
            {
                PreferenceId =
                    retorno.Id ?? "",

                InitPoint =
                    retorno.InitPoint,

                ExternalReference =
                    externalReference
            };
        }


        // =====================================================
        // CRIAR PIX
        // =====================================================

        public async Task<CriacaoPixResultado>
            CriarPixAsync(
                Clinica clinica,
                PlanoProfissionalDefinicao plano,
                string nomePagador,
                string cpf,
                string baseUrl)
        {
            baseUrl =
                NormalizarBaseUrl(
                    baseUrl
                );


            var externalReference =
                CriarExternalReference(
                    clinica.Id,
                    plano.Codigo,
                    "PIX"
                );


            var cpfNumerico =
                SomenteNumeros(
                    cpf
                );


            var nome =
                string.IsNullOrWhiteSpace(
                    nomePagador)
                    ? "Profissional"
                    : nomePagador.Trim();


            var primeiroNome =
                nome
                    .Split(
                        ' ',
                        StringSplitOptions
                            .RemoveEmptyEntries
                    )
                    .FirstOrDefault()
                ?? "Profissional";


            var payload =
                new
                {
                    transaction_amount =
                        plano.ValorPixAVista,


                    description =
                        $"AlinhaVIDA - {plano.Nome} - Anual PIX",


                    payment_method_id =
                        "pix",


                    external_reference =
                        externalReference,


                    notification_url =
                        $"{baseUrl}/webhooks/mercadopago/planos",


                    date_of_expiration =
                        DateTimeOffset
                            .UtcNow
                            .AddHours(24)
                            .ToString(
                                "O",
                                CultureInfo.InvariantCulture
                            ),


                    payer =
                        new
                        {
                            email =
                                clinica.Email,

                            first_name =
                                primeiroNome,

                            identification =
                                new
                                {
                                    type =
                                        "CPF",

                                    number =
                                        cpfNumerico
                                }
                        }
                };


            var client =
                _httpClientFactory
                    .CreateClient();


            using var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.mercadopago.com/v1/payments"
                );


            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    ObterAccessToken()
                );


            /*
             * Obrigatório para criação segura
             * de pagamentos Pix.
             */
            request.Headers.TryAddWithoutValidation(
                "X-Idempotency-Key",
                Guid.NewGuid()
                    .ToString()
            );


            request.Content =
                new StringContent(
                    JsonSerializer.Serialize(
                        payload
                    ),
                    Encoding.UTF8,
                    "application/json"
                );


            using var response =
                await client.SendAsync(
                    request
                );


            var json =
                await response
                    .Content
                    .ReadAsStringAsync();


            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    "Erro ao gerar PIX no Mercado Pago: "
                    +
                    json
                );
            }


            var retorno =
                JsonSerializer.Deserialize<
                    MercadoPagoPaymentResponse>(
                        json
                    );


            if (retorno == null ||
                retorno.Id <= 0)
            {
                throw new Exception(
                    "O Mercado Pago não retornou um pagamento Pix válido."
                );
            }


            return new CriacaoPixResultado
            {
                PaymentId =
                    retorno.Id.ToString(),

                Status =
                    retorno.Status ?? "pending",

                ExternalReference =
                    externalReference,

                QrCode =
                    retorno
                        .PointOfInteraction?
                        .TransactionData?
                        .QrCode,

                QrCodeBase64 =
                    retorno
                        .PointOfInteraction?
                        .TransactionData?
                        .QrCodeBase64,

                TicketUrl =
                    retorno
                        .PointOfInteraction?
                        .TransactionData?
                        .TicketUrl
            };
        }


        // =====================================================
        // CONSULTAR PAGAMENTO
        // =====================================================

        public async Task<PagamentoPlanoConsulta?>
            ConsultarPagamentoPlanoAsync(
                string paymentId)
        {
            var pagamento =
                await ConsultarPagamentoMercadoPagoAsync(
                    paymentId
                );


            if (pagamento == null ||
                string.IsNullOrWhiteSpace(
                    pagamento.ExternalReference))
            {
                return null;
            }


            if (!TentarInterpretarExternalReference(
                    pagamento.ExternalReference,
                    out var referencia))
            {
                return null;
            }


            return new PagamentoPlanoConsulta
            {
                PaymentId =
                    pagamento.Id.ToString(),

                ClinicaId =
                    referencia.ClinicaId,

                CodigoPlano =
                    referencia.CodigoPlano,

                FormaPagamento =
                    referencia.FormaPagamento,

                ExternalReference =
                    pagamento.ExternalReference,

                Status =
                    pagamento.Status ?? "",

                StatusDetail =
                    pagamento.StatusDetail ?? "",

                TransactionAmount =
                    pagamento.TransactionAmount,

                PaymentMethodId =
                    pagamento.PaymentMethodId,

                PaymentTypeId =
                    pagamento.PaymentTypeId,

                QrCode =
                    pagamento
                        .PointOfInteraction?
                        .TransactionData?
                        .QrCode,

                QrCodeBase64 =
                    pagamento
                        .PointOfInteraction?
                        .TransactionData?
                        .QrCodeBase64,

                TicketUrl =
                    pagamento
                        .PointOfInteraction?
                        .TransactionData?
                        .TicketUrl
            };
        }


        // =====================================================
        // PROCESSAR PAGAMENTO
        // =====================================================

        public async Task<
            ProcessamentoPagamentoPlanoResultado>
            ProcessarPagamentoPorIdAsync(
                string paymentId)
        {
            var pagamento =
                await ConsultarPagamentoMercadoPagoAsync(
                    paymentId
                );


            if (pagamento == null ||
                string.IsNullOrWhiteSpace(
                    pagamento.ExternalReference))
            {
                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        false,

                    Mensagem =
                        "Pagamento não encontrado."
                };
            }


            if (!TentarInterpretarExternalReference(
                    pagamento.ExternalReference,
                    out var referencia))
            {
                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        false,

                    Mensagem =
                        "O pagamento não pertence ao novo fluxo de planos."
                };
            }


            var plano =
                PlanoProfissionalCatalogo
                    .PlanosDisponiveis
                    .FirstOrDefault(
                        p =>
                            string.Equals(
                                p.Codigo,
                                referencia.CodigoPlano,
                                StringComparison
                                    .OrdinalIgnoreCase
                            )
                    );


            if (plano == null)
            {
                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        true,

                    ClinicaId =
                        referencia.ClinicaId,

                    Mensagem =
                        "Plano não reconhecido."
                };
            }


            var valorEsperado =
                string.Equals(
                    referencia.FormaPagamento,
                    "PIX",
                    StringComparison.OrdinalIgnoreCase
                )
                    ? plano.ValorPixAVista
                    : plano.ValorAnual;


            /*
             * Segurança:
             *
             * Não liberamos o plano se o valor
             * recebido for diferente do valor
             * calculado pelo próprio servidor.
             */
            if (Math.Abs(
                    pagamento.TransactionAmount -
                    valorEsperado)
                >
                0.01m)
            {
                _logger.LogWarning(
                    "Pagamento {PagamentoId} possui valor divergente. Esperado: {Esperado}. Recebido: {Recebido}.",
                    paymentId,
                    valorEsperado,
                    pagamento.TransactionAmount
                );


                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        true,

                    ClinicaId =
                        referencia.ClinicaId,

                    Status =
                        pagamento.Status ?? "",

                    Mensagem =
                        "Valor do pagamento divergente."
                };
            }


            /*
             * Um pagamento que usa o preço
             * promocional do PIX precisa
             * obrigatoriamente ser PIX.
             */
            if (string.Equals(
                    referencia.FormaPagamento,
                    "PIX",
                    StringComparison.OrdinalIgnoreCase)
                &&
                !string.Equals(
                    pagamento.PaymentMethodId,
                    "pix",
                    StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "Pagamento {PagamentoId} tentou utilizar valor de PIX com método {Metodo}.",
                    paymentId,
                    pagamento.PaymentMethodId
                );


                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        true,

                    ClinicaId =
                        referencia.ClinicaId,

                    Status =
                        pagamento.Status ?? "",

                    Mensagem =
                        "Método de pagamento incompatível."
                };
            }


            var clinica =
                await _context
                    .Clinicas
                    .FirstOrDefaultAsync(
                        c =>
                            c.Id ==
                            referencia.ClinicaId
                    );


            if (clinica == null)
            {
                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        true,

                    ClinicaId =
                        referencia.ClinicaId,

                    Mensagem =
                        "Profissional não encontrado."
                };
            }


            var status =
                pagamento.Status ?? "";


            var jaProcessado =
                string.Equals(
                    clinica.MercadoPagoPlanoPaymentId,
                    paymentId,
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                string.Equals(
                    clinica.MercadoPagoPlanoStatus,
                    "approved",
                    StringComparison.OrdinalIgnoreCase
                );


            // =================================================
            // APROVADO
            // =================================================

            if (string.Equals(
                status,
                "approved",
                StringComparison.OrdinalIgnoreCase))
            {
                clinica.Pago =
                    true;


                clinica.NomePlano =
                    plano.Nome;


                /*
                 * Guardamos o valor efetivamente pago.
                 *
                 * No PIX será o valor com 10%.
                 * No cartão será o anual cheio.
                 */
                clinica.ValorPlano =
                    pagamento.TransactionAmount;


                clinica
                    .MercadoPagoPlanoPaymentId =
                        paymentId;


                clinica
                    .MercadoPagoPlanoStatus =
                        "approved";


                if (!jaProcessado)
                {
                    clinica.DataPagamento =
                        DateTime.Now;


                    if (clinica
                            .DataVencimento
                            .HasValue
                        &&
                        clinica
                            .DataVencimento
                            .Value
                            .Date
                        >=
                        DateTime.Today)
                    {
                        clinica.DataVencimento =
                            clinica
                                .DataVencimento
                                .Value
                                .AddYears(1);
                    }
                    else
                    {
                        clinica.DataVencimento =
                            DateTime.Now
                                .AddYears(1);
                    }
                }


                await _context
                    .SaveChangesAsync();


                if (!jaProcessado)
                {
                    await EnviarEmailPagamentoAprovadoAsync(
                        clinica,
                        plano,
                        referencia.FormaPagamento,
                        pagamento
                    );
                }


                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        true,

                    Aprovado =
                        true,

                    ClinicaId =
                        clinica.Id,

                    Status =
                        status,

                    Mensagem =
                        "Pagamento aprovado."
                };
            }


            // =================================================
            // ESTORNO / CHARGEBACK
            // =================================================

            if (string.Equals(
                    status,
                    "refunded",
                    StringComparison.OrdinalIgnoreCase)
                ||
                string.Equals(
                    status,
                    "charged_back",
                    StringComparison.OrdinalIgnoreCase))
            {
                /*
                 * Só removemos o acesso caso
                 * este ainda seja o pagamento
                 * atualmente associado ao plano.
                 */
                if (string.Equals(
                    clinica.MercadoPagoPlanoPaymentId,
                    paymentId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    clinica.Pago =
                        false;


                    clinica
                        .MercadoPagoPlanoStatus =
                            status;
                }


                await _context
                    .SaveChangesAsync();


                return new ProcessamentoPagamentoPlanoResultado
                {
                    Encontrado =
                        true,

                    ClinicaId =
                        clinica.Id,

                    Status =
                        status,

                    Mensagem =
                        "Pagamento estornado."
                };
            }


            // =================================================
            // OUTROS STATUS
            // =================================================

            if (string.Equals(
                    clinica.MercadoPagoPlanoPaymentId,
                    paymentId,
                    StringComparison.OrdinalIgnoreCase)
                ||
                string.IsNullOrWhiteSpace(
                    clinica.MercadoPagoPlanoPaymentId))
            {
                clinica.MercadoPagoPlanoStatus =
                    status;


                await _context
                    .SaveChangesAsync();
            }


            return new ProcessamentoPagamentoPlanoResultado
            {
                Encontrado =
                    true,

                ClinicaId =
                    clinica.Id,

                Aprovado =
                    false,

                Pendente =
                    string.Equals(
                        status,
                        "pending",
                        StringComparison.OrdinalIgnoreCase
                    )
                    ||
                    string.Equals(
                        status,
                        "in_process",
                        StringComparison.OrdinalIgnoreCase
                    ),

                Status =
                    status,

                Mensagem =
                    "Pagamento ainda não aprovado."
            };
        }


        // =====================================================
        // CONSULTA MERCADO PAGO
        // =====================================================

        private async Task<MercadoPagoPaymentResponse?>
            ConsultarPagamentoMercadoPagoAsync(
                string paymentId)
        {
            if (string.IsNullOrWhiteSpace(
                paymentId))
            {
                return null;
            }


            var client =
                _httpClientFactory
                    .CreateClient();


            using var request =
                new HttpRequestMessage(
                    HttpMethod.Get,
                    "https://api.mercadopago.com/v1/payments/"
                    +
                    Uri.EscapeDataString(
                        paymentId
                    )
                );


            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    ObterAccessToken()
                );


            using var response =
                await client.SendAsync(
                    request
                );


            if (!response.IsSuccessStatusCode)
            {
                return null;
            }


            var json =
                await response
                    .Content
                    .ReadAsStringAsync();


            return JsonSerializer
                .Deserialize<
                    MercadoPagoPaymentResponse>(
                        json
                    );
        }


        // =====================================================
        // EMAIL
        // =====================================================

        private async Task
            EnviarEmailPagamentoAprovadoAsync(
                Clinica clinica,
                PlanoProfissionalDefinicao plano,
                string formaPagamento,
                MercadoPagoPaymentResponse pagamento)
        {
            try
            {
                var emailDestino =
                    _config[
                        "Email:NotificacaoPagamentos"
                    ];


                if (string.IsNullOrWhiteSpace(
                    emailDestino))
                {
                    emailDestino =
                        _config[
                            "Email:Usuario"
                        ];
                }


                if (string.IsNullOrWhiteSpace(
                    emailDestino))
                {
                    return;
                }


                var cultura =
                    new CultureInfo(
                        "pt-BR"
                    );


                var valor =
                    pagamento
                        .TransactionAmount
                        .ToString(
                            "C",
                            cultura
                        );


                var vencimento =
                    clinica.DataVencimento?
                        .ToString(
                            "dd/MM/yyyy"
                        )
                    ??
                    "Não informado";


                var mensagem =
$@"NOVO PAGAMENTO CONFIRMADO - ALINHAVIDA

Profissional:
{clinica.Nome}

E-mail:
{clinica.Email}

Plano:
{plano.Nome}

Forma de pagamento:
{formaPagamento}

Valor pago:
{valor}

Data:
{DateTime.Now:dd/MM/yyyy HH:mm}

Acesso válido até:
{vencimento}

ID Mercado Pago:
{pagamento.Id}

ID da clínica:
{clinica.Id}

O plano foi ativado automaticamente.

AlinhaVIDA
www.alinhavida.com.br";


                await _emailService
                    .EnviarEmail(
                        emailDestino,
                        $"Pagamento confirmado - {plano.Nome}",
                        mensagem
                    );
            }
            catch (Exception ex)
            {
                /*
                 * Falha de e-mail nunca deve
                 * impedir a ativação do plano.
                 */
                _logger.LogError(
                    ex,
                    "Pagamento aprovado da clínica {ClinicaId}, mas o e-mail de notificação falhou.",
                    clinica.Id
                );
            }
        }


        // =====================================================
        // EXTERNAL REFERENCE
        // =====================================================

        private static string CriarExternalReference(
            int clinicaId,
            string codigoPlano,
            string formaPagamento)
        {
            return
                $"{PREFIXO_REFERENCIA}" +
                $"{clinicaId}-" +
                $"{codigoPlano}-" +
                $"{formaPagamento}-" +
                $"{Guid.NewGuid():N}";
        }


        private static bool
            TentarInterpretarExternalReference(
                string externalReference,
                out ReferenciaPagamentoPlano referencia)
        {
            referencia =
                new ReferenciaPagamentoPlano();


            if (string.IsNullOrWhiteSpace(
                    externalReference)
                ||
                !externalReference.StartsWith(
                    PREFIXO_REFERENCIA,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }


            var restante =
                externalReference.Substring(
                    PREFIXO_REFERENCIA.Length
                );


            var partes =
                restante.Split(
                    '-',
                    StringSplitOptions.RemoveEmptyEntries
                );


            if (partes.Length < 4)
            {
                return false;
            }


            if (!int.TryParse(
                partes[0],
                out int clinicaId))
            {
                return false;
            }


            referencia =
                new ReferenciaPagamentoPlano
                {
                    ClinicaId =
                        clinicaId,

                    CodigoPlano =
                        partes[1]
                            .Trim()
                            .ToUpperInvariant(),

                    FormaPagamento =
                        partes[2]
                            .Trim()
                            .ToUpperInvariant()
                };


            return true;
        }


        // =====================================================
        // HELPERS
        // =====================================================

        private string ObterAccessToken()
        {
            var accessToken =
                _config[
                    "MercadoPago:AccessToken"
                ];


            if (string.IsNullOrWhiteSpace(
                accessToken))
            {
                throw new Exception(
                    "MercadoPago:AccessToken não configurado."
                );
            }


            return accessToken;
        }


        private static string NormalizarBaseUrl(
            string baseUrl)
        {
            return (
                baseUrl
                ??
                ""
            )
            .Trim()
            .TrimEnd('/');
        }


        private static string SomenteNumeros(
            string? valor)
        {
            return new string(
                (
                    valor
                    ??
                    ""
                )
                .Where(
                    char.IsDigit
                )
                .ToArray()
            );
        }


        // =====================================================
        // DTOs
        // =====================================================

        private class MercadoPagoPreferenceResponse
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }


            [JsonPropertyName("init_point")]
            public string? InitPoint { get; set; }


            [JsonPropertyName("sandbox_init_point")]
            public string? SandboxInitPoint { get; set; }
        }


        private class MercadoPagoPaymentResponse
        {
            [JsonPropertyName("id")]
            public long Id { get; set; }


            [JsonPropertyName("status")]
            public string? Status { get; set; }


            [JsonPropertyName("status_detail")]
            public string? StatusDetail { get; set; }


            [JsonPropertyName("external_reference")]
            public string? ExternalReference { get; set; }


            [JsonPropertyName("transaction_amount")]
            [JsonNumberHandling(
                JsonNumberHandling.AllowReadingFromString)]
            public decimal TransactionAmount { get; set; }


            [JsonPropertyName("payment_method_id")]
            public string? PaymentMethodId { get; set; }


            [JsonPropertyName("payment_type_id")]
            public string? PaymentTypeId { get; set; }


            [JsonPropertyName("date_approved")]
            public string? DateApproved { get; set; }


            [JsonPropertyName("point_of_interaction")]
            public PointOfInteractionResponse?
                PointOfInteraction
            { get; set; }
        }


        private class PointOfInteractionResponse
        {
            [JsonPropertyName("transaction_data")]
            public PixTransactionDataResponse?
                TransactionData
            { get; set; }
        }


        private class PixTransactionDataResponse
        {
            [JsonPropertyName("qr_code")]
            public string? QrCode { get; set; }


            [JsonPropertyName("qr_code_base64")]
            public string? QrCodeBase64 { get; set; }


            [JsonPropertyName("ticket_url")]
            public string? TicketUrl { get; set; }
        }
    }


    // =========================================================
    // MODELOS DE RETORNO
    // =========================================================

    public class CheckoutCartaoResultado
    {
        public string PreferenceId { get; set; } =
            "";


        public string InitPoint { get; set; } =
            "";


        public string ExternalReference { get; set; } =
            "";
    }


    public class CriacaoPixResultado
    {
        public string PaymentId { get; set; } =
            "";


        public string Status { get; set; } =
            "";


        public string ExternalReference { get; set; } =
            "";


        public string? QrCode { get; set; }


        public string? QrCodeBase64 { get; set; }


        public string? TicketUrl { get; set; }
    }


    public class PagamentoPlanoConsulta
    {
        public string PaymentId { get; set; } =
            "";


        public int ClinicaId { get; set; }


        public string CodigoPlano { get; set; } =
            "";


        public string FormaPagamento { get; set; } =
            "";


        public string ExternalReference { get; set; } =
            "";


        public string Status { get; set; } =
            "";


        public string StatusDetail { get; set; } =
            "";


        public decimal TransactionAmount { get; set; }


        public string? PaymentMethodId { get; set; }


        public string? PaymentTypeId { get; set; }


        public string? QrCode { get; set; }


        public string? QrCodeBase64 { get; set; }


        public string? TicketUrl { get; set; }
    }


    public class ProcessamentoPagamentoPlanoResultado
    {
        public bool Encontrado { get; set; }


        public bool Aprovado { get; set; }


        public bool Pendente { get; set; }


        public int? ClinicaId { get; set; }


        public string Status { get; set; } =
            "";


        public string Mensagem { get; set; } =
            "";
    }


    public class ReferenciaPagamentoPlano
    {
        public int ClinicaId { get; set; }


        public string CodigoPlano { get; set; } =
            "";


        public string FormaPagamento { get; set; } =
            "";
    }
}