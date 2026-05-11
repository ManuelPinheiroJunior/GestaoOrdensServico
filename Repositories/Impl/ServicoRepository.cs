using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using GestaoOrdensServico.Exceptions;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class ServicoRepository : IServicoRepository
    {
        private readonly ConnectionFactory _factory;

        public ServicoRepository(ConnectionFactory factory)
        {
            _factory = factory;
        }

        public PagedResult<Servico> ListarPaginado(string filtro, int pagina, int tamanhoPagina)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                var offset = System.Math.Max(0, (pagina - 1) * tamanhoPagina);

                const string sql = @"
SELECT COUNT(*) OVER() AS total_registros,
       id, codigo, descricao, valor_unitario, aliquota_imposto, ativo, versao, criado_em, atualizado_em
FROM servicos s
WHERE (
    @filtro IS NULL OR trim(@filtro) = ''
    OR s.codigo ILIKE '%' || @filtro || '%'
    OR s.descricao ILIKE '%' || @filtro || '%'
)
ORDER BY s.id
LIMIT @limite OFFSET @offset;";

                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("filtro", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(filtro) ? (object)System.DBNull.Value : filtro.Trim() });
                    cmd.Parameters.Add(new NpgsqlParameter("limite", NpgsqlDbType.Integer) { Value = tamanhoPagina });
                    cmd.Parameters.Add(new NpgsqlParameter("offset", NpgsqlDbType.Integer) { Value = offset });

                    using (var reader = cmd.ExecuteReader())
                    {
                        var lista = new List<Servico>();
                        var total = 0;

                        while (reader.Read())
                        {
                            if (total == 0)
                                total = reader.GetInt32(reader.GetOrdinal("total_registros"));

                            lista.Add(Mapear(reader));
                        }

                        return new PagedResult<Servico>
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

        public IReadOnlyList<Servico> ListarAtivos()
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                const string sql = @"
SELECT id, codigo, descricao, valor_unitario, aliquota_imposto, ativo, versao, criado_em, atualizado_em
FROM servicos WHERE ativo = TRUE ORDER BY codigo;";

                using (var cmd = new NpgsqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    var lista = new List<Servico>();
                    while (reader.Read())
                        lista.Add(Mapear(reader));

                    return lista;
                }
            }
        }

        public Servico ObterPorId(int id)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                const string sql = @"
SELECT id, codigo, descricao, valor_unitario, aliquota_imposto, ativo, versao, criado_em, atualizado_em
FROM servicos WHERE id = @id;";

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

        public int Inserir(NpgsqlConnection conn, NpgsqlTransaction tx, Servico servico)
        {
            const string sql = @"
INSERT INTO servicos (codigo, descricao, valor_unitario, aliquota_imposto, ativo, versao)
VALUES (@codigo, @descricao, @valor_unitario, @aliquota_imposto, @ativo, 1)
RETURNING id, versao;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("codigo", NpgsqlDbType.Varchar) { Value = servico.Codigo });
                cmd.Parameters.Add(new NpgsqlParameter("descricao", NpgsqlDbType.Varchar) { Value = servico.Descricao });
                cmd.Parameters.Add(new NpgsqlParameter("valor_unitario", NpgsqlDbType.Numeric) { Value = servico.ValorUnitario });
                cmd.Parameters.Add(new NpgsqlParameter("aliquota_imposto", NpgsqlDbType.Numeric) { Value = servico.AliquotaImposto });
                cmd.Parameters.Add(new NpgsqlParameter("ativo", NpgsqlDbType.Boolean) { Value = servico.Ativo });

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new System.InvalidOperationException("Falha ao inserir serviço.");

                    servico.Id = reader.GetInt32(reader.GetOrdinal("id"));
                    servico.Versao = reader.GetInt32(reader.GetOrdinal("versao"));
                    return servico.Id;
                }
            }
        }

        public void Atualizar(NpgsqlConnection conn, NpgsqlTransaction tx, Servico servico)
        {
            const string sql = @"
UPDATE servicos SET
    codigo = @codigo,
    descricao = @descricao,
    valor_unitario = @valor_unitario,
    aliquota_imposto = @aliquota_imposto,
    ativo = @ativo,
    versao = versao + 1
WHERE id = @id AND versao = @versao_esperada
RETURNING versao;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = servico.Id });
                cmd.Parameters.Add(new NpgsqlParameter("versao_esperada", NpgsqlDbType.Integer) { Value = servico.Versao });
                cmd.Parameters.Add(new NpgsqlParameter("codigo", NpgsqlDbType.Varchar) { Value = servico.Codigo });
                cmd.Parameters.Add(new NpgsqlParameter("descricao", NpgsqlDbType.Varchar) { Value = servico.Descricao });
                cmd.Parameters.Add(new NpgsqlParameter("valor_unitario", NpgsqlDbType.Numeric) { Value = servico.ValorUnitario });
                cmd.Parameters.Add(new NpgsqlParameter("aliquota_imposto", NpgsqlDbType.Numeric) { Value = servico.AliquotaImposto });
                cmd.Parameters.Add(new NpgsqlParameter("ativo", NpgsqlDbType.Boolean) { Value = servico.Ativo });

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new ConcurrencyConflictException(nameof(Servico), servico.Id);

                    servico.Versao = reader.GetInt32(reader.GetOrdinal("versao"));
                }
            }
        }

        private static Servico Mapear(NpgsqlDataReader reader)
        {
            return new Servico
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                Descricao = reader.GetString(reader.GetOrdinal("descricao")),
                ValorUnitario = reader.GetDecimal(reader.GetOrdinal("valor_unitario")),
                AliquotaImposto = reader.GetDecimal(reader.GetOrdinal("aliquota_imposto")),
                Ativo = reader.GetBoolean(reader.GetOrdinal("ativo")),
                Versao = reader.GetInt32(reader.GetOrdinal("versao")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                AtualizadoEm = reader.GetDateTime(reader.GetOrdinal("atualizado_em"))
            };
        }
    }
}
