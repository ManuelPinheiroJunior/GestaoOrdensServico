using System;

namespace GestaoOrdensServico.Entities
{
    public sealed class Cliente
    {
        public int Id { get; set; }
        public string TipoDocumento { get; set; }
        public string Documento { get; set; }
        public string NomeRazaoSocial { get; set; }
        public string Email { get; set; }
        public string Telefone { get; set; }
        public string Logradouro { get; set; }
        public string Cidade { get; set; }
        public string Uf { get; set; }
        public string Cep { get; set; }
        public bool Ativo { get; set; }
        public int Versao { get; set; }
        public DateTime DataCadastro { get; set; }
        public DateTime AtualizadoEm { get; set; }
    }
}
