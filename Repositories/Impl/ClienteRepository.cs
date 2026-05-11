using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class ClienteRepository : IClienteRepository
    {
        private readonly ConnectionFactory _factory;

        public ClienteRepository(ConnectionFactory factory)
        {
            _factory = factory;
        }

        public PagedResult<Cliente> ListarPaginado(string nome, string documento, bool? ativo, int pagina, int tamanhoPagina)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();

                var offset = (pagina - 1) * tamanhoPagina;
                if (offset < 0)
                    offset = 0;

                const string sql = @"
SELECT COUNT(*) OVER() AS total_registros,
       id, tipo_documento, documento, nome_razao_social, email, telefone,
       logradouro, cidade, uf, cep, ativo, versao, criado_em, atualizado_em
FROM clientes c
WHERE (
    (@nome IS NULL OR trim(@nome) = '' OR c.nome_razao_social ILIKE '%' || @nome || '%')
    AND (@documento IS NULL OR trim(@documento) = '' OR c.documento ILIKE '%' || @documento || '%')
    AND (@ativo IS NULL OR c.ativo = @ativo)
)
ORDER BY c.id
LIMIT @limite OFFSET @offset;";

                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("nome", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(nome) ? (object)System.DBNull.Value : nome.Trim() });
                    cmd.Parameters.Add(new NpgsqlParameter("documento", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(documento) ? (object)System.DBNull.Value : documento.Trim() });
                    cmd.Parameters.Add(new NpgsqlParameter("ativo", NpgsqlDbType.Boolean) { Value = ativo.HasValue ? (object)ativo.Value : System.DBNull.Value });
                    cmd.Parameters.Add(new NpgsqlParameter("limite", NpgsqlDbType.Integer) { Value = tamanhoPagina });
                    cmd.Parameters.Add(new NpgsqlParameter("offset", NpgsqlDbType.Integer) { Value = offset });

                    using (var reader = cmd.ExecuteReader())
                    {
                        var lista = new List<Cliente>();
                        var total = 0;

                        while (reader.Read())
                        {
                            if (total == 0)
                                total = reader.GetInt32(reader.GetOrdinal("total_registros"));

                            lista.Add(Mapear(reader));
                        }

                        return new PagedResult<Cliente>
                        {
                            Items = lista,
                            TotalCount = total,
                            Page = pagina,
                            PageSize = tamanhoPagina
                        };
                    }
                }
            }
        }

        public Cliente ObterPorId(int id)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                const string sql = @"
SELECT id, tipo_documento, documento, nome_razao_social, email, telefone,
       logradouro, cidade, uf, cep, ativo, versao, criado_em, atualizado_em
FROM clientes WHERE id = @id;";

                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = id });

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        return Mapear(reader);
                    }
                }
            }
        }

        public bool ExisteOutroComDocumento(NpgsqlConnection conn, NpgsqlTransaction tx, string documentoNormalizado, int? ignorarId)
        {
            const string sql = @"
SELECT 1 FROM clientes
WHERE documento = @documento
  AND (@ignorar_id IS NULL OR id <> @ignorar_id)
LIMIT 1;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("documento", NpgsqlDbType.Varchar) { Value = documentoNormalizado });
                cmd.Parameters.Add(new NpgsqlParameter("ignorar_id", NpgsqlDbType.Integer) { Value = ignorarId.HasValue ? (object)ignorarId.Value : System.DBNull.Value });

                var result = cmd.ExecuteScalar();
                return result != null && result != System.DBNull.Value;
            }
        }

        public int Inserir(NpgsqlConnection conn, NpgsqlTransaction tx, Cliente cliente)
        {
            const string sql = @"
INSERT INTO clientes (
    tipo_documento, documento, nome_razao_social, email, telefone,
    logradouro, cidade, uf, cep, ativo, versao
) VALUES (
    @tipo_documento, @documento, @nome_razao_social, @email, @telefone,
    @logradouro, @cidade, @uf, @cep, @ativo, 1
) RETURNING id, versao;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                AdicionarParametrosMutacao(cmd, cliente);

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new System.InvalidOperationException("Falha ao inserir cliente.");

                    var id = reader.GetInt32(reader.GetOrdinal("id"));
                    var versao = reader.GetInt32(reader.GetOrdinal("versao"));
                    cliente.Id = id;
                    cliente.Versao = versao;
                    return id;
                }
            }
        }

        public void Atualizar(NpgsqlConnection conn, NpgsqlTransaction tx, Cliente cliente)
        {
            const string sql = @"
UPDATE clientes SET
    tipo_documento = @tipo_documento,
    documento = @documento,
    nome_razao_social = @nome_razao_social,
    email = @email,
    telefone = @telefone,
    logradouro = @logradouro,
    cidade = @cidade,
    uf = @uf,
    cep = @cep,
    ativo = @ativo,
    versao = versao + 1
WHERE id = @id AND versao = @versao_esperada
RETURNING versao;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = cliente.Id });
                cmd.Parameters.Add(new NpgsqlParameter("versao_esperada", NpgsqlDbType.Integer) { Value = cliente.Versao });
                AdicionarParametrosMutacao(cmd, cliente);

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new ConcurrencyConflictException(nameof(Cliente), cliente.Id);

                    cliente.Versao = reader.GetInt32(reader.GetOrdinal("versao"));
                }
            }
        }

        public void Excluir(NpgsqlConnection conn, NpgsqlTransaction tx, int id, int versaoEsperada)
        {
            const string sql = @"DELETE FROM clientes WHERE id = @id AND versao = @versao_esperada;";
            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = id });
                cmd.Parameters.Add(new NpgsqlParameter("versao_esperada", NpgsqlDbType.Integer) { Value = versaoEsperada });

                var afetadas = cmd.ExecuteNonQuery();
                if (afetadas == 0)
                    throw new ConcurrencyConflictException(nameof(Cliente), id);
            }
        }

        private static void AdicionarParametrosMutacao(NpgsqlCommand cmd, Cliente cliente)
        {
            cmd.Parameters.Add(new NpgsqlParameter("tipo_documento", NpgsqlDbType.Varchar) { Value = cliente.TipoDocumento });
            cmd.Parameters.Add(new NpgsqlParameter("documento", NpgsqlDbType.Varchar) { Value = cliente.Documento });
            cmd.Parameters.Add(new NpgsqlParameter("nome_razao_social", NpgsqlDbType.Varchar) { Value = cliente.NomeRazaoSocial });
            cmd.Parameters.Add(new NpgsqlParameter("email", NpgsqlDbType.Varchar) { Value = (object)cliente.Email ?? System.DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("telefone", NpgsqlDbType.Varchar) { Value = (object)cliente.Telefone ?? System.DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("logradouro", NpgsqlDbType.Varchar) { Value = (object)cliente.Logradouro ?? System.DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("cidade", NpgsqlDbType.Varchar) { Value = (object)cliente.Cidade ?? System.DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("uf", NpgsqlDbType.Varchar) { Value = (object)cliente.Uf ?? System.DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("cep", NpgsqlDbType.Varchar) { Value = (object)cliente.Cep ?? System.DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("ativo", NpgsqlDbType.Boolean) { Value = cliente.Ativo });
        }

        private static Cliente Mapear(NpgsqlDataReader reader)
        {
            return new Cliente
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                TipoDocumento = reader.GetString(reader.GetOrdinal("tipo_documento")),
                Documento = reader.GetString(reader.GetOrdinal("documento")),
                NomeRazaoSocial = reader.GetString(reader.GetOrdinal("nome_razao_social")),
                Email = SqlExtensions.GetStringSafe(reader, "email"),
                Telefone = SqlExtensions.GetStringSafe(reader, "telefone"),
                Logradouro = SqlExtensions.GetStringSafe(reader, "logradouro"),
                Cidade = SqlExtensions.GetStringSafe(reader, "cidade"),
                Uf = SqlExtensions.GetStringSafe(reader, "uf"),
                Cep = SqlExtensions.GetStringSafe(reader, "cep"),
                Ativo = reader.GetBoolean(reader.GetOrdinal("ativo")),
                Versao = reader.GetInt32(reader.GetOrdinal("versao")),
                DataCadastro = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                AtualizadoEm = reader.GetDateTime(reader.GetOrdinal("atualizado_em"))
            };
        }
    }
}
