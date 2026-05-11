using System;
using System.Collections.Generic;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using Serilog;

namespace GestaoOrdensServico.Services
{
    public sealed class ServicoService
    {
        private readonly ConnectionFactory _connectionFactory;
        private readonly IServicoRepository _servicos;
        private readonly IAuditoriaRepository _auditoria;

        public ServicoService(ConnectionFactory connectionFactory, IServicoRepository servicos, IAuditoriaRepository auditoria)
        {
            _connectionFactory = connectionFactory;
            _servicos = servicos;
            _auditoria = auditoria;
        }

        public PagedResult<Servico> Listar(string filtro, int pagina, int tamanhoPagina)
        {
            return _servicos.ListarPaginado(filtro, pagina, tamanhoPagina);
        }

        public Servico Obter(int id)
        {
            return _servicos.ObterPorId(id);
        }

        public IReadOnlyList<Servico> ListarAtivos()
        {
            return _servicos.ListarAtivos();
        }

        public void Salvar(Servico servico)
        {
            if (servico == null)
                throw new ArgumentNullException(nameof(servico));

            if (string.IsNullOrWhiteSpace(servico.Codigo))
                throw new BusinessValidationException("Código do serviço é obrigatório.");

            if (string.IsNullOrWhiteSpace(servico.Descricao))
                throw new BusinessValidationException("Descrição é obrigatória.");

            if (servico.ValorUnitario <= 0)
                throw new BusinessValidationException("Valor unitário deve ser maior que zero.");

            if (servico.AliquotaImposto < 0 || servico.AliquotaImposto > 100)
                throw new BusinessValidationException("Alíquota de imposto deve estar entre 0 e 100.");

            using (var conn = _connectionFactory.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var usuario = Environment.UserName;

                        if (servico.Id <= 0)
                        {
                            _servicos.Inserir(conn, tx, servico);
                            _auditoria.Registrar(conn, tx, nameof(Servico), servico.Id.ToString(), "INSERT", usuario, servico);
                        }
                        else
                        {
                            var anterior = _servicos.ObterPorId(servico.Id);
                            if (anterior == null)
                                throw new BusinessValidationException("Serviço não encontrado.");

                            _servicos.Atualizar(conn, tx, servico);
                            _auditoria.Registrar(conn, tx, nameof(Servico), servico.Id.ToString(), "UPDATE", usuario, new { antes = anterior, depois = servico });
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

            Log.Information("Serviço {Id} persistido.", servico.Id);
        }
    }
}
