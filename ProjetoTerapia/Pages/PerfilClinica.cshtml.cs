using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProjetoTerapia.Models;
using System.Collections.Generic;
using System.Linq;

namespace ProjetoTerapia.Pages
{
    public class PerfilClinicaModel : PageModel
    {
        private readonly AppDbContext _context;


        public Clinica Clinica { get; set; } =
            new();


        public List<string> ListaEspecialidades { get; set; } =
            new();


        public List<ConteudoProfissional> Conteudos { get; set; } =
            new();


        public bool EhDonoPerfil { get; set; }


        public bool PacienteLogado { get; set; }


        public PerfilClinicaModel(
            AppDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // GET
        // =====================================================

        public IActionResult OnGet(
            int? id)
        {
            var clinicaLogada =
                HttpContext.Session.GetString(
                    "ClinicaLogada"
                );


            var pacienteLogado =
                HttpContext.Session.GetString(
                    "PacienteLogado"
                );


            PacienteLogado =
                !string.IsNullOrWhiteSpace(
                    pacienteLogado
                );


            // =================================================
            // PERFIL ABERTO PELO ID
            // =================================================

            if (id.HasValue)
            {
                var clinica =
                    _context.Clinicas
                        .FirstOrDefault(
                            c =>
                                c.Id ==
                                id.Value
                        );


                if (clinica == null)
                {
                    return NotFound();
                }


                Clinica =
                    clinica;


                EhDonoPerfil =
                    pacienteLogado == null &&
                    clinicaLogada != null &&
                    int.TryParse(
                        clinicaLogada,
                        out int clinicaLogadaId
                    ) &&
                    clinicaLogadaId ==
                        Clinica.Id;


                /*
                 * O próprio profissional pode visualizar
                 * sua página mesmo enquanto ela ainda
                 * estiver incompleta ou invisível.
                 *
                 * Para visitantes/pacientes, o perfil precisa:
                 *
                 * - ter plano ativo;
                 * - não estar vencido;
                 * - estar completo;
                 * - estar marcado para exibição pública.
                 */

                if (!EhDonoPerfil &&
                    !PodeSerExibidoPublicamente(
                        Clinica
                    ))
                {
                    return NotFound();
                }


                /*
                 * Não contamos visualização
                 * do próprio profissional.
                 */

                if (!EhDonoPerfil)
                {
                    Clinica.Visualizacoes++;


                    _context.SaveChanges();
                }
            }


            // =================================================
            // PRÓPRIO PROFISSIONAL SEM ID
            // =================================================

            else
            {
                if (string.IsNullOrWhiteSpace(
                    clinicaLogada))
                {
                    return RedirectToPage(
                        "/LoginClinica"
                    );
                }


                if (!int.TryParse(
                        clinicaLogada,
                        out int clinicaId))
                {
                    HttpContext.Session.Remove(
                        "ClinicaLogada"
                    );


                    return RedirectToPage(
                        "/LoginClinica"
                    );
                }


                var clinica =
                    _context.Clinicas
                        .FirstOrDefault(
                            c =>
                                c.Id ==
                                clinicaId
                        );


                if (clinica == null)
                {
                    HttpContext.Session.Remove(
                        "ClinicaLogada"
                    );


                    return RedirectToPage(
                        "/LoginClinica"
                    );
                }


                Clinica =
                    clinica;


                EhDonoPerfil =
                    true;
            }


            CarregarEspecialidades();


            CarregarConteudos();


            return Page();
        }


        // =====================================================
        // WHATSAPP
        // =====================================================

        public IActionResult OnGetWhatsapp(
            int id)
        {
            var clinica =
                _context.Clinicas
                    .FirstOrDefault(
                        c =>
                            c.Id ==
                            id
                    );


            if (clinica == null)
            {
                return NotFound();
            }


            var clinicaLogada =
                HttpContext.Session.GetString(
                    "ClinicaLogada"
                );


            var pacienteLogado =
                HttpContext.Session.GetString(
                    "PacienteLogado"
                );


            var ehDono =
                pacienteLogado == null &&
                clinicaLogada != null &&
                int.TryParse(
                    clinicaLogada,
                    out int clinicaLogadaId
                ) &&
                clinicaLogadaId ==
                    clinica.Id;


            if (!ehDono &&
                !PodeSerExibidoPublicamente(
                    clinica
                ))
            {
                return NotFound();
            }


            if (!ehDono)
            {
                clinica.CliquesWhatsapp++;


                _context.SaveChanges();
            }


            var telefone =
                new string(
                    (
                        clinica.Telefone
                        ?? ""
                    )
                    .Where(
                        char.IsDigit
                    )
                    .ToArray()
                );


            telefone =
                telefone.TrimStart(
                    '0'
                );


            if (!string.IsNullOrWhiteSpace(
                    telefone) &&
                !telefone.StartsWith(
                    "55"
                ))
            {
                telefone =
                    "55" +
                    telefone;
            }


            if (string.IsNullOrWhiteSpace(
                    telefone))
            {
                return RedirectToPage(
                    "/PerfilClinica",
                    new
                    {
                        id =
                            clinica.Id
                    }
                );
            }


            var mensagem =
                Uri.EscapeDataString(
                    "Olá! Encontrei seu perfil no AlinhaVIDA e gostaria de saber mais sobre o atendimento."
                );


            return Redirect(
                $"https://wa.me/{telefone}?text={mensagem}"
            );
        }


        // =====================================================
        // PERFIL PÚBLICO
        // =====================================================

        private static bool
            PodeSerExibidoPublicamente(
                Clinica clinica)
        {
            if (!clinica.Pago ||
                !clinica.PerfilCompleto ||
                !clinica.ExibirPublicamente)
            {
                return false;
            }


            if (clinica.DataVencimento.HasValue &&
                clinica
                    .DataVencimento
                    .Value
                    .Date
                <
                DateTime.Today)
            {
                return false;
            }


            return true;
        }


        // =====================================================
        // ESPECIALIDADES
        // =====================================================

        private void CarregarEspecialidades()
        {
            ListaEspecialidades.Clear();


            if (string.IsNullOrWhiteSpace(
                Clinica.Especialidades))
            {
                return;
            }


            ListaEspecialidades =
                Clinica
                    .Especialidades
                    .Split(',')
                    .Select(
                        e =>
                            e.Trim()
                    )
                    .Where(
                        e =>
                            !string.IsNullOrWhiteSpace(
                                e
                            )
                    )
                    .ToList();
        }


        // =====================================================
        // CONTEÚDOS DO PERFIL
        // =====================================================

        private void CarregarConteudos()
        {
            Conteudos =
                _context
                    .ConteudosProfissionais
                    .Where(
                        c =>
                            c.ClinicaId ==
                                Clinica.Id
                            &&
                            c.Ativo
                    )
                    .OrderBy(
                        c =>
                            c.Ordem
                    )
                    .ThenByDescending(
                        c =>
                            c.DataCadastro
                    )
                    .Take(
                        6
                    )
                    .ToList();
        }
    }
}