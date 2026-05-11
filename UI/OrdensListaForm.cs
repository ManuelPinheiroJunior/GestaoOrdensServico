using System;
using System.Linq;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Infra;

namespace GestaoOrdensServico.UI
{
    public sealed class OrdensListaForm : Form
    {
        private readonly AppServices _app;
        private readonly TextBox _filtro;
        private readonly DataGridView _grid;
        private readonly NumericUpDown _pagina;
        private readonly Label _infoPaginas;
        private const int TamanhoPagina = 15;
        private PagedResult<OrdemServico> _ultimaPagina;

        public OrdensListaForm(AppServices app)
        {
            _app = app;

            Text = "Ordens de serviço";
            Width = 1080;
            Height = 580;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true });
            _filtro = new TextBox { Width = 280 };
            top.Controls.Add(_filtro);

            var btnBuscar = new Button { Text = "Buscar" };
            btnBuscar.Click += (_, __) => CarregarPagina(1);
            top.Controls.Add(btnBuscar);

            var btnNova = new Button { Text = "Nova OS" };
            btnNova.Click += BtnNovaOnClick;
            top.Controls.Add(btnNova);

            var btnEditar = new Button { Text = "Editar" };
            btnEditar.Click += BtnEditarOnClick;
            top.Controls.Add(btnEditar);

            top.Controls.Add(new Label { Text = "Página:", AutoSize = true });
            _pagina = new NumericUpDown { Minimum = 1, Maximum = 1_000_000, Value = 1, Width = 70 };
            _pagina.ValueChanged += (_, __) => CarregarPagina((int)_pagina.Value);
            top.Controls.Add(_pagina);

            _infoPaginas = new Label { AutoSize = true, Text = "" };
            top.Controls.Add(_infoPaginas);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Id", DataPropertyName = "Id", Width = 50 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Número", DataPropertyName = "Numero", Width = 120 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cliente", DataPropertyName = "ClienteNome", Width = 240 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Abertura", DataPropertyName = "DataAbertura", Width = 140 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", Width = 110 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "ValorTotal", Width = 90 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Versão", DataPropertyName = "Versao", Width = 60 });

            Controls.Add(_grid);
            Controls.Add(top);

            CarregarPagina(1);
        }

        private void CarregarPagina(int pagina)
        {
            try
            {
                _ultimaPagina = _app.OrdemServicoService.Listar(_filtro.Text, pagina, TamanhoPagina);
                _grid.DataSource = _ultimaPagina.Items.ToList();

                var totalPaginas = _ultimaPagina.TotalCount <= 0
                    ? 1
                    : (int)Math.Ceiling(_ultimaPagina.TotalCount / (double)TamanhoPagina);

                _pagina.Maximum = Math.Max(1, totalPaginas);
                if (pagina > _pagina.Maximum)
                    pagina = (int)_pagina.Maximum;

                _pagina.Value = pagina;

                _infoPaginas.Text = $"Total: {_ultimaPagina.TotalCount} — Página {pagina}/{totalPaginas}";
            }
            catch (Exception ex)
            {
                UiFeedback.MostrarErro(this, ex);
            }
        }

        private OrdemServico ObterSelecionado()
        {
            return _grid.CurrentRow?.DataBoundItem as OrdemServico;
        }

        private void BtnNovaOnClick(object sender, EventArgs e)
        {
            using (var f = new OrdemEditForm(_app, null))
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _app.OrdemServicoService.Salvar(f.Cabecalho, f.Itens, null);
                    UiFeedback.MostrarSucesso(this, "Ordem de serviço criada.");
                    CarregarPagina(1);
                }
                catch (Exception ex)
                {
                    UiFeedback.MostrarErro(this, ex);
                }
            }
        }

        private void BtnEditarOnClick(object sender, EventArgs e)
        {
            var sel = ObterSelecionado();
            if (sel == null)
            {
                MessageBox.Show(this, "Selecione uma OS.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var cab = _app.OrdemServicoService.ObterCabecalho(sel.Id);
            using (var f = new OrdemEditForm(_app, cab))
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _app.OrdemServicoService.Salvar(f.Cabecalho, f.Itens, f.StatusAnteriorAoEditar);
                    UiFeedback.MostrarSucesso(this, "Ordem de serviço atualizada.");
                    CarregarPagina((int)_pagina.Value);
                }
                catch (Exception ex)
                {
                    UiFeedback.MostrarErro(this, ex);
                }
            }
        }
    }
}
