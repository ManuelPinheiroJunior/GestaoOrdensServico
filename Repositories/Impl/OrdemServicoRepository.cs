using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class OrdemServicoRepository : IOrdemServicoRepository
    {
        private readonly ConnectionFactory _factory;

        public OrdemServicoRepository(ConnectionFactory factory)
        {
            _factory = factory;
        }

        public PagedResult<OrdemServico> ListarPaginado(string filtroNumeroOuCliente, int pagina, int tamanhoPagina)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                var offset = System.Math.Max(0, (pagina - 1) * tamanhoPagina);

                const string sql = @"
SELECT COUNT(*) OVER() AS total_registros,
       o.id, o.numero, o.cliente_id, o.data_abertura, o.data_encerramento, o.status,
       o.valor_servicos, o.valor_impostos, o.valor_total, o.observacoes, o.versao,
       o.criado_em, o.atualizado_em,
       c.nome_razao_social AS cliente_nome
FROM ordens_servico o
INNER JOIN clientes c ON c.id = o.cliente_id
WHERE (
    @filtro IS NULL OR trim(@filtro) = ''
    OR o.numero ILIKE '%' || @filtro || '%'
    OR c.nome_razao_social ILIKE '%' || @filtro || '%'
    OR c.documento ILIKE '%' || @filtro || '%'
)
ORDER BY o.data_abertura DESC, o.id DESC
LIMIT @limite OFFSET @offset;";

                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("filtro", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(filtroNumeroOuCliente) ? (object)System.DBNull.Value : filtroNumeroOuCliente.Trim() });
                    cmd.Parameters.Add(new NpgsqlParameter("limite", NpgsqlDbType.Integer) { Value = tamanhoPagina });
                    cmd.Parameters.Add(new NpgsqlParameter("offset", NpgsqlDbType.Integer) { Value = offset });

                    using (var reader = cmd.ExecuteReader())
                    {
                        var lista = new List<OrdemServico>();
                        var total = 0;

                        while (reader.Read())
                        {
                            if (total == 0)
                                total = reader.GetInt32(reader.GetOrdinal("total_registros"));

                            lista.Add(Mapear(reader));
                        }

                        return new PagedResult<OrdemServico>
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

        public OrdemServico ObterPorId(int id)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                return ObterPorId(conn, null, id);
            }
        }

        public OrdemServico ObterPorId(NpgsqlConnection conn, NpgsqlTransaction tx, int id)
        {
            const string sql = @"
SELECT o.id, o.numero, o.cliente_id, o.data_abertura, o.data_encerramento, o.status,
       o.valor_servicos, o.valor_impostos, o.valor_total, o.observacoes, o.versao,
       o.criado_em, o.atualizado_em,
       c.nome_razao_social AS cliente_nome
FROM ordens_servico o
INNER JOIN clientes c ON c.id = o.cliente_id
WHERE o.id = @id;";

            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                if (tx != null)
                    cmd.Transaction = tx;

                cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = id });

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return null;

                    return Mapear(reader);
                }
            }
        }

        public int InserirCabecalho(NpgsqlConnection conn, NpgsqlTransaction tx, OrdemServico ordem, string numeroTemporario)
        {
            const string sql = @"
INSERT INTO ordens_servico (
    numero, cliente_id, data_abertura, data_encerramento, status,
    valor_servicos, valor_impostos, valor_total, observacoes, versao
) VALUES (
    @numero, @cliente_id, @data_abertura, @data_encerramento, @status,
    @valor_servicos, @valor_impostos, @valor_total, @observacoes, 1
) RETURNING id, versao;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("numero", NpgsqlDbType.Varchar) { Value = numeroTemporario });
                cmd.Parameters.Add(new NpgsqlParameter("cliente_id", NpgsqlDbType.Integer) { Value = ordem.ClienteId });
                cmd.Parameters.Add(new NpgsqlParameter("data_abertura", NpgsqlDbType.TimestampTz) { Value = ordem.DataAbertura });
                cmd.Parameters.Add(new NpgsqlParameter("data_encerramento", NpgsqlDbType.TimestampTz) { Value = (object)ordem.DataEncerramento ?? System.DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("status", NpgsqlDbType.Varchar) { Value = ordem.Status });
                cmd.Parameters.Add(new NpgsqlParameter("valor_servicos", NpgsqlDbType.Numeric) { Value = ordem.ValorServicos });
                cmd.Parameters.Add(new NpgsqlParameter("valor_impostos", NpgsqlDbType.Numeric) { Value = ordem.ValorImpostos });
                cmd.Parameters.Add(new NpgsqlParameter("valor_total", NpgsqlDbType.Numeric) { Value = ordem.ValorTotal });
                cmd.Parameters.Add(new NpgsqlParameter("observacoes", NpgsqlDbType.Varchar) { Value = (object)ordem.Observacoes ?? System.DBNull.Value });

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new System.InvalidOperationException("Falha ao inserir ordem de serviço.");

                    var id = reader.GetInt32(reader.GetOrdinal("id"));
                    var versao = reader.GetInt32(reader.GetOrdinal("versao"));
                    ordem.Id = id;
                    ordem.Versao = versao;
                    return id;
                }
            }
        }

        public void AtualizarNumero(NpgsqlConnection conn, NpgsqlTransaction tx, int id, string numeroFinal)
        {
            const string sql = @"UPDATE ordens_servico SET numero = @numero WHERE id = @id;";
            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("numero", NpgsqlDbType.Varchar) { Value = numeroFinal });
                cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = id });
                cmd.ExecuteNonQuery();
            }
        }

        public void AtualizarCabecalho(NpgsqlConnection conn, NpgsqlTransaction tx, OrdemServico ordem)
        {
            const string sql = @"
UPDATE ordens_servico SET
    cliente_id = @cliente_id,
    data_abertura = @data_abertura,
    data_encerramento = @data_encerramento,
    status = @status,
    valor_servicos = @valor_servicos,
    valor_impostos = @valor_impostos,
    valor_total = @valor_total,
    observacoes = @observacoes,
    versao = versao + 1
WHERE id = @id AND versao = @versao_esperada
RETURNING versao;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Integer) { Value = ordem.Id });
                cmd.Parameters.Add(new NpgsqlParameter("versao_esperada", NpgsqlDbType.Integer) { Value = ordem.Versao });
                cmd.Parameters.Add(new NpgsqlParameter("cliente_id", NpgsqlDbType.Integer) { Value = ordem.ClienteId });
                cmd.Parameters.Add(new NpgsqlParameter("data_abertura", NpgsqlDbType.TimestampTz) { Value = ordem.DataAbertura });
                cmd.Parameters.Add(new NpgsqlParameter("data_encerramento", NpgsqlDbType.TimestampTz) { Value = (object)ordem.DataEncerramento ?? System.DBNull.Value });
                cmd.Parameters.Add(new NpgsqlParameter("status", NpgsqlDbType.Varchar) { Value = ordem.Status });
                cmd.Parameters.Add(new NpgsqlParameter("valor_servicos", NpgsqlDbType.Numeric) { Value = ordem.ValorServicos });
                cmd.Parameters.Add(new NpgsqlParameter("valor_impostos", NpgsqlDbType.Numeric) { Value = ordem.ValorImpostos });
                cmd.Parameters.Add(new NpgsqlParameter("valor_total", NpgsqlDbType.Numeric) { Value = ordem.ValorTotal });
                cmd.Parameters.Add(new NpgsqlParameter("observacoes", NpgsqlDbType.Varchar) { Value = (object)ordem.Observacoes ?? System.DBNull.Value });

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new ConcurrencyConflictException(nameof(OrdemServico), ordem.Id);

                    ordem.Versao = reader.GetInt32(reader.GetOrdinal("versao"));
                }
            }
        }

        private static OrdemServico Mapear(NpgsqlDataReader reader)
        {
            return new OrdemServico
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Numero = reader.GetString(reader.GetOrdinal("numero")),
                ClienteId = reader.GetInt32(reader.GetOrdinal("cliente_id")),
                DataAbertura = reader.GetDateTime(reader.GetOrdinal("data_abertura")),
                DataEncerramento = SqlExtensions.GetDateTimeNullable(reader, "data_encerramento"),
                Status = reader.GetString(reader.GetOrdinal("status")),
                ValorServicos = reader.GetDecimal(reader.GetOrdinal("valor_servicos")),
                ValorImpostos = reader.GetDecimal(reader.GetOrdinal("valor_impostos")),
                ValorTotal = reader.GetDecimal(reader.GetOrdinal("valor_total")),
                Observacoes = SqlExtensions.GetStringSafe(reader, "observacoes"),
                Versao = reader.GetInt32(reader.GetOrdinal("versao")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                AtualizadoEm = reader.GetDateTime(reader.GetOrdinal("atualizado_em")),
                ClienteNome = SqlExtensions.GetStringSafe(reader, "cliente_nome")
            };
        }
    }
}
