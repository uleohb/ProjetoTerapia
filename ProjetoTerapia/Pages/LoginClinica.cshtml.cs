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
        public string Email { get; set; } = "";


        [BindProperty]
        public string Senha { get; set; } = "";


        public string Erro { get; set; } = "";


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


            if (TempData["ErroLoginClinica"]
                is string erro)
            {
                Erro =
                    erro;
            }
        }


        // =====================================================
        // LOGIN NORMAL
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


            if (string.IsNullOrWhiteSpace(
                emailNormalizado))
            {
                Erro =
                    "Informe seu email.";


                return Page();
            }


            if (string.IsNullOrWhiteSpace(
                Senha))
            {
                Erro =
                    "Informe sua senha.";


                return Page();
            }


            try
            {
                var clinica =
                    await BuscarClinicaPorEmailAsync(
                        emailNormalizado,
                        HttpContext.RequestAborted
                    );


                if (clinica == null)
                {
                    Erro =
                        "Email ou senha inválidos.";


                    return Page();
                }


                /*
                 * Conta criada pelo Google.
                 */
                if (string.IsNullOrWhiteSpace(
                    clinica.SenhaHash))
                {
                    Erro =
                        "Essa conta utiliza acesso pelo Google. " +
                        "Use o botão \"Continuar com Google\".";


                    return Page();
                }


                if (!ValidarSenha(
                    clinica,
                    Senha))
                {
                    Erro =
                        "Email ou senha inválidos.";


                    return Page();
                }


                LogarClinica(
                    clinica
                );


                return RedirecionarAposLogin(
                    clinica
                );
            }
            catch (OperationCanceledException)
            {
                Erro =
                    "A solicitação demorou mais que o esperado. " +
                    "Tente novamente.";


                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro durante o login normal da clínica."
                );


                Erro =
                    "Não foi possível entrar agora. " +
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
        // RETORNO GOOGLE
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


            var email =
                result.Principal
                    .FindFirst(
                        ClaimTypes.Email
                    )
                    ?.Value;


            var nome =
                result.Principal
                    .FindFirst(
                        ClaimTypes.Name
                    )
                    ?.Value
                ?? "";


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


            HttpContext.Session.SetString(
                GoogleEmailPendente,
                emailNormalizado
            );


            HttpContext.Session.SetString(
                GoogleNomePendente,
                nome
            );


            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            return RedirectToPage(
                "/LoginClinica",
                "ProcessandoGoogle"
            );
        }


        // =====================================================
        // TELA DE PROCESSAMENTO GOOGLE
        // =====================================================

        public IActionResult
            OnGetProcessandoGoogle()
        {
            var email =
                HttpContext.Session.GetString(
                    GoogleEmailPendente
                );


            if (string.IsNullOrWhiteSpace(
                email))
            {
                TempData["ErroLoginClinica"] =
                    "A autenticação pelo Google expirou. " +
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
                HttpContext.Session.GetString(
                    GoogleEmailPendente
                );


            var nome =
                HttpContext.Session.GetString(
                    GoogleNomePendente
                )
                ?? "";


            if (string.IsNullOrWhiteSpace(
                email))
            {
                LimparLoginGooglePendente();


                TempData["ErroLoginClinica"] =
                    "A autenticação pelo Google expirou. " +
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
                var clinica =
                    await BuscarClinicaPorEmailAsync(
                        emailNormalizado,
                        HttpContext.RequestAborted
                    );


                // =================================================
                // PRIMEIRO ACESSO GOOGLE
                // =================================================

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

                            SenhaHash =
                                "",

                            Pago =
                                false,

                            /*
                             * Não existe mais aprovação manual.
                             */
                            Aprovado =
                                true,

                            PerfilCompleto =
                                false,

                            ClinicaAlteracaoPendente =
                                false
                        };


                    _context.Clinicas.Add(
                        clinica
                    );


                    await _context
                        .SaveChangesAsync(
                            HttpContext.RequestAborted
                        );
                }


                LogarClinica(
                    clinica
                );


                return RedirecionarAposLogin(
                    clinica
                );
            }
            catch (OperationCanceledException)
            {
                LimparLoginGooglePendente();


                TempData["ErroLoginClinica"] =
                    "O acesso demorou mais que o esperado. " +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao finalizar login Google da clínica."
                );


                LimparLoginGooglePendente();


                TempData["ErroLoginClinica"] =
                    "Não foi possível concluir seu acesso pelo Google. " +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginClinica"
                );
            }
        }


        // =====================================================
        // REDIRECIONAMENTO
        // =====================================================

        private IActionResult
            RedirecionarAposLogin(
                Clinica clinica)
        {
            var planoVencido =
                clinica.DataVencimento.HasValue
                &&
                clinica
                    .DataVencimento
                    .Value
                    .Date
                <
                DateTime.Today;


            /*
             * Sem plano ou plano vencido:
             *
             * vai para a escolha dos novos planos.
             */
            if (!clinica.Pago ||
                planoVencido)
            {
                return RedirectToPage(
                    "/EscolhaPlano"
                );
            }


            /*
             * Plano vigente:
             *
             * entra normalmente no painel.
             */
            return RedirectToPage(
                "/PainelClinica"
            );
        }


        // =====================================================
        // LOGOUT
        // =====================================================

        public async Task<IActionResult>
            OnGetLogoutAsync()
        {
            HttpContext.Session.Clear();


            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            return RedirectToPage(
                "/LoginClinica"
            );
        }


        // =====================================================
        // BUSCAR CLÍNICA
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


            return await _context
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
                )

                .FirstOrDefaultAsync(
                    cancellationToken
                );
        }


        // =====================================================
        // VALIDAR SENHA
        // =====================================================

        private bool ValidarSenha(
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
        // SESSÃO
        // =====================================================

        private void LogarClinica(
            Clinica clinica)
        {
            HttpContext.Session.Clear();


            HttpContext.Session.SetString(
                "ClinicaLogada",
                clinica.Id.ToString()
            );
        }


        private void LimparLoginGooglePendente()
        {
            HttpContext.Session.Remove(
                GoogleEmailPendente
            );


            HttpContext.Session.Remove(
                GoogleNomePendente
            );
        }


        // =====================================================
        // EMAIL
        // =====================================================

        private static string NormalizarEmail(
            string? email)
        {
            return (email ?? "")
                .Trim()
                .ToLowerInvariant();
        }
    }
}