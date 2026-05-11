using System;
using System.Linq;
using GestaoOrdensServico.Exceptions;

namespace GestaoOrdensServico.Services
{
    public static class DocumentoBrasil
    {
        public static string SomenteDigitos(string entrada)
        {
            if (string.IsNullOrWhiteSpace(entrada))
                return string.Empty;

            return new string(entrada.Where(char.IsDigit).ToArray());
        }

        public static void ValidarFormatoETipo(string tipoDocumento, string documentoDigitos)
        {
            if (tipoDocumento != "CPF" && tipoDocumento != "CNPJ")
                throw new BusinessValidationException("Tipo de documento deve ser CPF ou CNPJ.");

            if (tipoDocumento == "CPF")
            {
                if (documentoDigitos.Length != 11)
                    throw new BusinessValidationException("CPF deve conter 11 dígitos.");

                if (!ValidarCpf(documentoDigitos))
                    throw new BusinessValidationException("CPF inválido (dígitos verificadores).");
            }
            else
            {
                if (documentoDigitos.Length != 14)
                    throw new BusinessValidationException("CNPJ deve conter 14 dígitos.");

                if (!ValidarCnpj(documentoDigitos))
                    throw new BusinessValidationException("CNPJ inválido (dígitos verificadores).");
            }
        }

        private static bool ValidarCpf(string cpf)
        {
            if (cpf.Length != 11 || cpf.Distinct().Count() == 1)
                return false;

            var numeros = cpf.Select(c => c - '0').ToArray();

            var soma1 = 0;
            for (var i = 0; i < 9; i++)
                soma1 += numeros[i] * (10 - i);

            var resto1 = soma1 % 11;
            var dig1 = resto1 < 2 ? 0 : 11 - resto1;
            if (dig1 != numeros[9])
                return false;

            var soma2 = 0;
            for (var i = 0; i < 10; i++)
                soma2 += numeros[i] * (11 - i);

            var resto2 = soma2 % 11;
            var dig2 = resto2 < 2 ? 0 : 11 - resto2;
            return dig2 == numeros[10];
        }

        private static bool ValidarCnpj(string cnpj)
        {
            if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1)
                return false;

            int[] multiplicador1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] multiplicador2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

            var numeros = cnpj.Select(c => c - '0').ToArray();

            var soma1 = 0;
            for (var i = 0; i < 12; i++)
                soma1 += numeros[i] * multiplicador1[i];

            var resto1 = soma1 % 11;
            var dig1 = resto1 < 2 ? 0 : 11 - resto1;
            if (dig1 != numeros[12])
                return false;

            var soma2 = 0;
            for (var i = 0; i < 13; i++)
                soma2 += numeros[i] * multiplicador2[i];

            var resto2 = soma2 % 11;
            var dig2 = resto2 < 2 ? 0 : 11 - resto2;
            return dig2 == numeros[13];
        }

        public static string FormatarExibicao(string tipoDocumento, string digitos)
        {
            if (string.IsNullOrEmpty(digitos))
                return string.Empty;

            if (tipoDocumento == "CPF" && digitos.Length == 11)
                return $"{digitos.Substring(0, 3)}.{digitos.Substring(3, 3)}.{digitos.Substring(6, 3)}-{digitos.Substring(9, 2)}";

            if (tipoDocumento == "CNPJ" && digitos.Length == 14)
                return $"{digitos.Substring(0, 2)}.{digitos.Substring(2, 3)}.{digitos.Substring(5, 3)}/{digitos.Substring(8, 4)}-{digitos.Substring(12, 2)}";

            return digitos;
        }
    }
}
