namespace GestaoOrdensServico.Entities
{
    public static class StatusOrdemServico
    {
        public const string Aberta = "Aberta";
        public const string EmAndamento = "EmAndamento";
        public const string Concluida = "Concluida";
        public const string Cancelada = "Cancelada";

        public static string[] Todos()
        {
            return new[] { Aberta, EmAndamento, Concluida, Cancelada };
        }
    }
}
