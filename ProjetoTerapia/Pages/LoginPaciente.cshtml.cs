using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProjetoTerapia.Models;
using System.Security.Claims;

namespace ProjetoTerapia.Pages
{
    public class LoginPacienteModel : PageModel
    {
        private readonly AppDbContext _context;

        private readonly ILogger<LoginPacienteModel>
            _logger;


        // =====================================================
        // LOGIN GOOGLE TEMPORÁRIO
        // =====================================================

        private const string GoogleEmailPendente =
            "PacienteGoogleEmailPendente";

        private const string GoogleNomePendente =
            "PacienteGoogleNomePendente";


        // =====================================================
        // CAMPOS
        // =====================================================

        [BindProperty]
        public string Email { get; set; } = "";


        [BindProperty]
        public string Senha { get; set; } = "";


        public string Mensagem { get; set; } = "";


        /*
         * Fica true somente depois que o usuário
         * escolheu sua conta no Google.
         *
         * Nesse momento exibimos a tela:
         *
         * "Preparando sua conta..."
         */
        public bool ProcessandoGoogle { get; private set; }


        // =====================================================
        // CONSTRUTOR
        // =====================================================

        public LoginPacienteModel(
            AppDbContext context,
            ILogger<LoginPacienteModel> logger)
        {
            _context =
                context;

            _logger =
                logger;
        }


        // =====================================================
        // ABRIR LOGIN
        // =====================================================

        public void OnGet()
        {
            ProcessandoGoogle =
                false;


            if (TempData["ErroLoginPaciente"]
                is string erro)
            {
                Mensagem =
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
                Mensagem =
                    "Informe seu email.";

                return Page();
            }


            if (string.IsNullOrWhiteSpace(
                Senha))
            {
                Mensagem =
                    "Informe sua senha.";

                return Page();
            }


            try
            {
                // =================================================
                // VERIFICAR CONTA PROFISSIONAL
                // =================================================

                var existeComoProfissional =
                    await _context
                        .Clinicas
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Email
                                    .ToLower()
                                ==
                                emailNormalizado,
                            HttpContext
                                .RequestAborted
                        );


                if (existeComoProfissional)
                {
                    Mensagem =
                        "Este email está vinculado a uma conta profissional. " +
                        "Acesse pela área do profissional.";

                    return Page();
                }


                // =================================================
                // BUSCAR PACIENTE
                // =================================================

                var paciente =
                    await _context
                        .Pacientes
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.Email
                                    .ToLower()
                                ==
                                emailNormalizado,
                            HttpContext
                                .RequestAborted
                        );


                if (paciente == null)
                {
                    Mensagem =
                        "Não encontramos uma conta de paciente com este email.";

                    return Page();
                }


                // =================================================
                // CONTA GOOGLE
                // =================================================

                if (string.IsNullOrWhiteSpace(
                    paciente.SenhaHash))
                {
                    Mensagem =
                        "Esta conta foi criada pelo Google. " +
                        "Use o botão Entrar com Google.";

                    return Page();
                }


                // =================================================
                // VALIDAR SENHA
                // =================================================

                if (!ValidarSenha(
                    paciente.SenhaHash,
                    Senha))
                {
                    Mensagem =
                        "Email ou senha inválidos.";

                    return Page();
                }


                // =================================================
                // LOGAR PACIENTE
                // =================================================

                LogarPaciente(
                    paciente
                );


                return RedirectToPage(
                    "/HomePaciente"
                );
            }
            catch (OperationCanceledException)
            {
                Mensagem =
                    "A solicitação demorou mais que o esperado. " +
                    "Tente novamente.";

                return Page();
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Erro de conexão com o Azure SQL durante o login do paciente."
                );


                Mensagem =
                    "Não foi possível acessar sua conta agora. " +
                    "O serviço de dados está temporariamente indisponível. " +
                    "Tente novamente em alguns instantes.";

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro durante o login normal do paciente."
                );


                Mensagem =
                    "Não foi possível entrar agora. " +
                    "Tente novamente em alguns instantes.";

                return Page();
            }
        }


        // =====================================================
        // INICIAR LOGIN GOOGLE
        // =====================================================

        public async Task<IActionResult>
            OnGetLoginGoogleAsync()
        {
            /*
             * Remove qualquer autenticação Google
             * anterior antes de iniciar uma nova.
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
                            "/LoginPaciente",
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
            /*
             * Aqui o usuário JÁ escolheu a conta Google.
             *
             * IMPORTANTE:
             *
             * Não acessamos o Azure SQL aqui.
             *
             * Primeiro capturamos email/nome.
             * Depois mostramos a tela de processamento.
             */
            var result =
                await HttpContext
                    .AuthenticateAsync(
                        CookieAuthenticationDefaults
                            .AuthenticationScheme
                    );


            if (!result.Succeeded ||
                result.Principal == null)
            {
                TempData["ErroLoginPaciente"] =
                    "Não foi possível concluir o acesso pelo Google.";


                return RedirectToPage(
                    "/LoginPaciente"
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


                TempData["ErroLoginPaciente"] =
                    "Não foi possível obter o email da sua conta Google.";


                return RedirectToPage(
                    "/LoginPaciente"
                );
            }


            // =================================================
            // GUARDAR TEMPORARIAMENTE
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
             * Já capturamos tudo que precisamos
             * da autenticação externa.
             */
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            /*
             * Agora redirecionamos para uma página
             * intermediária.
             *
             * Ela será renderizada primeiro.
             *
             * Só depois a consulta ao Azure SQL começa.
             */
            return RedirectToPage(
                "/LoginPaciente",
                "ProcessandoGoogle"
            );
        }


        // =====================================================
        // MOSTRAR "PREPARANDO SUA CONTA"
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
                LimparLoginGooglePendente();


                TempData["ErroLoginPaciente"] =
                    "A autenticação pelo Google expirou. " +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginPaciente"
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
                ?? "";


            if (string.IsNullOrWhiteSpace(
                email))
            {
                LimparLoginGooglePendente();


                TempData["ErroLoginPaciente"] =
                    "A autenticação pelo Google expirou. " +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginPaciente"
                );
            }


            var emailNormalizado =
                NormalizarEmail(
                    email
                );


            try
            {
                // =================================================
                // VERIFICAR SE É PROFISSIONAL
                // =================================================

                var existeComoProfissional =
                    await _context
                        .Clinicas
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Email
                                    .ToLower()
                                ==
                                emailNormalizado,
                            HttpContext
                                .RequestAborted
                        );


                if (existeComoProfissional)
                {
                    LimparLoginGooglePendente();


                    TempData["ErroLoginPaciente"] =
                        "Este email está vinculado a uma conta profissional. " +
                        "Acesse pela área do profissional.";


                    return RedirectToPage(
                        "/LoginPaciente"
                    );
                }


                // =================================================
                // BUSCAR PACIENTE
                // =================================================

                var paciente =
                    await _context
                        .Pacientes
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.Email
                                    .ToLower()
                                ==
                                emailNormalizado,
                            HttpContext
                                .RequestAborted
                        );


                if (paciente == null)
                {
                    LimparLoginGooglePendente();


                    TempData["ErroLoginPaciente"] =
                        "Não encontramos uma conta de paciente vinculada " +
                        "a este Google. Crie sua conta primeiro.";


                    return RedirectToPage(
                        "/LoginPaciente"
                    );
                }


                // =================================================
                // LOGIN CONCLUÍDO
                // =================================================

                LogarPaciente(
                    paciente
                );


                LimparLoginGooglePendente();


                return RedirectToPage(
                    "/HomePaciente"
                );
            }
            catch (OperationCanceledException)
            {
                LimparLoginGooglePendente();


                TempData["ErroLoginPaciente"] =
                    "O acesso demorou mais que o esperado. " +
                    "Tente novamente.";


                return RedirectToPage(
                    "/LoginPaciente"
                );
            }
            catch (SqlException ex)
            {
                /*
                 * Aqui entram problemas como:
                 *
                 * - firewall do Azure SQL;
                 * - servidor indisponível;
                 * - falha de conexão;
                 *
                 * O usuário não verá mais a tela técnica.
                 */
                _logger.LogError(
                    ex,
                    "Erro de conexão com o Azure SQL durante o login Google do paciente."
                );


                LimparLoginGooglePendente();


                TempData["ErroLoginPaciente"] =
                    "Não foi possível preparar sua conta agora. " +
                    "O serviço de dados está temporariamente indisponível. " +
                    "Tente novamente em alguns instantes.";


                return RedirectToPage(
                    "/LoginPaciente"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro durante o login Google do paciente."
                );


                LimparLoginGooglePendente();


                TempData["ErroLoginPaciente"] =
                    "Não foi possível concluir seu acesso agora. " +
                    "Tente novamente em alguns instantes.";


                return RedirectToPage(
                    "/LoginPaciente"
                );
            }
        }


        // =====================================================
        // SAIR
        // =====================================================

        public async Task<IActionResult>
            OnGetSairAsync()
        {
            HttpContext
                .Session
                .Remove(
                    "PacienteLogado"
                );


            LimparLoginGooglePendente();


            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );


            return RedirectToPage(
                "/Teste"
            );
        }


        // =====================================================
        // NORMALIZAR EMAIL
        // =====================================================

        private static string
            NormalizarEmail(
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


        // =====================================================
        // VALIDAR SENHA
        // =====================================================

        private static bool
            ValidarSenha(
                string senhaHash,
                string senha)
        {
            try
            {
                var partes =
                    senhaHash.Split(
                        "."
                    );


                if (partes.Length != 2)
                {
                    return false;
                }


                var salt =
                    Convert.FromBase64String(
                        partes[0]
                    );


                var hash =
                    Convert.ToBase64String(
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
                                32
                        )
                    );


                return hash ==
                    partes[1];
            }
            catch
            {
                /*
                 * Caso o hash armazenado esteja corrompido,
                 * não deixamos isso quebrar a tela de login.
                 */
                return false;
            }
        }


        // =====================================================
        // LOGAR PACIENTE
        // =====================================================

        private void LogarPaciente(
            Paciente paciente)
        {
            /*
             * Não permitimos sessão profissional
             * e paciente ao mesmo tempo.
             */
            HttpContext
                .Session
                .Remove(
                    "ClinicaLogada"
                );


            HttpContext
                .Session
                .SetString(
                    "PacienteLogado",
                    paciente.Id.ToString()
                );
        }


        // =====================================================
        // LIMPAR LOGIN GOOGLE TEMPORÁRIO
        // =====================================================

        private void
            LimparLoginGooglePendente()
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
    }
}