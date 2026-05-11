using System;

namespace GestaoOrdensServico.Entities
{
    public sealed class AuditoriaRegistro
    {
        public long Id { get; set; }
        public string NomeEntidade { get; set; }
        public string IdEntidade { get; set; }
        public string Acao { get; set; }
        public string Usuario { get; set; }
        public string SnapshotJson { get; set; }
        public DateTime CriadoEm { get; set; }
    }
}
