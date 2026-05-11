using System;
using System.Windows.Forms;
using GestaoOrdensServico.Infra;

namespace GestaoOrdensServico.UI
{
    public sealed class MainForm : Form
    {
        private readonly AppServices _app;

        public MainForm()
        {
            var cs = AppConfiguration.ObterConnectionString();
            _app = new AppServices(cs);

            Text = "Gestão de Ordens de Serviço";
            Width = 820;
            Height = 560;
            StartPosition = FormStartPosition.CenterScreen;

            var menu = new MenuStrip();
            var mCad = new ToolStripMenuItem("Cadastros");
            mCad.DropDownItems.Add("Clientes", null, (_, __) => AbrirListaClientes());
            mCad.DropDownItems.Add("Serviços", null, (_, __) => AbrirListaServicos());

            var mOs = new ToolStripMenuItem("Ordens de Serviço");
            mOs.DropDownItems.Add("Listar / editar", null, (_, __) => AbrirListaOrdens());

            var mRel = new ToolStripMenuItem("Relatórios");
            mRel.DropDownItems.Add("OS por cliente (RDLC)", null, (_, __) => AbrirRelatorio());

            menu.Items.Add(mCad);
            menu.Items.Add(mOs);
            menu.Items.Add(mRel);

            MainMenuStrip = menu;
            Controls.Add(menu);

            var lbl = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Font = new System.Drawing.Font("Segoe UI", 11f),
                Text = "Use o menu superior para navegar."
            };
            Controls.Add(lbl);
        }

        private void AbrirListaClientes()
        {
            using (var f = new ClientesListaForm(_app.ClienteService))
                f.ShowDialog(this);
        }

        private void AbrirListaServicos()
        {
            using (var f = new ServicosListaForm(_app.ServicoService))
                f.ShowDialog(this);
        }

        private void AbrirListaOrdens()
        {
            using (var f = new OrdensListaForm(_app))
                f.ShowDialog(this);
        }

        private void AbrirRelatorio()
        {
            using (var f = new RelatorioForm(_app))
                f.ShowDialog(this);
        }
    }
}
