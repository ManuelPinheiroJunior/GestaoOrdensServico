using System;

namespace GestaoOrdensServico.Exceptions
{
    public sealed class ConcurrencyConflictException : Exception
    {
        public ConcurrencyConflictException(string mensagem)
            : base(mensagem)
        {
        }

        public ConcurrencyConflictException(string entidade, object id)
            : base($"Registro de '{entidade}' (id={id}) foi alterado por outro usuário. Recarregue os dados e tente novamente.")
        {
            Entidade = entidade;
            EntidadeId = id;
        }

        public string Entidade { get; }
        public object EntidadeId { get; }
    }
}
