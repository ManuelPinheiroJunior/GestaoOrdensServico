using System;
using System.Collections.Generic;
using GestaoOrdensServico.Entities;

namespace GestaoOrdensServico.Repositories.Interfaces
{
    public interface IRelatorioRepository
    {
        IReadOnlyList<ProjecaoRelatorio> ListarProjecaoRelatorio(DateTime? de, DateTime? ate, int? clienteId, string status);
    }
}
