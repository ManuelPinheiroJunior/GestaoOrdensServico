using GestaoOrdensServico.Entities;
using Npgsql;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IOrdemServicoRepository
    {
        PagedResult<OrdemServico> ListarPaginado(string filtroNumeroOuCliente, int pagina, int tamanhoPagina);

        OrdemServico ObterPorId(int id);

        OrdemServico ObterPorId(NpgsqlConnection conn, NpgsqlTransaction tx, int id);

        int InserirCabecalho(NpgsqlConnection conn, NpgsqlTransaction tx, OrdemServico ordem, string numeroTemporario);

        void AtualizarNumero(NpgsqlConnection conn, NpgsqlTransaction tx, int id, string numeroFinal);

        void AtualizarCabecalho(NpgsqlConnection conn, NpgsqlTransaction tx, OrdemServico ordem);
    }
}
