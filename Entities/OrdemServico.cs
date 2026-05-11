using System;

namespace GestaoOrdensServico.Entities
{
    public sealed class OrdemServico
    {
        public int Id { get; set; }
        public string Numero { get; set; }
        public int ClienteId { get; set; }
        public DateTime DataAbertura { get; set; }
        public DateTime? DataEncerramento { get; set; }
        public string Status { get; set; }
        public decimal ValorServicos { get; set; }
        public decimal ValorImpostos { get; set; }
        public decimal ValorTotal { get; set; }
        public string Observacoes { get; set; }
        public int Versao { get; set; }
        public DateTime CriadoEm { get; set; }
        public DateTime AtualizadoEm { get; set; }

        public string ClienteNome { get; set; }
    }
}
