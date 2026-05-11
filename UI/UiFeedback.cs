using System;
using System.Text;
using System.Windows.Forms;
using GestaoOrdensServico.Exceptions;
using Npgsql;

namespace GestaoOrdensServico.UI
{
    internal static class UiFeedback
    {
        public static void MostrarErro(IWin32Window owner, Exception ex)
        {
            var titulo = "Não foi possível concluir a operação";
            var sb = new StringBuilder();

            if (ex is BusinessValidationException be)
            {
                sb.AppendLine(be.Message);
            }
            else if (ex is ConcurrencyConflictException ce)
            {
                titulo = "Concorrência";
                sb.AppendLine(ce.Message);
            }
            else if (ex is PostgresException pe)
            {
                var amigavel = TentarMensagemAmigavel(pe);
                if (amigavel != null)
                {
                    sb.AppendLine(amigavel);
                }
                else
                {
                    sb.AppendLine("Erro no banco de dados.");
                    sb.AppendLine(pe.MessageText);
                    if (!string.IsNullOrEmpty(pe.Detail))
                        sb.AppendLine(pe.Detail);
                }

                if (pe.SqlState == "23505" && amigavel == null)
                    sb.AppendLine("Este registro viola uma regra de unicidade no banco de dados.");
            }
            else
            {
                sb.AppendLine(ex.Message);
                if (ex.InnerException != null)
                    sb.AppendLine(ex.InnerException.Message);
            }

            MessageBox.Show(owner, sb.ToString(), titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static string TentarMensagemAmigavel(PostgresException pe)
        {
            if (pe.SqlState != "23505")
                return null;

            var c = pe.ConstraintName ?? string.Empty;

            if (c.IndexOf("uq_clientes_documento", StringComparison.OrdinalIgnoreCase) >= 0 ||
                pe.MessageText.IndexOf("clientes_documento", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Este CPF/CNPJ já está cadastrado para outro cliente.";

            if (c.IndexOf("uq_servicos_codigo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                pe.MessageText.IndexOf("servicos_codigo", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Já existe um serviço com este código.";

            if (c.IndexOf("uq_ordens_servico_numero", StringComparison.OrdinalIgnoreCase) >= 0 ||
                pe.MessageText.IndexOf("ordens_servico_numero", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Já existe uma ordem de serviço com este número.";

            return null;
        }

        public static void MostrarSucesso(IWin32Window owner, string mensagem)
        {
            MessageBox.Show(owner, mensagem, "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
