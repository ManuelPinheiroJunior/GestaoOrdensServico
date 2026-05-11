using System;

namespace GestaoOrdensServico.Entities
{
    public sealed class Servico
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Descricao { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal AliquotaImposto { get; set; }
        public bool Ativo { get; set; }
        public int Versao { get; set; }
        public DateTime CriadoEm { get; set; }
        public DateTime AtualizadoEm { get; set; }
    }
}
