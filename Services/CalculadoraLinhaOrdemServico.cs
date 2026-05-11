using System;
using GestaoOrdensServico.Entities;

namespace GestaoOrdensServico.Services
{
    public static class CalculadoraLinhaOrdemServico
    {
        /// <summary>
        /// Calcula subtotal e imposto a partir da linha. Os campos <see cref="ItemOrdemServico.ValorUnitario"/> e
        /// <see cref="ItemOrdemServico.AliquotaImposto"/> são persistidos em <c>itens_os</c> pelo repositório —
        /// não há leitura recorrente do “valor base” do catálogo após a gravação da OS.
        /// subtotal_liquido = valor líquido após desconto (antes do imposto).
        /// valor_imposto = imposto sobre o subtotal líquido.
        /// </summary>
        public static void AplicarCalculo(ItemOrdemServico linha, Servico servicoCatalogo)
        {
            if (servicoCatalogo == null)
                throw new ArgumentNullException(nameof(servicoCatalogo));

            if (linha.ValorUnitario <= 0)
                linha.ValorUnitario = servicoCatalogo.ValorUnitario;

            if (linha.AliquotaImposto <= 0)
                linha.AliquotaImposto = servicoCatalogo.AliquotaImposto;

            var bruto = linha.Quantidade * linha.ValorUnitario;
            var fatorDesconto = 1m - (linha.PercentualDesconto / 100m);
            if (fatorDesconto < 0)
                fatorDesconto = 0;

            var subtotalLiquido = decimal.Round(bruto * fatorDesconto, 4, MidpointRounding.AwayFromZero);
            linha.SubtotalLiquido = subtotalLiquido;

            var imposto = decimal.Round(subtotalLiquido * (linha.AliquotaImposto / 100m), 4, MidpointRounding.AwayFromZero);
            linha.ValorImposto = imposto;
        }

        public static void AcumularTotais(System.Collections.Generic.IEnumerable<ItemOrdemServico> linhas, OrdemServico ordem)
        {
            decimal somaServicos = 0;
            decimal somaImpostos = 0;

            foreach (var l in linhas)
            {
                somaServicos += l.SubtotalLiquido;
                somaImpostos += l.ValorImposto;
            }

            ordem.ValorServicos = decimal.Round(somaServicos, 4, MidpointRounding.AwayFromZero);
            ordem.ValorImpostos = decimal.Round(somaImpostos, 4, MidpointRounding.AwayFromZero);
            ordem.ValorTotal = decimal.Round(somaServicos + somaImpostos, 4, MidpointRounding.AwayFromZero);
        }
    }
}
