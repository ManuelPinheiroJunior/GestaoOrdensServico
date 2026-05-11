using Npgsql;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IHistoricoStatusRepository
    {
        void Registrar(NpgsqlConnection conn, NpgsqlTransaction tx, int ordemServicoId, string statusAnterior, string statusNovo, string usuario, string observacao);
    }
}
