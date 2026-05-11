using System;
using System.Linq;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Services;

namespace GestaoOrdensServico.UI
{
    public sealed class ServicosListaForm : Form
    {
        private readonly ServicoService _service;
        private readonly TextBox _filtro;
        private readonly DataGridView _grid;
        private readonly NumericUpDown _pagina;
        private readonly Label _infoPaginas;
        private const int TamanhoPagina = 15;
        private PagedResult<Servico> _ultimaPagina;

        public ServicosListaForm(ServicoService service)
        {
            _service = service;

            Text = "Serviços";
            Width = 980;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true });
            _filtro = new TextBox { Width = 280 };
            top.Controls.Add(_filtro);

            var btnBuscar = new Button { Text = "Buscar" };
            btnBuscar.Click += (_, __) => CarregarPagina(1);
            top.Controls.Add(btnBuscar);

            var btnNovo = new Button { Text = "Novo" };
            btnNovo.Click += BtnNovoOnClick;
            top.Controls.Add(btnNovo);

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
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", Width = 120 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Descrição", DataPropertyName = "Descricao", Width = 320 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Valor unit.", DataPropertyName = "ValorUnitario", Width = 90 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Alíquota %", DataPropertyName = "AliquotaImposto", Width = 90 });
            _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Ativo", DataPropertyName = "Ativo", Width = 60 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Versão", DataPropertyName = "Versao", Width = 60 });

            Controls.Add(_grid);
            Controls.Add(top);

            CarregarPagina(1);
        }

        private void CarregarPagina(int pagina)
        {
            try
            {
                _ultimaPagina = _service.Listar(_filtro.Text, pagina, TamanhoPagina);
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

        private Servico ObterSelecionado()
        {
            return _grid.CurrentRow?.DataBoundItem as Servico;
        }

        private void BtnNovoOnClick(object sender, EventArgs e)
        {
            using (var f = new ServicoEditForm(null))
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _service.Salvar(f.Servico);
                    UiFeedback.MostrarSucesso(this, "Serviço gravado.");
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
                MessageBox.Show(this, "Selecione um serviço.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var atual = _service.Obter(sel.Id);
            using (var f = new ServicoEditForm(atual))
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _service.Salvar(f.Servico);
                    UiFeedback.MostrarSucesso(this, "Serviço atualizado.");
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
