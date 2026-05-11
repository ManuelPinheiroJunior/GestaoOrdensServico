using System;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using Npgsql;
using Serilog;

namespace GestaoOrdensServico.Services
{
    public sealed class ClienteService
    {
        private readonly ConnectionFactory _connectionFactory;
        private readonly IClienteRepository _clientes;
        private readonly IAuditoriaRepository _auditoria;

        public ClienteService(ConnectionFactory connectionFactory, IClienteRepository clientes, IAuditoriaRepository auditoria)
        {
            _connectionFactory = connectionFactory;
            _clientes = clientes;
            _auditoria = auditoria;
        }

        public PagedResult<Cliente> Listar(string nome, string documento, bool? ativo, int pagina, int tamanhoPagina)
        {
            return _clientes.ListarPaginado(nome, documento, ativo, pagina, tamanhoPagina);
        }

        public Cliente Obter(int id)
        {
            return _clientes.ObterPorId(id);
        }

        public void Salvar(Cliente cliente)
        {
            if (cliente == null)
                throw new ArgumentNullException(nameof(cliente));

            var digitos = DocumentoBrasil.SomenteDigitos(cliente.Documento);
            DocumentoBrasil.ValidarFormatoETipo(cliente.TipoDocumento, digitos);
            cliente.Documento = digitos;

            if (string.IsNullOrWhiteSpace(cliente.NomeRazaoSocial))
                throw new BusinessValidationException("Nome / Razão Social é obrigatório.");

            using (var conn = _connectionFactory.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        if (_clientes.ExisteOutroComDocumento(conn, tx, cliente.Documento, cliente.Id > 0 ? cliente.Id : (int?)null))
                            throw new BusinessValidationException("Já existe outro cliente cadastrado com este CPF/CNPJ.");

                        var usuario = Environment.UserName;

                        if (cliente.Id <= 0)
                        {
                            _clientes.Inserir(conn, tx, cliente);
                            _auditoria.Registrar(conn, tx, nameof(Cliente), cliente.Id.ToString(), "INSERT", usuario, cliente);
                        }
                        else
                        {
                            var anterior = _clientes.ObterPorId(cliente.Id);
                            if (anterior == null)
                                throw new BusinessValidationException("Cliente não encontrado.");

                            _clientes.Atualizar(conn, tx, cliente);
                            _auditoria.Registrar(conn, tx, nameof(Cliente), cliente.Id.ToString(), "UPDATE", usuario, new { antes = anterior, depois = cliente });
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

            Log.Information("Cliente {Id} persistido.", cliente.Id);
        }

        public void Excluir(int id, int versaoEsperada)
        {
            using (var conn = _connectionFactory.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var atual = _clientes.ObterPorId(id);
                        if (atual == null)
                            throw new BusinessValidationException("Cliente não encontrado.");

                        _clientes.Excluir(conn, tx, id, versaoEsperada);
                        _auditoria.Registrar(conn, tx, nameof(Cliente), id.ToString(), "DELETE", Environment.UserName, atual);
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
