using System;
using System.Linq;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Services;

namespace GestaoOrdensServico.UI
{
    public sealed class ClientesListaForm : Form
    {
        private readonly ClienteService _service;
        private readonly TextBox _filtroNome;
        private readonly TextBox _filtroDocumento;
        private readonly ComboBox _filtroAtivo;
        private readonly DataGridView _grid;
        private readonly NumericUpDown _pagina;
        private readonly Label _infoPaginas;
        private readonly Button _btnBuscar;
        private readonly Button _btnNovo;
        private readonly Button _btnEditar;
        private readonly Button _btnExcluir;
        private const int TamanhoPagina = 15;
        private PagedResult<Cliente> _ultimaPagina;

        public ClientesListaForm(ClienteService service)
        {
            _service = service;

            Text = "Clientes";
            Width = 980;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.Add(new Label { Text = "Nome:", AutoSize = true, Anchor = AnchorStyles.Left });
            _filtroNome = new TextBox { Width = 220 };
            top.Controls.Add(_filtroNome);

            top.Controls.Add(new Label { Text = "Documento:", AutoSize = true, Anchor = AnchorStyles.Left });
            _filtroDocumento = new TextBox { Width = 160 };
            top.Controls.Add(_filtroDocumento);

            top.Controls.Add(new Label { Text = "Ativo:", AutoSize = true, Anchor = AnchorStyles.Left });
            _filtroAtivo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
            _filtroAtivo.Items.AddRange(new object[] { "Todos", "Ativos", "Inativos" });
            _filtroAtivo.SelectedIndex = 1;
            top.Controls.Add(_filtroAtivo);

            _btnBuscar = new Button { Text = "Buscar" };
            _btnBuscar.Click += (_, __) => CarregarPagina(1);
            top.Controls.Add(_btnBuscar);

            _btnNovo = new Button { Text = "Novo" };
            _btnNovo.Click += BtnNovoOnClick;
            top.Controls.Add(_btnNovo);

            _btnEditar = new Button { Text = "Editar" };
            _btnEditar.Click += BtnEditarOnClick;
            top.Controls.Add(_btnEditar);

            _btnExcluir = new Button { Text = "Excluir" };
            _btnExcluir.Click += BtnExcluirOnClick;
            top.Controls.Add(_btnExcluir);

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
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "TipoDocumento", Width = 60 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Documento", DataPropertyName = "Documento", Width = 160 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nome / Razão", DataPropertyName = "NomeRazaoSocial", Width = 260 });
            _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Ativo", DataPropertyName = "Ativo", Width = 55 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Versão", DataPropertyName = "Versao", Width = 60 });

            Controls.Add(_grid);
            Controls.Add(top);

            CarregarPagina(1);
        }

        private void CarregarPagina(int pagina)
        {
            try
            {
                bool? ativo = null;
                if (_filtroAtivo.SelectedIndex == 1)
                    ativo = true;
                else if (_filtroAtivo.SelectedIndex == 2)
                    ativo = false;

                _ultimaPagina = _service.Listar(_filtroNome.Text, _filtroDocumento.Text, ativo, pagina, TamanhoPagina);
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

        private Cliente ObterSelecionado()
        {
            if (_grid.CurrentRow?.DataBoundItem is Cliente c)
                return c;

            return null;
        }

        private void BtnNovoOnClick(object sender, EventArgs e)
        {
            using (var f = new ClienteEditForm(null))
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _service.Salvar(f.Cliente);
                    UiFeedback.MostrarSucesso(this, "Cliente gravado.");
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
                MessageBox.Show(this, "Selecione um cliente.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var atual = _service.Obter(sel.Id);
            using (var f = new ClienteEditForm(atual))
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    _service.Salvar(f.Cliente);
                    UiFeedback.MostrarSucesso(this, "Cliente atualizado.");
                    CarregarPagina((int)_pagina.Value);
                }
                catch (Exception ex)
                {
                    UiFeedback.MostrarErro(this, ex);
                }
            }
        }

        private void BtnExcluirOnClick(object sender, EventArgs e)
        {
            var sel = ObterSelecionado();
            if (sel == null)
            {
                MessageBox.Show(this, "Selecione um cliente.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, "Confirma exclusão do cliente?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _service.Excluir(sel.Id, sel.Versao);
                UiFeedback.MostrarSucesso(this, "Cliente excluído.");
                CarregarPagina((int)_pagina.Value);
            }
            catch (Exception ex)
            {
                UiFeedback.MostrarErro(this, ex);
            }
        }
    }
}
