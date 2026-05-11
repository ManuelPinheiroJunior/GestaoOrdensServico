using GestaoOrdensServico.Entities;
using Npgsql;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IClienteRepository
    {
        PagedResult<Cliente> ListarPaginado(string nome, string documento, bool? ativo, int pagina, int tamanhoPagina);

        Cliente ObterPorId(int id);

        bool ExisteOutroComDocumento(NpgsqlConnection conn, NpgsqlTransaction tx, string documentoNormalizado, int? ignorarId);

        int Inserir(NpgsqlConnection conn, NpgsqlTransaction tx, Cliente cliente);

        void Atualizar(NpgsqlConnection conn, NpgsqlTransaction tx, Cliente cliente);

        void Excluir(NpgsqlConnection conn, NpgsqlTransaction tx, int id, int versaoEsperada);
    }
}
