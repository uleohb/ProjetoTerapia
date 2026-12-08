namespace ProjetoTerapia.Models
{
    public enum PlanoProfissionalTipo
    {
        Nenhum = 0,

        Basico = 1,

        Intermediario = 2,

        Premium = 3,

        /*
         * Plano antigo de R$ 450/ano.
         *
         * Não aparecerá para novas assinaturas.
         * Existe somente para compatibilidade
         * com contas que já estavam ativas.
         */
        Legado = 99
    }
}