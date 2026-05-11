using System;

namespace GestaoOrdensServico.Entities
{
    public sealed class ItemOrdemServico
    {
        public int Id { get; set; }
        public int OrdemServicoId { get; set; }
        public int ServicoId { get; set; }
        public decimal Quantidade { get; set; }

        public decimal ValorUnitario { get; set; }

        public decimal PercentualDesconto { get; set; }
        public decimal SubtotalLiquido { get; set; }

        public decimal AliquotaImposto { get; set; }

        public decimal ValorImposto { get; set; }
        public int Versao { get; set; }
        public DateTime CriadoEm { get; set; }

        public string ServicoDescricao { get; set; }
        public string ServicoCodigo { get; set; }
    }
}
