using System;
using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Serilog;

namespace GestaoOrdensServico.Services
{
    public sealed class OrdemServicoService
    {
        private readonly ConnectionFactory _connectionFactory;
        private readonly IOrdemServicoRepository _ordens;
        private readonly IItemOrdemServicoRepository _itens;
        private readonly IServicoRepository _servicos;
        private readonly IHistoricoStatusRepository _historico;

        public OrdemServicoService(
            ConnectionFactory connectionFactory,
            IOrdemServicoRepository ordens,
            IItemOrdemServicoRepository itens,
            IServicoRepository servicos,
            IHistoricoStatusRepository historico)
        {
            _connectionFactory = connectionFactory;
            _ordens = ordens;
            _itens = itens;
            _servicos = servicos;
            _historico = historico;
        }

        public PagedResult<OrdemServico> Listar(string filtro, int pagina, int tamanhoPagina)
        {
            return _ordens.ListarPaginado(filtro, pagina, tamanhoPagina);
        }

        public OrdemServico ObterCabecalho(int id)
        {
            return _ordens.ObterPorId(id);
        }

        public IReadOnlyList<ItemOrdemServico> ObterItens(int ordemServicoId)
        {
            return _itens.ListarPorOrdem(ordemServicoId);
        }

        public void Salvar(OrdemServico ordem, IList<ItemOrdemServico> linhas, string statusAnteriorParaHistorico)
        {
            if (ordem == null)
                throw new ArgumentNullException(nameof(ordem));

            if (linhas == null || linhas.Count == 0)
                throw new BusinessValidationException("A ordem de serviço deve conter pelo menos um item.");

            if (ordem.ClienteId <= 0)
                throw new BusinessValidationException("Cliente inválido.");

            var usuario = Environment.UserName;
            var novoRegistro = ordem.Id <= 0;

            foreach (var linha in linhas)
            {
                if (linha.ServicoId <= 0)
                    throw new BusinessValidationException("Cada item deve referenciar um serviço.");

                if (linha.Quantidade <= 0)
                    throw new BusinessValidationException("Quantidade deve ser maior que zero.");

                if (linha.PercentualDesconto < 0 || linha.PercentualDesconto > 100)
                    throw new BusinessValidationException("Percentual de desconto deve estar entre 0 e 100.");

                var catalogo = _servicos.ObterPorId(linha.ServicoId);
                if (catalogo == null || !catalogo.Ativo)
                    throw new BusinessValidationException($"Serviço {linha.ServicoId} não encontrado ou inativo.");

                CalculadoraLinhaOrdemServico.AplicarCalculo(linha, catalogo);
            }

            CalculadoraLinhaOrdemServico.AcumularTotais(linhas, ordem);

            if (ordem.Status == StatusOrdemServico.Concluida && ordem.ValorTotal <= 0)
                throw new BusinessValidationException("Não é permitido concluir uma OS com valor total igual a zero.");

            if (ordem.Status == StatusOrdemServico.Concluida || ordem.Status == StatusOrdemServico.Cancelada)
            {
                if (!ordem.DataEncerramento.HasValue)
                    ordem.DataEncerramento = DateTime.UtcNow;
            }

            using (var conn = _connectionFactory.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        if (novoRegistro)
                        {
                            ordem.DataAbertura = DateTime.UtcNow;
                            if (string.IsNullOrWhiteSpace(ordem.Status))
                                ordem.Status = StatusOrdemServico.Aberta;

                            var temp = "TMP-" + Guid.NewGuid().ToString("N");
                            _ordens.InserirCabecalho(conn, tx, ordem, temp);

                            var numeroFinal = "OS-" + ordem.Id.ToString("D8");
                            _ordens.AtualizarNumero(conn, tx, ordem.Id, numeroFinal);
                            ordem.Numero = numeroFinal;

                            foreach (var linha in linhas)
                            {
                                linha.OrdemServicoId = ordem.Id;
                                linha.Id = 0;
                                _itens.Inserir(conn, tx, linha);
                            }

                            _historico.Registrar(conn, tx, ordem.Id, null, ordem.Status, usuario, "Abertura da OS");
                        }
                        else
                        {
                            var dbAntes = _ordens.ObterPorId(conn, tx, ordem.Id);
                            if (dbAntes == null)
                                throw new BusinessValidationException("Ordem de serviço não encontrada.");

                            if (dbAntes.Status == StatusOrdemServico.Concluida || dbAntes.Status == StatusOrdemServico.Cancelada)
                                throw new BusinessValidationException("Não é permitido alterar itens de uma OS concluída ou cancelada.");

                            if (ordem.Versao <= 0)
                                throw new BusinessValidationException("Versão inválida para controle de concorrência.");

                            if (dbAntes.Versao != ordem.Versao)
                                throw new ConcurrencyConflictException(nameof(OrdemServico), ordem.Id);

                            ordem.Numero = dbAntes.Numero;
                            ordem.CriadoEm = dbAntes.CriadoEm;
                            if (ordem.DataAbertura == default)
                                ordem.DataAbertura = dbAntes.DataAbertura;

                            _itens.ExcluirPorOrdem(conn, tx, ordem.Id);

                            foreach (var linha in linhas)
                            {
                                linha.OrdemServicoId = ordem.Id;
                                linha.Id = 0;
                                _itens.Inserir(conn, tx, linha);
                            }

                            _ordens.AtualizarCabecalho(conn, tx, ordem);

                            var statusAnt = string.IsNullOrEmpty(statusAnteriorParaHistorico) ? dbAntes.Status : statusAnteriorParaHistorico;
                            if (!string.Equals(statusAnt, ordem.Status, StringComparison.Ordinal))
                            {
                                _historico.Registrar(conn, tx, ordem.Id, statusAnt, ordem.Status, usuario, null);
                            }
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }

            Log.Information("Ordem de serviço {Id} / {Numero} persistida.", ordem.Id, ordem.Numero);
        }
    }
}
