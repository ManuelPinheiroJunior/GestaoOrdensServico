using System;

namespace GestaoOrdensServico.Exceptions
{
    public sealed class BusinessValidationException : Exception
    {
        public BusinessValidationException(string mensagem)
            : base(mensagem)
        {
        }
    }
}
