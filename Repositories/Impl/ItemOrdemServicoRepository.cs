using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class ItemOrdemServicoRepository : IItemOrdemServicoRepository
    {
        private readonly ConnectionFactory _factory;

        public ItemOrdemServicoRepository(ConnectionFactory factory)
        {
            _factory = factory;
        }

        public IReadOnlyList<ItemOrdemServico> ListarPorOrdem(int ordemServicoId)
        {
            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                return ListarPorOrdem(conn, null, ordemServicoId);
            }
        }

        public IReadOnlyList<ItemOrdemServico> ListarPorOrdem(NpgsqlConnection conn, NpgsqlTransaction tx, int ordemServicoId)
        {
            const string sql = @"
SELECT i.id, i.ordem_servico_id, i.servico_id, i.quantidade, i.valor_unitario, i.percentual_desconto,
       i.subtotal_liquido, i.aliquota_imposto, i.valor_imposto, i.versao, i.criado_em,
       s.descricao AS servico_descricao, s.codigo AS servico_codigo
FROM itens_os i
INNER JOIN servicos s ON s.id = i.servico_id
WHERE i.ordem_servico_id = @ordem_servico_id
ORDER BY i.id;";

            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                if (tx != null)
                    cmd.Transaction = tx;
                cmd.Parameters.Add(new NpgsqlParameter("ordem_servico_id", NpgsqlDbType.Integer) { Value = ordemServicoId });

                using (var reader = cmd.ExecuteReader())
                {
                    var lista = new List<ItemOrdemServico>();
                    while (reader.Read())
                        lista.Add(Mapear(reader));

                    return lista;
                }
            }
        }

        public void ExcluirPorOrdem(NpgsqlConnection conn, NpgsqlTransaction tx, int ordemServicoId)
        {
            const string sql = @"DELETE FROM itens_os WHERE ordem_servico_id = @ordem_servico_id;";
            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("ordem_servico_id", NpgsqlDbType.Integer) { Value = ordemServicoId });
                cmd.ExecuteNonQuery();
            }
        }

        public void Inserir(NpgsqlConnection conn, NpgsqlTransaction tx, ItemOrdemServico item)
        {
            const string sql = @"
INSERT INTO itens_os (
    ordem_servico_id, servico_id, quantidade, valor_unitario, percentual_desconto,
    subtotal_liquido, aliquota_imposto, valor_imposto, versao
) VALUES (
    @ordem_servico_id, @servico_id, @quantidade, @valor_unitario, @percentual_desconto,
    @subtotal_liquido, @aliquota_imposto, @valor_imposto, 1
) RETURNING id, versao, criado_em;";

            using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter("ordem_servico_id", NpgsqlDbType.Integer) { Value = item.OrdemServicoId });
                cmd.Parameters.Add(new NpgsqlParameter("servico_id", NpgsqlDbType.Integer) { Value = item.ServicoId });
                cmd.Parameters.Add(new NpgsqlParameter("quantidade", NpgsqlDbType.Numeric) { Value = item.Quantidade });
                cmd.Parameters.Add(new NpgsqlParameter("valor_unitario", NpgsqlDbType.Numeric) { Value = item.ValorUnitario });
                cmd.Parameters.Add(new NpgsqlParameter("percentual_desconto", NpgsqlDbType.Numeric) { Value = item.PercentualDesconto });
                cmd.Parameters.Add(new NpgsqlParameter("subtotal_liquido", NpgsqlDbType.Numeric) { Value = item.SubtotalLiquido });
                cmd.Parameters.Add(new NpgsqlParameter("aliquota_imposto", NpgsqlDbType.Numeric) { Value = item.AliquotaImposto });
                cmd.Parameters.Add(new NpgsqlParameter("valor_imposto", NpgsqlDbType.Numeric) { Value = item.ValorImposto });

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new System.InvalidOperationException("Falha ao inserir item da OS.");

                    item.Id = reader.GetInt32(reader.GetOrdinal("id"));
                    item.Versao = reader.GetInt32(reader.GetOrdinal("versao"));
                    item.CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em"));
                }
            }
        }

        private static ItemOrdemServico Mapear(NpgsqlDataReader reader)
        {
            return new ItemOrdemServico
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                OrdemServicoId = reader.GetInt32(reader.GetOrdinal("ordem_servico_id")),
                ServicoId = reader.GetInt32(reader.GetOrdinal("servico_id")),
                Quantidade = reader.GetDecimal(reader.GetOrdinal("quantidade")),
                ValorUnitario = reader.GetDecimal(reader.GetOrdinal("valor_unitario")),
                PercentualDesconto = reader.GetDecimal(reader.GetOrdinal("percentual_desconto")),
                SubtotalLiquido = reader.GetDecimal(reader.GetOrdinal("subtotal_liquido")),
                AliquotaImposto = reader.GetDecimal(reader.GetOrdinal("aliquota_imposto")),
                ValorImposto = reader.GetDecimal(reader.GetOrdinal("valor_imposto")),
                Versao = reader.GetInt32(reader.GetOrdinal("versao")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                ServicoDescricao = SqlExtensions.GetStringSafe(reader, "servico_descricao"),
                ServicoCodigo = SqlExtensions.GetStringSafe(reader, "servico_codigo")
            };
        }
    }
}
