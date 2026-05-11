using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using Npgsql;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IItemOrdemServicoRepository
    {
        IReadOnlyList<ItemOrdemServico> ListarPorOrdem(int ordemServicoId);

        IReadOnlyList<ItemOrdemServico> ListarPorOrdem(NpgsqlConnection conn, NpgsqlTransaction tx, int ordemServicoId);

        void ExcluirPorOrdem(NpgsqlConnection conn, NpgsqlTransaction tx, int ordemServicoId);

        void Inserir(NpgsqlConnection conn, NpgsqlTransaction tx, ItemOrdemServico item);
    }
}
