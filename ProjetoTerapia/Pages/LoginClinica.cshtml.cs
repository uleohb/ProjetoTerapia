using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using System.Security.Claims;
using System.Security.Cryptography;

namespace ProjetoTerapia.Pages
{
    [EnableRateLimiting("admin-login")]
    public class LoginClinicaModel : PageModel
    {
        private readonly AppDbContext _context;

        private readonly ILogger<LoginClinicaModel>
            _logger;


        // =====================================================
        // GOOGLE
        // =====================================================

        private const string GoogleEmailPendente =
            "ClinicaGoogleEmailPendente";


        private const string GoogleNomePendente =
            "ClinicaGoogleNomePendente";


        // =====================================================
        // CAMPOS
        // =====================================================

        [BindProperty]
        public string Email { get; set; } =
            "";


        [BindProperty]
        public string Senha { get; set; } =
            "";


        public string Erro { get; set; } =
            "";


        public bool ProcessandoGoogle { get; private set; }


        // =====================================================
        // CONSTRUTOR
        // =====================================================

        public LoginClinicaModel(
            AppDbContext context,
            ILogger<LoginClinicaModel> logger)
        {
            _context =
                context;


            _logger =
                logger;
        }


        // =====================================================
        // GET
        // =====================================================

        public void OnGet()
        {
            ProcessandoGoogle =
                false;


            if (
                TempData["ErroLoginClinica"]
                is string erro)
            {
                Erro =
                    erro;
            }
        }


        // =====================================================
        // LOGIN MANUAL
        // =====================================================

        public async Task<IActionResult>
            OnPostAsync()
        {
            ProcessandoGoogle =
                false;


            var emailNormalizado =
                NormalizarEmail(
                    Email
                );


            // =================================================
            // EMAIL
            // =================================================

            if (string.IsNullOrWhiteSpace(
                emailNormalizado))
            {
                Erro =
                    "Informe seu email.";


                return Page();
            }


            // =================================================
            // SENHA
            // =================================================

            if (string.IsNullOrWhiteSpace(
                Senha))
            {
                Erro =
                    "Informe sua senha.";


                return Page();
            }


            try
            {
                // =============================================
                // LOCALIZAR CONTA
                // =============================================

                var clinica =
                    await BuscarClinicaPorEmailAsync(
                        emailNormalizado,
                        HttpContext
                            .RequestAborted
                    );


                if (clinica == null)
                {
                    Erro =
                        "Email ou senha inválidos.";


                    return Page();
                }


                // =============================================
                // CONTA EXCLUSIVAMENTE GOOGLE
                // =============================================

                if (string.IsNullOrWhiteSpace(
                    clinica.SenhaHash))
                {
                    Erro =
                        "Essa conta utiliza acesso pelo Google. "
                        +
                        "Use o botão \"Continuar com Google\".";


                    return Page();
                }


                // =============================================
                // VALIDAR SENHA
                // =============================================

                if (!ValidarSenha(
                    clinica,
                    Senha))
                {
                    Erro =
                        "Email ou senha inválidos.";


                    return Page();
                }


                // =============================================
                // CRIAR SESSÃO
                // =============================================

                LogarClinica(
                    clinica
                );


                // =============================================
                // REDIRECIONAR
                // =============================================

                return RedirecionarAposLogin(
                    clinica
                );
            }
            catch (OperationCanceledException)
            {
                Erro =
                    "A solicitação demorou mais que o esperado. "
                    +
                    "Tente novamente.";


                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro durante o login manual do profissional."
                );


                Erro =
                    "Não foi possível entrar agora. "
                    +
                    "Tente novamente em alguns instantes.";


                return Page();
            }
        }


        // =====================================================
        // LOGIN GOOGLE
        // =====================================================

        public async Task<IActionResult>
            OnGetLoginGoogleAsync()
        {
            /*
             * Limpa eventual autenticação externa anterior.
             */
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            LimparLoginGooglePendente();


            var properties =
                new AuthenticationProperties
                {
                    RedirectUri =
                        Url.Page(
                            "/LoginClinica",
                            pageHandler:
                                "GoogleResponse"
                        )
                };


            return Challenge(
                properties,
                GoogleDefaults
                    .AuthenticationScheme
            );
        }


        // =====================================================
        // RETORNO DO GOOGLE
        // =====================================================

        public async Task<IActionResult>
            OnGetGoogleResponseAsync()
        {
            var result =
                await HttpContext
                    .AuthenticateAsync(
                        CookieAuthenticationDefaults
                            .AuthenticationScheme
                    );


            if (!result.Succeeded ||
                result.Principal == null)
            {
                TempData["ErroLoginClinica"] =
                    "Não foi possível concluir o acesso pelo Google.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            // =================================================
            // EMAIL
            // =================================================

            var email =
                result.Principal
                    .FindFirst(
                        ClaimTypes.Email
                    )
                    ?.Value;


            // =================================================
            // NOME
            // =================================================

            var nome =
                result.Principal
                    .FindFirst(
                        ClaimTypes.Name
                    )
                    ?.Value
                ??
                "";


            var emailNormalizado =
                NormalizarEmail(
                    email
                );


            if (string.IsNullOrWhiteSpace(
                emailNormalizado))
            {
                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults
                        .AuthenticationScheme
                );


                TempData["ErroLoginClinica"] =
                    "Sua conta Google não forneceu um email válido.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            // =================================================
            // SALVA TEMPORARIAMENTE NA SESSÃO
            // =================================================

            HttpContext
                .Session
                .SetString(
                    GoogleEmailPendente,
                    emailNormalizado
                );


            HttpContext
                .Session
                .SetString(
                    GoogleNomePendente,
                    nome
                );


            /*
             * Não precisamos manter o cookie externo
             * depois de recuperar os dados.
             */
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            /*
             * Primeiro renderizamos a tela de processamento.
             * Depois o formulário interno chama o banco.
             */
            return RedirectToPage(
                "/LoginClinica",
                "ProcessandoGoogle"
            );
        }


        // =====================================================
        // TELA DE PROCESSAMENTO DO GOOGLE
        // =====================================================

        public IActionResult
            OnGetProcessandoGoogle()
        {
            var email =
                HttpContext
                    .Session
                    .GetString(
                        GoogleEmailPendente
                    );


            if (string.IsNullOrWhiteSpace(
                email))
            {
                TempData["ErroLoginClinica"] =
                    "A autenticação pelo Google expirou. "
                    +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            ProcessandoGoogle =
                true;


            return Page();
        }


        // =====================================================
        // FINALIZAR LOGIN GOOGLE
        // =====================================================

        public async Task<IActionResult>
            OnPostFinalizarGoogleAsync()
        {
            var email =
                HttpContext
                    .Session
                    .GetString(
                        GoogleEmailPendente
                    );


            var nome =
                HttpContext
                    .Session
                    .GetString(
                        GoogleNomePendente
                    )
                ??
                "";


            if (string.IsNullOrWhiteSpace(
                email))
            {
                LimparLoginGooglePendente();


                TempData["ErroLoginClinica"] =
                    "A autenticação pelo Google expirou. "
                    +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }


            var emailNormalizado =
                NormalizarEmail(
                    email
                );


            try
            {
                // =============================================
                // LOCALIZAR CONTA
                // =============================================

                var clinica =
                    await BuscarClinicaPorEmailAsync(
                        emailNormalizado,
                        HttpContext
                            .RequestAborted
                    );


                // =============================================
                // PRIMEIRO ACESSO GOOGLE
                // =============================================

                if (clinica == null)
                {
                    var nomeClinica =
                        string.IsNullOrWhiteSpace(
                            nome
                        )

                            ? emailNormalizado
                                .Split('@')[0]

                            : nome.Trim();


                    clinica =
                        new Clinica
                        {
                            Nome =
                                nomeClinica,

                            Email =
                                emailNormalizado,

                            /*
                             * Conta criada pelo Google
                             * não precisa de senha local.
                             */
                            SenhaHash =
                                "",

                            Pago =
                                false,

                            /*
                             * A aprovação manual antiga
                             * não bloqueia o novo fluxo.
                             */
                            Aprovado =
                                true,

                            PerfilCompleto =
                                false,

                            ClinicaAlteracaoPendente =
                                false,

                            ExibirPublicamente =
                                true
                        };


                    _context
                        .Clinicas
                        .Add(
                            clinica
                        );


                    await _context
                        .SaveChangesAsync(
                            HttpContext
                                .RequestAborted
                        );
                }


                // =============================================
                // SESSÃO
                // =============================================

                LogarClinica(
                    clinica
                );


                // =============================================
                // REDIRECIONAMENTO
                // =============================================

                return RedirecionarAposLogin(
                    clinica
                );
            }
            catch (OperationCanceledException)
            {
                LimparLoginGooglePendente();


                TempData["ErroLoginClinica"] =
                    "O acesso demorou mais que o esperado. "
                    +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao finalizar login Google do profissional."
                );


                LimparLoginGooglePendente();


                TempData["ErroLoginClinica"] =
                    "Não foi possível concluir seu acesso pelo Google. "
                    +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }
        }


        // =====================================================
        // REDIRECIONAMENTO APÓS LOGIN
        // =====================================================

        private IActionResult
            RedirecionarAposLogin(
                Clinica clinica)
        {
            /*
             * O plano é considerado vencido apenas quando
             * existe uma data de vencimento anterior a hoje.
             */
            var planoVencido =
                clinica
                    .DataVencimento
                    .HasValue

                &&
                clinica
                    .DataVencimento
                    .Value
                    .Date

                <
                DateTime.Today;


            // =================================================
            // SEM PLANO
            // =================================================

            if (!clinica.Pago)
            {
                /*
                 * IMPORTANTE:
                 *
                 * Não usamos mais:
                 *
                 * RedirectToPage("/EscolherPlano")
                 *
                 * A rota oficial é:
                 *
                 * /profissional/planos
                 */
                return Redirect(
                    "/profissional/planos"
                );
            }


            // =================================================
            // PLANO VENCIDO
            // =================================================

            if (planoVencido)
            {
                return Redirect(
                    "/profissional/planos"
                );
            }


            // =================================================
            // PLANO ATIVO
            // =================================================

            /*
             * Perfil incompleto NÃO bloqueia o painel.
             *
             * O profissional entra no painel e recebe
             * o aviso para completar o perfil.
             */
            return Redirect(
                "/profissional/painel"
            );
        }


        // =====================================================
        // LOGOUT
        // =====================================================

        public async Task<IActionResult>
            OnGetLogoutAsync()
        {
            HttpContext
                .Session
                .Clear();


            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            return RedirectToPage(
                "/LoginClinica"
            );
        }


        // =====================================================
        // BUSCAR CLÍNICA PELO EMAIL
        // =====================================================

        private async Task<Clinica?>
            BuscarClinicaPorEmailAsync(
                string email,
                CancellationToken cancellationToken)
        {
            var emailNormalizado =
                NormalizarEmail(
                    email
                );


            /*
             * PRIMEIRA CONSULTA:
             *
             * usa igualdade direta.
             *
             * Contas novas já salvam o email normalizado,
             * então esta consulta é a mais rápida no fluxo
             * normal.
             */
            var clinica =
                await AplicarPrioridadeConta(
                    _context
                        .Clinicas
                        .AsNoTracking()
                        .Where(
                            c =>
                                c.Email ==
                                emailNormalizado
                        )
                )
                .FirstOrDefaultAsync(
                    cancellationToken
                );


            if (clinica != null)
            {
                return clinica;
            }


            /*
             * FALLBACK PARA CONTAS ANTIGAS:
             *
             * Caso exista algum email legado com espaços
             * ou letras maiúsculas, fazemos uma segunda
             * consulta compatível.
             *
             * Essa consulta só acontece quando a primeira
             * não encontrou nada.
             */
            clinica =
                await AplicarPrioridadeConta(
                    _context
                        .Clinicas
                        .AsNoTracking()
                        .Where(
                            c =>
                                c.Email != null
                                &&
                                c.Email
                                    .Trim()
                                    .ToLower()
                                ==
                                emailNormalizado
                        )
                )
                .FirstOrDefaultAsync(
                    cancellationToken
                );


            return clinica;
        }


        // =====================================================
        // PRIORIZAÇÃO DE CONTA
        // =====================================================

        private static IOrderedQueryable<Clinica>
            AplicarPrioridadeConta(
                IQueryable<Clinica> query)
        {
            /*
             * Mantemos a compatibilidade caso existam
             * registros antigos duplicados para o mesmo email.
             *
             * Primeiro preferimos:
             *
             * - perfil completo;
             * - conta já marcada como aprovada;
             * - plano pago;
             * - registro mais recente.
             */
            return query
                .OrderByDescending(
                    c =>
                        c.PerfilCompleto
                )
                .ThenByDescending(
                    c =>
                        c.Aprovado
                )
                .ThenByDescending(
                    c =>
                        c.Pago
                )
                .ThenByDescending(
                    c =>
                        c.Id
                );
        }


        // =====================================================
        // VALIDAR SENHA
        // =====================================================

        private static bool ValidarSenha(
            Clinica clinica,
            string senha)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(
                    clinica.SenhaHash))
                {
                    return false;
                }


                /*
                 * Formato atual:
                 *
                 * saltBase64.hashBase64
                 */
                var partes =
                    clinica
                        .SenhaHash
                        .Split('.');


                if (partes.Length != 2)
                {
                    return false;
                }


                var salt =
                    Convert.FromBase64String(
                        partes[0]
                    );


                var hashEsperado =
                    Convert.FromBase64String(
                        partes[1]
                    );


                var hashCalculado =
                    KeyDerivation.Pbkdf2(
                        password:
                            senha,

                        salt:
                            salt,

                        prf:
                            KeyDerivationPrf
                                .HMACSHA256,

                        iterationCount:
                            100000,

                        numBytesRequested:
                            hashEsperado.Length
                    );


                /*
                 * FixedTimeEquals evita comparação
                 * de hash dependente do tempo.
                 */
                return CryptographicOperations
                    .FixedTimeEquals(
                        hashCalculado,
                        hashEsperado
                    );
            }
            catch
            {
                return false;
            }
        }


        // =====================================================
        // CRIAR SESSÃO
        // =====================================================

        private void LogarClinica(
            Clinica clinica)
        {
            /*
             * Limpa sessões antigas para evitar mistura
             * entre paciente, profissional e autenticação
             * Google pendente.
             */
            HttpContext
                .Session
                .Clear();


            HttpContext
                .Session
                .SetString(
                    "ClinicaLogada",
                    clinica.Id.ToString()
                );
        }


        // =====================================================
        // LIMPAR GOOGLE PENDENTE
        // =====================================================

        private void LimparLoginGooglePendente()
        {
            HttpContext
                .Session
                .Remove(
                    GoogleEmailPendente
                );


            HttpContext
                .Session
                .Remove(
                    GoogleNomePendente
                );
        }


        // =====================================================
        // NORMALIZAR EMAIL
        // =====================================================

        private static string NormalizarEmail(
            string? email)
        {
            return (
                email
                ??
                ""
            )
            .Trim()
            .ToLowerInvariant();
        }
    }
}