using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using Npgsql;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IServicoRepository
    {
        PagedResult<Servico> ListarPaginado(string filtro, int pagina, int tamanhoPagina);

        IReadOnlyList<Servico> ListarAtivos();

        Servico ObterPorId(int id);

        int Inserir(NpgsqlConnection conn, NpgsqlTransaction tx, Servico servico);

        void Atualizar(NpgsqlConnection conn, NpgsqlTransaction tx, Servico servico);
    }
}
