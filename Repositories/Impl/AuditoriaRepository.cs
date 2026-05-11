using GestaoOrdensServico.Repositories.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Npgsql;
using NpgsqlTypes;
using Serilog;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class AuditoriaRepository : IAuditoriaRepository
    {
        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Include,
            Formatting = Formatting.None
        };

        public void Registrar(NpgsqlConnection conn, NpgsqlTransaction tx, string nomeEntidade, string idEntidade, string acao, string usuario, object snapshot)
        {
            var json = snapshot == null ? "{}" : JsonConvert.SerializeObject(snapshot, SerializerSettings);

            const string sql = @"
INSERT INTO auditoria (nome_entidade, id_entidade, acao, usuario, snapshot_json)
VALUES (@nome_entidade, @id_entidade, @acao, @usuario, @snapshot_json);";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("nome_entidade", NpgsqlDbType.Varchar) { Value = nomeEntidade });
                cmd.Parameters.Add(new NpgsqlParameter("id_entidade", NpgsqlDbType.Varchar) { Value = idEntidade ?? string.Empty });
                cmd.Parameters.Add(new NpgsqlParameter("acao", NpgsqlDbType.Varchar) { Value = acao });
                cmd.Parameters.Add(new NpgsqlParameter("usuario", NpgsqlDbType.Varchar) { Value = (object)usuario ?? System.DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("snapshot_json", NpgsqlDbType.Text) { Value = json });

                cmd.ExecuteNonQuery();
            }

            Log.Debug("Auditoria {Acao} em {Entidade} id={Id}", acao, nomeEntidade, idEntidade);
        }
    }
}
