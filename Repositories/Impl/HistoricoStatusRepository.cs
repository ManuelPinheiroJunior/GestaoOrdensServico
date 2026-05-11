using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class HistoricoStatusRepository : IHistoricoStatusRepository
    {
        public void Registrar(NpgsqlConnection conn, NpgsqlTransaction tx, int ordemServicoId, string statusAnterior, string statusNovo, string usuario, string observacao)
        {
            const string sql = @"
INSERT INTO historico_status (ordem_servico_id, status_anterior, status_novo, usuario, observacao)
VALUES (@ordem_servico_id, @status_anterior, @status_novo, @usuario, @observacao);";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("ordem_servico_id", NpgsqlDbType.Integer) { Value = ordemServicoId });
                cmd.Parameters.Add(new NpgsqlParameter("status_anterior", NpgsqlDbType.Varchar) { Value = (object)statusAnterior ?? System.DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("status_novo", NpgsqlDbType.Varchar) { Value = statusNovo });
                cmd.Parameters.Add(new NpgsqlParameter("usuario", NpgsqlDbType.Varchar) { Value = (object)usuario ?? System.DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("observacao", NpgsqlDbType.Varchar) { Value = (object)observacao ?? System.DBNull.Value });

                cmd.ExecuteNonQuery();
            }
        }
    }
}
