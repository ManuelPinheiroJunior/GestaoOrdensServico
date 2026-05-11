using System;
using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Repositories.Impl
{
    public sealed class RelatorioRepository : IRelatorioRepository
    {
        private readonly ConnectionFactory _factory;

        public RelatorioRepository(ConnectionFactory factory)
        {
            _factory = factory;
        }

        public IReadOnlyList<ProjecaoRelatorio> ListarProjecaoRelatorio(DateTime? de, DateTime? ate, int? clienteId, string status)
        {
            const string sql = @"
SELECT
    c.nome_razao_social AS cliente_nome,
    o.numero AS os_numero,
    o.data_abertura,
    o.status,
    s.descricao AS servico_descricao,
    i.quantidade,
    i.subtotal_liquido,
    i.valor_imposto,
    (i.subtotal_liquido + i.valor_imposto) AS total_linha
FROM itens_os i
INNER JOIN ordens_servico o ON o.id = i.ordem_servico_id
INNER JOIN clientes c ON c.id = o.cliente_id
INNER JOIN servicos s ON s.id = i.servico_id
WHERE (@de IS NULL OR o.data_abertura::date >= @de)
  AND (@ate IS NULL OR o.data_abertura::date <= @ate)
  AND (@cliente_id IS NULL OR o.cliente_id = @cliente_id)
  AND (@status IS NULL OR trim(@status) = '' OR o.status = @status)
  AND o.status <> 'Cancelada'
ORDER BY c.nome_razao_social, o.numero, i.id;";

            using (var conn = _factory.CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("de", NpgsqlDbType.Date) { Value = de.HasValue ? (object)de.Value.Date : System.DBNull.Value });
                    cmd.Parameters.Add(new NpgsqlParameter("ate", NpgsqlDbType.Date) { Value = ate.HasValue ? (object)ate.Value.Date : System.DBNull.Value });
                    cmd.Parameters.Add(new NpgsqlParameter("cliente_id", NpgsqlDbType.Integer) { Value = clienteId.HasValue ? (object)clienteId.Value : System.DBNull.Value });
                    cmd.Parameters.Add(new NpgsqlParameter("status", NpgsqlDbType.Varchar) { Value = string.IsNullOrWhiteSpace(status) ? (object)System.DBNull.Value : status });

                    using (var reader = cmd.ExecuteReader())
                    {
                        var lista = new List<ProjecaoRelatorio>();
                        while (reader.Read())
                        {
                            lista.Add(new ProjecaoRelatorio
                            {
                                ClienteNome = reader.GetString(reader.GetOrdinal("cliente_nome")),
                                OsNumero = reader.GetString(reader.GetOrdinal("os_numero")),
                                DataAbertura = reader.GetDateTime(reader.GetOrdinal("data_abertura")),
                                Status = reader.GetString(reader.GetOrdinal("status")),
                                ServicoDescricao = reader.GetString(reader.GetOrdinal("servico_descricao")),
                                Quantidade = reader.GetDecimal(reader.GetOrdinal("quantidade")),
                                SubtotalLiquido = reader.GetDecimal(reader.GetOrdinal("subtotal_liquido")),
                                ValorImposto = reader.GetDecimal(reader.GetOrdinal("valor_imposto")),
                                TotalLinha = reader.GetDecimal(reader.GetOrdinal("total_linha"))
                            });
                        }

                        return lista;
                    }
                }
            }
        }
    }
}
