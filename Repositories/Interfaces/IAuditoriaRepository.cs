using Npgsql;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IAuditoriaRepository
    {
        void Registrar(NpgsqlConnection conn, NpgsqlTransaction tx, string nomeEntidade, string idEntidade, string acao, string usuario, object snapshot);
    }
}
