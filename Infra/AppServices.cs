using GestaoOrdensServico.Repositories.Impl;
using GestaoOrdensServico.Repositories.Interfaces;
using GestaoOrdensServico.Services;

namespace GestaoOrdensServico.Infra
{
    /// <summary>
    /// Composição simples das dependências (DI manual para o escopo do teste técnico).
    /// </summary>
    public sealed class AppServices
    {
        public AppServices(string connectionString)
        {
            var factory = new ConnectionFactory(connectionString);

            Auditoria = new AuditoriaRepository();
            HistoricoStatus = new HistoricoStatusRepository();

            Clientes = new ClienteRepository(factory);
            Servicos = new ServicoRepository(factory);
            Ordens = new OrdemServicoRepository(factory);
            ItensOs = new ItemOrdemServicoRepository(factory);
            Relatorio = new RelatorioRepository(factory);

            ClienteService = new ClienteService(factory, Clientes, Auditoria);
            ServicoService = new ServicoService(factory, Servicos, Auditoria);
            OrdemServicoService = new OrdemServicoService(factory, Ordens, ItensOs, Servicos, HistoricoStatus);
        }

        public IAuditoriaRepository Auditoria { get; }
        public IHistoricoStatusRepository HistoricoStatus { get; }

        public IClienteRepository Clientes { get; }
        public IServicoRepository Servicos { get; }
        public IOrdemServicoRepository Ordens { get; }
        public IItemOrdemServicoRepository ItensOs { get; }
        public IRelatorioRepository Relatorio { get; }

        public ClienteService ClienteService { get; }
        public ServicoService ServicoService { get; }
        public OrdemServicoService OrdemServicoService { get; }
    }
}
