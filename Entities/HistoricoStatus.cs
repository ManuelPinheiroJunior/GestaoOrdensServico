using System;

namespace GestaoOrdensServico.Entities
{
    public sealed class HistoricoStatus
    {
        public long Id { get; set; }
        public int OrdemServicoId { get; set; }
        public string StatusAnterior { get; set; }
        public string StatusNovo { get; set; }
        public string Usuario { get; set; }
        public DateTime AlteradoEm { get; set; }
        public string Observacao { get; set; }
    }
}
