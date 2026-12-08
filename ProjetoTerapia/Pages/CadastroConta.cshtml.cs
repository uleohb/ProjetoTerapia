using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProjetoTerapia.Models;
using System.Security.Cryptography;

namespace ProjetoTerapia.Pages
{
    public class CadastroContaModel : PageModel
    {
        private readonly AppDbContext _context;


        public CadastroContaModel(
            AppDbContext context)
        {
            _context = context;
        }


        [BindProperty]
        public string Email { get; set; } = "";


        [BindProperty]
        public string Senha { get; set; } = "";


        [BindProperty]
        public string ConfirmarSenha { get; set; } = "";


        [BindProperty]
        public string CodigoVendedor { get; set; } = "";


        public string NomeVendedorAtual { get; set; } = "";


        // =====================================================
        // GET
        // =====================================================

        public IActionResult OnGet(
            string? vendedor)
        {
            CapturarCodigoVendedor(
                vendedor
            );


            CarregarVendedorAtual();


            return Page();
        }


        // =====================================================
        // CADASTRO
        // =====================================================

        public IActionResult OnPost()
        {
            ModelState.Remove(
                nameof(CodigoVendedor)
            );


            CapturarCodigoVendedor(
                CodigoVendedor
            );


            // =================================================
            // VALIDAR CAMPOS
            // =================================================

            if (string.IsNullOrWhiteSpace(
                Email))
            {
                ModelState.AddModelError(
                    "",
                    "Informe seu email."
                );


                CarregarVendedorAtual();


                return Page();
            }


            if (string.IsNullOrWhiteSpace(
                Senha))
            {
                ModelState.AddModelError(
                    "",
                    "Informe uma senha."
                );


                CarregarVendedorAtual();


                return Page();
            }


            if (Senha != ConfirmarSenha)
            {
                ModelState.AddModelError(
                    "",
                    "As senhas não coincidem."
                );


                CarregarVendedorAtual();


                return Page();
            }


            // =================================================
            // EMAIL
            // =================================================

            var emailNormalizado =
                Email
                    .Trim()
                    .ToLowerInvariant();


            var emailJaExiste =
                _context.Clinicas
                    .Any(
                        c =>
                            c.Email != null &&
                            c.Email.ToLower() ==
                            emailNormalizado
                    );


            if (emailJaExiste)
            {
                ModelState.AddModelError(
                    "",
                    "Email já cadastrado."
                );


                CarregarVendedorAtual();


                return Page();
            }


            // =================================================
            // SENHA
            // =================================================

            var salt =
                RandomNumberGenerator.GetBytes(
                    128 / 8
                );


            var hash =
                Convert.ToBase64String(
                    KeyDerivation.Pbkdf2(
                        password:
                            Senha,

                        salt:
                            salt,

                        prf:
                            KeyDerivationPrf
                                .HMACSHA256,

                        iterationCount:
                            100000,

                        numBytesRequested:
                            256 / 8
                    )
                );


            // =================================================
            // VENDEDOR
            // =================================================

            var vendedorIndicacao =
                BuscarVendedorDaSessao();


            // =================================================
            // CRIAR CONTA
            // =================================================

            var clinica =
                new Clinica
                {
                    Email =
                        emailNormalizado,

                    SenhaHash =
                        Convert.ToBase64String(
                            salt
                        )
                        +
                        "."
                        +
                        hash,

                    /*
                     * Não existe aprovação manual
                     * para entrada do profissional.
                     */
                    Aprovado =
                        true,

                    Pago =
                        false,

                    PerfilCompleto =
                        false,

                    ClinicaAlteracaoPendente =
                        false,

                    VendedorId =
                        vendedorIndicacao?.Id,

                    CodigoVendedorIndicacao =
                        vendedorIndicacao
                            ?.CodigoIndicacao
                };


            _context.Clinicas.Add(
                clinica
            );


            _context.SaveChanges();


            // =================================================
            // LOGIN AUTOMÁTICO
            // =================================================

            HttpContext.Session.Remove(
                "PacienteLogado"
            );


            HttpContext.Session.SetString(
                "ClinicaLogada",
                clinica.Id.ToString()
            );


            /*
             * Remove uma eventual escolha
             * de plano antiga desta sessão.
             */
            HttpContext.Session.Remove(
                "PlanoProfissionalSelecionado"
            );


            // =================================================
            // NOVO FLUXO
            // =================================================
            //
            // Criar conta
            //      ↓
            // Escolher plano
            //      ↓
            // Escolher pagamento
            //      ↓
            // Mercado Pago
            //      ↓
            // Completar perfil
            //      ↓
            // Painel
            //

            return RedirectToPage(
                "/EscolhaPlano"
            );
        }


        // =====================================================
        // LOGIN GOOGLE
        // =====================================================

        public IActionResult OnGetLoginGoogle()
        {
            var properties =
                new AuthenticationProperties
                {
                    RedirectUri =
                        "/"
                };


            return Challenge(
                properties,
                GoogleDefaults
                    .AuthenticationScheme
            );
        }


        // =====================================================
        // VENDEDOR
        // =====================================================

        private void CapturarCodigoVendedor(
            string? codigo)
        {
            if (string.IsNullOrWhiteSpace(
                codigo))
            {
                return;
            }


            var codigoNormalizado =
                codigo
                    .Trim()
                    .ToUpperInvariant();


            var vendedor =
                _context.Vendedores
                    .FirstOrDefault(
                        v =>
                            v.CodigoIndicacao ==
                            codigoNormalizado
                            &&
                            v.Ativo
                    );


            if (vendedor == null)
            {
                return;
            }


            HttpContext.Session.SetString(
                "CodigoVendedorIndicacao",
                vendedor.CodigoIndicacao
            );


            CodigoVendedor =
                vendedor.CodigoIndicacao;


            NomeVendedorAtual =
                vendedor.Nome;
        }


        private Vendedor?
            BuscarVendedorDaSessao()
        {
            var codigo =
                HttpContext.Session.GetString(
                    "CodigoVendedorIndicacao"
                );


            if (string.IsNullOrWhiteSpace(
                codigo))
            {
                return null;
            }


            return _context
                .Vendedores
                .FirstOrDefault(
                    v =>
                        v.CodigoIndicacao ==
                        codigo
                        &&
                        v.Ativo
                );
        }


        private void CarregarVendedorAtual()
        {
            var vendedor =
                BuscarVendedorDaSessao();


            if (vendedor == null)
            {
                CodigoVendedor =
                    "";


                NomeVendedorAtual =
                    "";


                return;
            }


            CodigoVendedor =
                vendedor.CodigoIndicacao;


            NomeVendedorAtual =
                vendedor.Nome;
        }
    }
}