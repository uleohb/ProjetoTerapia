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
        private readonly ILogger<LoginClinicaModel> _logger;

        private const string GoogleEmailPendente =
            "ClinicaGoogleEmailPendente";

        private const string GoogleNomePendente =
            "ClinicaGoogleNomePendente";

        [BindProperty]
        public string Email { get; set; } = "";

        [BindProperty]
        public string Senha { get; set; } = "";

        public string Erro { get; set; } = "";

        public bool ProcessandoGoogle { get; private set; }

        public LoginClinicaModel(
            AppDbContext context,
            ILogger<LoginClinicaModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =====================================================
        // ABRIR LOGIN
        // =====================================================

        public void OnGet()
        {
            ProcessandoGoogle = false;

            if (TempData["ErroLoginClinica"] is string erro)
            {
                Erro = erro;
            }
        }

        // =====================================================
        // LOGIN MANUAL
        // =====================================================

        public async Task<IActionResult> OnPostAsync()
        {
            ProcessandoGoogle = false;

            var emailNormalizado =
                NormalizarEmail(Email);

            if (string.IsNullOrWhiteSpace(emailNormalizado))
            {
                Erro = "Informe seu email.";
                return Page();
            }

            if (string.IsNullOrWhiteSpace(Senha))
            {
                Erro = "Informe sua senha.";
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
                    Erro = "Email ou senha inválidos.";
                    return Page();
                }

                if (string.IsNullOrWhiteSpace(clinica.SenhaHash))
                {
                    Erro =
                        "Essa conta utiliza acesso pelo Google. " +
                        "Use o botão \"Continuar com Google\".";

                    return Page();
                }

                if (!ValidarSenha(clinica, Senha))
                {
                    Erro = "Email ou senha inválidos.";
                    return Page();
                }

                LogarClinica(clinica);

                return RedirecionarAposLogin(clinica);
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
                    "Erro durante o login manual do profissional."
                );

                Erro =
                    "Não foi possível entrar agora. " +
                    "Tente novamente em alguns instantes.";

                return Page();
            }
        }

        // =====================================================
        // INICIAR LOGIN GOOGLE
        // =====================================================

        public async Task<IActionResult> OnGetLoginGoogleAsync()
        {
            /*
             * Limpa o cookie antigo antes de iniciar
             * um novo fluxo de autenticação Google.
             */
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            LimparLoginGooglePendente();

            var properties =
                new AuthenticationProperties
                {
                    RedirectUri =
                        Url.Page(
                            "/LoginClinica",
                            pageHandler: "GoogleResponse"
                        )
                        ?? "/LoginClinica?handler=GoogleResponse"
                };

            return Challenge(
                properties,
                GoogleDefaults.AuthenticationScheme
            );
        }

        // =====================================================
        // RETORNO DO GOOGLE
        // =====================================================

        public async Task<IActionResult> OnGetGoogleResponseAsync()
        {
            /*
             * O middleware já processou /signin-google
             * antes de chegar aqui.
             *
             * Com o Program.cs configurado para usar
             * o cookie padrão como SignInScheme,
             * o usuário já está em HttpContext.User.
             */
            var usuarioGoogle =
                HttpContext.User;

            if (
                usuarioGoogle?.Identity == null ||
                !usuarioGoogle.Identity.IsAuthenticated
            )
            {
                _logger.LogWarning(
                    "Google retornou para LoginClinica, " +
                    "mas HttpContext.User não está autenticado."
                );

                TempData["ErroLoginClinica"] =
                    "Não foi possível concluir seu acesso pelo Google. " +
                    "Tente novamente.";

                return RedirectToPage("/LoginClinica");
            }

            var email =
                usuarioGoogle
                    .FindFirst(ClaimTypes.Email)
                    ?.Value
                ??
                usuarioGoogle
                    .FindFirst("email")
                    ?.Value;

            var nome =
                usuarioGoogle
                    .FindFirst(ClaimTypes.Name)
                    ?.Value
                ??
                usuarioGoogle
                    .FindFirst("name")
                    ?.Value
                ??
                "";

            var emailNormalizado =
                NormalizarEmail(email);

            if (string.IsNullOrWhiteSpace(emailNormalizado))
            {
                _logger.LogWarning(
                    "Google autenticou o usuário, " +
                    "mas não retornou um email válido."
                );

                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme
                );

                TempData["ErroLoginClinica"] =
                    "Sua conta Google não forneceu um email válido.";

                return RedirectToPage("/LoginClinica");
            }

            /*
             * Guardamos email/nome na Session.
             * A consulta ao banco acontece só depois,
             * enquanto a tela "Preparando sua sessão..."
             * já está sendo exibida.
             */
            HttpContext.Session.SetString(
                GoogleEmailPendente,
                emailNormalizado
            );

            HttpContext.Session.SetString(
                GoogleNomePendente,
                nome
            );

            _logger.LogInformation(
                "Google autenticado com sucesso para {Email}.",
                emailNormalizado
            );

            /*
             * Não precisamos manter o cookie do Google,
             * pois a autenticação da plataforma é controlada
             * pela Session ClinicaLogada.
             */
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToPage(
                "/LoginClinica",
                "ProcessandoGoogle"
            );
        }

        // =====================================================
        // TELA "PREPARANDO SUA SESSÃO"
        // =====================================================

        public IActionResult OnGetProcessandoGoogle()
        {
            var email =
                HttpContext.Session.GetString(
                    GoogleEmailPendente
                );

            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["ErroLoginClinica"] =
                    "A autenticação pelo Google expirou. " +
                    "Tente novamente.";

                return RedirectToPage("/LoginClinica");
            }

            ProcessandoGoogle = true;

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

            if (string.IsNullOrWhiteSpace(email))
            {
                LimparLoginGooglePendente();

                TempData["ErroLoginClinica"] =
                    "A autenticação pelo Google expirou. " +
                    "Tente novamente.";

                return RedirectToPage("/LoginClinica");
            }

            var emailNormalizado =
                NormalizarEmail(email);

            try
            {
                var clinica =
                    await BuscarClinicaPorEmailAsync(
                        emailNormalizado,
                        HttpContext.RequestAborted
                    );

                /*
                 * Se ainda não existe uma conta profissional
                 * com esse Google, criamos uma automaticamente.
                 */
                if (clinica == null)
                {
                    var nomeClinica =
                        string.IsNullOrWhiteSpace(nome)
                            ? emailNormalizado.Split('@')[0]
                            : nome.Trim();

                    clinica =
                        new Clinica
                        {
                            Nome = nomeClinica,
                            Email = emailNormalizado,

                            // Conta Google não precisa de senha local.
                            SenhaHash = "",

                            Pago = false,
                            Aprovado = true,
                            PerfilCompleto = false,
                            ClinicaAlteracaoPendente = false,
                            ExibirPublicamente = true
                        };

                    _context.Clinicas.Add(clinica);

                    await _context.SaveChangesAsync(
                        HttpContext.RequestAborted
                    );
                }

                /*
                 * Cria a sessão interna do profissional.
                 */
                LogarClinica(clinica);

                return RedirecionarAposLogin(clinica);
            }
            catch (OperationCanceledException)
            {
                LimparLoginGooglePendente();

                TempData["ErroLoginClinica"] =
                    "O acesso demorou mais que o esperado. " +
                    "Tente novamente.";

                return RedirectToPage("/LoginClinica");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao finalizar login Google do profissional."
                );

                LimparLoginGooglePendente();

                TempData["ErroLoginClinica"] =
                    "Não foi possível concluir seu acesso pelo Google. " +
                    "Tente novamente.";

                return RedirectToPage("/LoginClinica");
            }
        }

        // =====================================================
        // REDIRECIONAMENTO APÓS LOGIN
        // =====================================================

        private IActionResult RedirecionarAposLogin(
            Clinica clinica)
        {
            var planoVencido =
                clinica.DataVencimento.HasValue
                &&
                clinica.DataVencimento.Value.Date
                <
                DateTime.Today;

            if (!clinica.Pago || planoVencido)
            {
                return Redirect(
                    "/profissional/planos"
                );
            }

            return Redirect(
                "/profissional/painel"
            );
        }

        // =====================================================
        // LOGOUT
        // =====================================================

        public async Task<IActionResult> OnGetLogoutAsync()
        {
            HttpContext.Session.Clear();

            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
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
                NormalizarEmail(email);

            /*
             * Primeiro tenta igualdade direta.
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
             * Compatibilidade com registros antigos.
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
        // PRIORIZAR CONTA
        // =====================================================

        private static IOrderedQueryable<Clinica>
            AplicarPrioridadeConta(
                IQueryable<Clinica> query)
        {
            return query
                .OrderByDescending(
                    c => c.PerfilCompleto
                )
                .ThenByDescending(
                    c => c.Aprovado
                )
                .ThenByDescending(
                    c => c.Pago
                )
                .ThenByDescending(
                    c => c.Id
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

                var partes =
                    clinica.SenhaHash.Split('.');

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
                        password: senha,
                        salt: salt,
                        prf:
                            KeyDerivationPrf.HMACSHA256,
                        iterationCount: 100000,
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
        // CRIAR SESSÃO DA CLÍNICA
        // =====================================================

        private void LogarClinica(
            Clinica clinica)
        {
            /*
             * Evita mistura entre sessão de paciente,
             * profissional e dados temporários do Google.
             */
            HttpContext.Session.Clear();

            HttpContext.Session.SetString(
                "ClinicaLogada",
                clinica.Id.ToString()
            );
        }

        // =====================================================
        // LIMPAR DADOS TEMPORÁRIOS GOOGLE
        // =====================================================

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