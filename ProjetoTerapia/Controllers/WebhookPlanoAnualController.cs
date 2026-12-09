using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProjetoTerapia.Services;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ProjetoTerapia.Controllers
{
    [ApiController]
    [Route("webhooks/mercadopago/planos")]
    public class WebhookPlanoAnualController : ControllerBase
    {
        // =====================================================
        // DEPENDÊNCIAS
        // =====================================================

        private readonly PagamentoPlanoAnualService
            _pagamentoService;

        private readonly IConfiguration
            _config;

        private readonly ILogger<WebhookPlanoAnualController>
            _logger;

        private readonly IWebHostEnvironment
            _environment;


        // =====================================================
        // CONSTRUTOR
        // =====================================================

        public WebhookPlanoAnualController(
            PagamentoPlanoAnualService pagamentoService,
            IConfiguration config,
            ILogger<WebhookPlanoAnualController> logger,
            IWebHostEnvironment environment)
        {
            _pagamentoService =
                pagamentoService;

            _config =
                config;

            _logger =
                logger;

            _environment =
                environment;
        }


        // =====================================================
        // WEBHOOK
        // =====================================================

        [HttpPost]
        public async Task<IActionResult> Receber()
        {
            try
            {
                // =================================================
                // BODY
                // =================================================

                var body =
                    await LerBodyAsync();


                // =================================================
                // TIPO
                // =================================================

                var tipo =
                    ObterTipoNotificacao(
                        body
                    );


                // =================================================
                // ID DO RECURSO
                // =================================================

                var recursoId =
                    ObterRecursoId(
                        body
                    );


                _logger.LogInformation(
                    "Webhook dos planos recebido. Tipo: {Tipo}. Recurso: {RecursoId}.",
                    tipo,
                    recursoId
                );


                // =================================================
                // ASSINATURA DO MERCADO PAGO
                // =================================================

                /*
                 * Em produção exigimos a assinatura.
                 *
                 * Em desenvolvimento permitimos ausência
                 * apenas quando o WebhookSecret ainda
                 * não estiver configurado.
                 *
                 * Mesmo após validar o webhook,
                 * nunca confiamos somente nos dados dele:
                 * o serviço consulta o pagamento
                 * diretamente na API do Mercado Pago.
                 */
                if (!ValidarAssinaturaWebhook())
                {
                    _logger.LogWarning(
                        "Webhook dos novos planos rejeitado por assinatura inválida."
                    );

                    return Unauthorized();
                }


                // =================================================
                // SEM ID
                // =================================================

                if (string.IsNullOrWhiteSpace(
                    recursoId))
                {
                    /*
                     * Não existe recurso para processar.
                     *
                     * Respondemos 200 para evitar
                     * novas tentativas desnecessárias.
                     */
                    return Ok();
                }


                // =================================================
                // PAGAMENTO
                // =================================================

                /*
                 * O novo fluxo utiliza:
                 *
                 * - Checkout Pro para cartão;
                 * - /v1/payments para PIX.
                 *
                 * Nos dois casos o recurso final
                 * que precisamos processar é payment.
                 */
                if (
                    string.Equals(
                        tipo,
                        "payment",
                        StringComparison.OrdinalIgnoreCase
                    )
                    ||
                    string.IsNullOrWhiteSpace(
                        tipo
                    )
                )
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


                    return Ok();
                }


                /*
                 * Outros tipos não fazem parte
                 * do novo fluxo anual.
                 *
                 * Eles podem continuar sendo
                 * tratados pelo WebhookController antigo.
                 */
                _logger.LogInformation(
                    "Evento Mercado Pago ignorado pelo fluxo anual. Tipo: {Tipo}.",
                    tipo
                );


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
        // TIPO DE NOTIFICAÇÃO
        // =====================================================

        private string? ObterTipoNotificacao(
            string body)
        {
            // =================================================
            // QUERY STRING
            // =================================================

            var queryTipo =
                Request.Query["type"]
                    .FirstOrDefault()
                ??
                Request.Query["topic"]
                    .FirstOrDefault();


            if (!string.IsNullOrWhiteSpace(
                queryTipo))
            {
                return queryTipo
                    .Trim();
            }


            // =================================================
            // BODY
            // =================================================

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


                if (
                    root.TryGetProperty(
                        "type",
                        out var type
                    )
                )
                {
                    var valor =
                        type.GetString();


                    if (!string.IsNullOrWhiteSpace(
                        valor))
                    {
                        return valor;
                    }
                }


                if (
                    root.TryGetProperty(
                        "topic",
                        out var topic
                    )
                )
                {
                    var valor =
                        topic.GetString();


                    if (!string.IsNullOrWhiteSpace(
                        valor))
                    {
                        return valor;
                    }
                }


                /*
                 * Exemplos:
                 *
                 * payment.created
                 * payment.updated
                 */
                if (
                    root.TryGetProperty(
                        "action",
                        out var action
                    )
                )
                {
                    var actionText =
                        action.GetString();


                    if (
                        !string.IsNullOrWhiteSpace(
                            actionText
                        )
                        &&
                        actionText.StartsWith(
                            "payment.",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
                        return "payment";
                    }
                }
            }
            catch (JsonException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Body do webhook não pôde ser interpretado como JSON."
                );
            }


            return null;
        }


        // =====================================================
        // ID DO PAGAMENTO
        // =====================================================

        private string? ObterRecursoId(
            string body)
        {
            // =================================================
            // QUERY STRING
            // =================================================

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
                return queryId
                    .Trim();
            }


            // =================================================
            // BODY
            // =================================================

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


                /*
                 * Formato Webhook atual:
                 *
                 * "data": {
                 *      "id": "123456789"
                 * }
                 */
                if (
                    root.TryGetProperty(
                        "data",
                        out var data
                    )
                    &&
                    data.TryGetProperty(
                        "id",
                        out var dataId
                    )
                )
                {
                    return dataId
                        .ToString();
                }


                /*
                 * Compatibilidade com notificações
                 * que enviem o ID diretamente.
                 */
                if (
                    root.TryGetProperty(
                        "id",
                        out var id
                    )
                )
                {
                    return id
                        .ToString();
                }
            }
            catch (JsonException ex)
            {
                _logger.LogDebug(
                    ex,
                    "Não foi possível extrair o ID do body do webhook."
                );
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


            // =================================================
            // SECRET NÃO CONFIGURADO
            // =================================================

            if (string.IsNullOrWhiteSpace(
                secret))
            {
                /*
                 * Durante desenvolvimento podemos
                 * testar o restante da integração.
                 *
                 * Em produção isso é considerado
                 * configuração inválida.
                 */
                if (_environment.IsDevelopment())
                {
                    _logger.LogWarning(
                        "MercadoPago:WebhookSecret não está configurado. Validação ignorada somente porque o ambiente é Development."
                    );


                    return true;
                }


                _logger.LogError(
                    "MercadoPago:WebhookSecret não está configurado em produção."
                );


                return false;
            }


            // =================================================
            // HEADERS
            // =================================================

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


            /*
             * Com Webhooks configurados corretamente,
             * o Mercado Pago envia x-signature.
             */
            if (string.IsNullOrWhiteSpace(
                xSignature))
            {
                return false;
            }


            // =================================================
            // EXTRAIR TS E V1
            // =================================================

            string? timestamp =
                null;


            string? assinaturaRecebida =
                null;


            foreach (
                var parte
                in xSignature.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries
                )
            )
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


                if (
                    string.Equals(
                        chave,
                        "ts",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    timestamp =
                        valor;
                }


                if (
                    string.Equals(
                        chave,
                        "v1",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    assinaturaRecebida =
                        valor;
                }
            }


            if (
                string.IsNullOrWhiteSpace(
                    timestamp
                )
                ||
                string.IsNullOrWhiteSpace(
                    assinaturaRecebida
                )
            )
            {
                return false;
            }


            // =================================================
            // DATA.ID
            // =================================================

            /*
             * Para montar o manifesto da assinatura,
             * utilizamos o data.id recebido na URL.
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


            // =================================================
            // MANIFEST
            // =================================================

            var manifest =
                new StringBuilder();


            /*
             * Conforme a documentação do Mercado Pago,
             * valores ausentes são simplesmente
             * omitidos do manifesto.
             */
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


            // =================================================
            // HMAC SHA-256
            // =================================================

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


            // =================================================
            // COMPARAÇÃO EM TEMPO CONSTANTE
            // =================================================

            if (
                assinaturaCalculada.Length
                !=
                assinaturaNormalizada.Length
            )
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