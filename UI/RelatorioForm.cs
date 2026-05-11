using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Repositories.Interfaces;
using GestaoOrdensServico.Services;
using Microsoft.Reporting.WinForms;

namespace GestaoOrdensServico.UI
{
    public sealed class RelatorioForm : Form
    {
        private readonly IRelatorioRepository _repo;
        private readonly ClienteService _clientes;

        private readonly DateTimePicker _de;
        private readonly DateTimePicker _ate;
        private readonly ComboBox _cliente;
        private readonly ComboBox _status;
        private readonly ReportViewer _viewer;

        public RelatorioForm(AppServices app)
        {
            _repo = app.Relatorio;
            _clientes = app.ClienteService;

            Text = "Relatório — OS por cliente (RDLC)";
            Width = 1040;
            Height = 740;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };

            top.Controls.Add(new Label { Text = "De:", AutoSize = true, Anchor = AnchorStyles.Left });
            _de = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, ShowCheckBox = true };
            top.Controls.Add(_de);

            top.Controls.Add(new Label { Text = "Até:", AutoSize = true, Anchor = AnchorStyles.Left });
            _ate = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, ShowCheckBox = true };
            top.Controls.Add(_ate);

            top.Controls.Add(new Label { Text = "Cliente:", AutoSize = true, Anchor = AnchorStyles.Left });
            _cliente = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
            top.Controls.Add(_cliente);

            top.Controls.Add(new Label { Text = "Status:", AutoSize = true, Anchor = AnchorStyles.Left });
            _status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
            _status.Items.AddRange(new object[] { "Todos", StatusOrdemServico.Aberta, StatusOrdemServico.EmAndamento, StatusOrdemServico.Concluida, StatusOrdemServico.Cancelada });
            _status.SelectedIndex = 0;
            top.Controls.Add(_status);

            var btnAplicar = new Button { Text = "Aplicar filtros" };
            btnAplicar.Click += (_, __) => Carregar();
            top.Controls.Add(btnAplicar);

            var btnPdf = new Button { Text = "Exportar PDF" };
            btnPdf.Click += (_, __) => ExportarPdf();
            top.Controls.Add(btnPdf);

            _viewer = new ReportViewer { Dock = DockStyle.Fill };

            Controls.Add(_viewer);
            Controls.Add(top);

            Load += (_, __) =>
            {
                CarregarComboClientes();
                Carregar();
            };
        }

        private void CarregarComboClientes()
        {
            var lista = _clientes.Listar(null, null, null, 1, 2000).Items.ToList();
            lista.Insert(0, new Cliente { Id = 0, NomeRazaoSocial = "Todos" });

            _cliente.DisplayMember = nameof(Cliente.NomeRazaoSocial);
            _cliente.ValueMember = nameof(Cliente.Id);
            _cliente.DataSource = lista;
        }

        private void Carregar()
        {
            try
            {
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports", "RelatorioOS.rdlc");
                if (!File.Exists(path))
                {
                    MessageBox.Show(this, $"Arquivo não encontrado: {path}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DateTime? de = _de.Checked ? _de.Value.Date : (DateTime?)null;
                DateTime? ate = _ate.Checked ? _ate.Value.Date : (DateTime?)null;
                int? clienteId = null;
                if (_cliente.SelectedValue is int cid && cid > 0)
                    clienteId = cid;

                var status = _status.SelectedIndex <= 0 ? null : (_status.SelectedItem as string);

                var dados = _repo.ListarProjecaoRelatorio(de, ate, clienteId, status);

                _viewer.ProcessingMode = ProcessingMode.Local;
                _viewer.LocalReport.ReportPath = path;
                _viewer.LocalReport.DataSources.Clear();
                _viewer.LocalReport.DataSources.Add(new ReportDataSource("DataSet1", dados));
                _viewer.RefreshReport();
            }
            catch (Exception ex)
            {
                UiFeedback.MostrarErro(this, ex);
            }
        }

        private void ExportarPdf()
        {
            try
            {
                var bytes = _viewer.LocalReport.Render("PDF");
                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "PDF (*.pdf)|*.pdf";
                    sfd.FileName = "RelatorioOS.pdf";
                    if (sfd.ShowDialog(this) != DialogResult.OK)
                        return;

                    File.WriteAllBytes(sfd.FileName, bytes);
                    MessageBox.Show(this, "PDF exportado com sucesso.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                UiFeedback.MostrarErro(this, ex);
            }
        }
    }
}
