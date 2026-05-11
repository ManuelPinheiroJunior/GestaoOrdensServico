using System;
using System.IO;
using Serilog;

namespace GestaoOrdensServico.Infra
{
    public static class SerilogBootstrap
    {
        private static readonly object Sync = new object();
        private static bool _configured;

        public static void Configure()
        {
            lock (Sync)
            {
                if (_configured)
                    return;

                var folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GestaoOrdensServico",
                    "Logs");

                // Garante diretório antes do primeiro flush do sink em arquivo (evita falha silenciosa).
                Directory.CreateDirectory(folder);

                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Debug()
                    .WriteTo.File(
                        Path.Combine(folder, "gestao-os-.txt"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 14)
                    .CreateLogger();

                _configured = true;
                Log.Information("Aplicação iniciada.");
            }
        }

        public static void Close()
        {
            Log.Information("Encerrando aplicação.");
            Log.CloseAndFlush();
        }
    }
}
