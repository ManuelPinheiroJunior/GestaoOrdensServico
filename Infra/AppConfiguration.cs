using System.Configuration;
using System;

namespace GestaoOrdensServico.Infra
{
    public static class AppConfiguration
    {
        public static string ObterConnectionString()
        {
            var env = Environment.GetEnvironmentVariable("GESTAOOS_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(env))
                return env;

            var cs = ConfigurationManager.ConnectionStrings["GestaoOS"];
            if (cs == null || string.IsNullOrWhiteSpace(cs.ConnectionString))
                throw new ConfigurationErrorsException("Connection string não configurada. Defina a variável de ambiente GESTAOOS_CONNECTION_STRING ou configure 'GestaoOS' no App.config.");

            return cs.ConnectionString;
        }
    }
}
