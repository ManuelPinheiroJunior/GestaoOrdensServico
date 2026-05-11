using System;

namespace GestaoOrdensServico.Entities
{
    /// <summary>
    /// Linha de dados para o RDLC (agrupamento por cliente no relatório).
    /// </summary>
    public sealed class ProjecaoRelatorio
    {
        public string ClienteNome { get; set; }
        public string OsNumero { get; set; }
        public DateTime DataAbertura { get; set; }
        public string Status { get; set; }
        public string ServicoDescricao { get; set; }
        public decimal Quantidade { get; set; }
        public decimal SubtotalLiquido { get; set; }
        public decimal ValorImposto { get; set; }
        public decimal TotalLinha { get; set; }
    }
}
