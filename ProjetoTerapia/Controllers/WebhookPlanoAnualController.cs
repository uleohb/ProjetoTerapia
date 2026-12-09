using Microsoft.AspNetCore.Mvc;
using ProjetoTerapia.Services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ProjetoTerapia.Controllers
{
    [ApiController]
    [Route("webhooks/mercadopago/planos")]
    public class WebhookPlanoAnualController : ControllerBase
    {
        private readonly PagamentoPlanoAnualService
            _pagamentoService;

        private readonly IConfiguration
            _config;

        private readonly ILogger<WebhookPlanoAnualController>
            _logger;


        public WebhookPlanoAnualController(
            PagamentoPlanoAnualService pagamentoService,
            IConfiguration config,
            ILogger<WebhookPlanoAnualController> logger)
        {
            _pagamentoService =
                pagamentoService;

            _config =
                config;

            _logger =
                logger;
        }


        // =====================================================
        // WEBHOOK
        // =====================================================

        [HttpPost]
        public async Task<IActionResult> Receber()
        {
            try
            {
                var body =
                    await LerBodyAsync();


                var tipo =
                    ObterTipoNotificacao(
                        body
                    );


                var recursoId =
                    ObterRecursoId(
                        body
                    );


                _logger.LogInformation(
                    "Webhook novos planos recebido. Tipo: {Tipo}. Recurso: {RecursoId}.",
                    tipo,
                    recursoId
                );


                /*
                 * Algumas notificações PIX/QR Code
                 * podem não trazer x-signature.
                 *
                 * Quando a assinatura existir,
                 * nós a validamos.
                 *
                 * Quando ela não existir, NÃO confiamos
                 * nos dados recebidos pelo webhook:
                 *
                 * o PagamentoPlanoAnualService consulta
                 * novamente o pagamento diretamente
                 * na API oficial do Mercado Pago.
                 */
                if (TemAssinaturaNoHeader())
                {
                    if (!ValidarAssinaturaWebhook())
                    {
                        _logger.LogWarning(
                            "Webhook dos novos planos rejeitado por assinatura inválida."
                        );


                        return Unauthorized();
                    }
                }


                if (string.IsNullOrWhiteSpace(
                    recursoId))
                {
                    /*
                     * Retornamos 200 porque não existe
                     * nada para processar.
                     */
                    return Ok();
                }


                /*
                 * Checkout Pro e PIX usam
                 * pagamentos.
                 */
                if (string.Equals(
                        tipo,
                        "payment",
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    string.IsNullOrWhiteSpace(
                        tipo))
                {
                    var resultado =
                        await _pagamentoService
                            .ProcessarPagamentoPorIdAsync(
                                recursoId
                            );


                    _logger.LogInformation(
                        "Pagamento {PagamentoId} processado. Encontrado: {Encontrado}. Aprovado: {Aprovado}. Status: {Status}.",
                        recursoId,
                        resultado.Encontrado,
                        resultado.Aprovado,
                        resultado.Status
                    );
                }


                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao processar webhook dos novos planos."
                );


                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError
                );
            }
        }


        // =====================================================
        // POSSUI ASSINATURA?
        // =====================================================

        private bool TemAssinaturaNoHeader()
        {
            var xSignature =
                Request
                    .Headers[
                        "x-signature"
                    ]
                    .FirstOrDefault();


            return !string.IsNullOrWhiteSpace(
                xSignature
            );
        }


        // =====================================================
        // BODY
        // =====================================================

        private async Task<string> LerBodyAsync()
        {
            Request.EnableBuffering();


            if (Request.Body.CanSeek)
            {
                Request.Body.Position =
                    0;
            }


            using var reader =
                new StreamReader(
                    Request.Body,
                    Encoding.UTF8,
                    detectEncodingFromByteOrderMarks:
                        false,
                    leaveOpen:
                        true
                );


            var body =
                await reader.ReadToEndAsync();


            if (Request.Body.CanSeek)
            {
                Request.Body.Position =
                    0;
            }


            return body;
        }


        // =====================================================
        // TIPO
        // =====================================================

        private string? ObterTipoNotificacao(
            string body)
        {
            var queryTipo =
                Request.Query["type"]
                    .FirstOrDefault()
                ??
                Request.Query["topic"]
                    .FirstOrDefault();


            if (!string.IsNullOrWhiteSpace(
                queryTipo))
            {
                return queryTipo;
            }


            if (string.IsNullOrWhiteSpace(
                body))
            {
                return null;
            }


            try
            {
                using var json =
                    JsonDocument.Parse(
                        body
                    );


                var root =
                    json.RootElement;


                if (root.TryGetProperty(
                    "type",
                    out var type))
                {
                    return type.GetString();
                }


                if (root.TryGetProperty(
                    "topic",
                    out var topic))
                {
                    return topic.GetString();
                }


                if (root.TryGetProperty(
                    "action",
                    out var action))
                {
                    var actionText =
                        action.GetString();


                    if (!string.IsNullOrWhiteSpace(
                            actionText)
                        &&
                        actionText.StartsWith(
                            "payment.",
                            StringComparison.OrdinalIgnoreCase
                        ))
                    {
                        return "payment";
                    }
                }
            }
            catch
            {
                /*
                 * Se o body não for JSON válido,
                 * tentamos usar os query params.
                 */
            }


            return null;
        }


        // =====================================================
        // ID DO RECURSO
        // =====================================================

        private string? ObterRecursoId(
            string body)
        {
            var queryId =
                Request.Query["data.id"]
                    .FirstOrDefault()
                ??
                Request.Query["data_id"]
                    .FirstOrDefault()
                ??
                Request.Query["id"]
                    .FirstOrDefault();


            if (!string.IsNullOrWhiteSpace(
                queryId))
            {
                return queryId;
            }


            if (string.IsNullOrWhiteSpace(
                body))
            {
                return null;
            }


            try
            {
                using var json =
                    JsonDocument.Parse(
                        body
                    );


                var root =
                    json.RootElement;


                if (root.TryGetProperty(
                        "data",
                        out var data)
                    &&
                    data.TryGetProperty(
                        "id",
                        out var dataId))
                {
                    return dataId.ToString();
                }


                if (root.TryGetProperty(
                    "id",
                    out var id))
                {
                    return id.ToString();
                }
            }
            catch
            {
            }


            return null;
        }


        // =====================================================
        // VALIDAR X-SIGNATURE
        // =====================================================

        private bool ValidarAssinaturaWebhook()
        {
            var secret =
                _config[
                    "MercadoPago:WebhookSecret"
                ];


            /*
             * Caso a integração ainda não tenha
             * WebhookSecret configurado,
             * o pagamento continuará sendo validado
             * posteriormente consultando a API.
             */
            if (string.IsNullOrWhiteSpace(
                secret))
            {
                return true;
            }


            var xSignature =
                Request
                    .Headers[
                        "x-signature"
                    ]
                    .FirstOrDefault();


            var xRequestId =
                Request
                    .Headers[
                        "x-request-id"
                    ]
                    .FirstOrDefault();


            if (string.IsNullOrWhiteSpace(
                xSignature))
            {
                return true;
            }


            string? timestamp =
                null;


            string? assinaturaRecebida =
                null;


            foreach (
                var parte
                in xSignature.Split(','))
            {
                var itens =
                    parte.Split(
                        '=',
                        2
                    );


                if (itens.Length != 2)
                {
                    continue;
                }


                var chave =
                    itens[0]
                        .Trim();


                var valor =
                    itens[1]
                        .Trim();


                if (string.Equals(
                    chave,
                    "ts",
                    StringComparison.OrdinalIgnoreCase))
                {
                    timestamp =
                        valor;
                }


                if (string.Equals(
                    chave,
                    "v1",
                    StringComparison.OrdinalIgnoreCase))
                {
                    assinaturaRecebida =
                        valor;
                }
            }


            if (string.IsNullOrWhiteSpace(
                    timestamp)
                ||
                string.IsNullOrWhiteSpace(
                    assinaturaRecebida))
            {
                return false;
            }


            /*
             * O Mercado Pago utiliza data.id
             * no manifesto da assinatura.
             */
            var dataId =
                Request.Query[
                    "data.id"
                ]
                .FirstOrDefault()
                ??
                Request.Query[
                    "data_id"
                ]
                .FirstOrDefault();


            var manifest =
                new StringBuilder();


            if (!string.IsNullOrWhiteSpace(
                dataId))
            {
                manifest.Append(
                    $"id:{dataId};"
                );
            }


            if (!string.IsNullOrWhiteSpace(
                xRequestId))
            {
                manifest.Append(
                    $"request-id:{xRequestId};"
                );
            }


            manifest.Append(
                $"ts:{timestamp};"
            );


            using var hmac =
                new HMACSHA256(
                    Encoding.UTF8
                        .GetBytes(
                            secret
                        )
                );


            var hashBytes =
                hmac.ComputeHash(
                    Encoding.UTF8
                        .GetBytes(
                            manifest.ToString()
                        )
                );


            var assinaturaCalculada =
                Convert
                    .ToHexString(
                        hashBytes
                    )
                    .ToLowerInvariant();


            var assinaturaNormalizada =
                assinaturaRecebida
                    .Trim()
                    .ToLowerInvariant();


            if (assinaturaCalculada.Length !=
                assinaturaNormalizada.Length)
            {
                return false;
            }


            return CryptographicOperations
                .FixedTimeEquals(
                    Encoding.UTF8
                        .GetBytes(
                            assinaturaCalculada
                        ),
                    Encoding.UTF8
                        .GetBytes(
                            assinaturaNormalizada
                        )
                );
        }
    }
}