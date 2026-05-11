using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.Services;

namespace GestaoOrdensServico.UI
{
    public sealed class OrdemEditForm : Form
    {
        private readonly AppServices _app;
        private readonly ComboBox _cliente;
        private readonly ComboBox _status;
        private readonly DateTimePicker _abertura;
        private readonly TextBox _observacoes;
        private readonly Label _lblNumero;
        private readonly Label _lblVersao;
        private readonly DataGridView _grid;
        private readonly List<Servico> _servicos;

        public OrdemServico Cabecalho { get; private set; }
        public List<ItemOrdemServico> Itens { get; private set; }
        public string StatusAnteriorAoEditar { get; private set; }

        public OrdemEditForm(AppServices app, OrdemServico existente)
        {
            _app = app;
            _servicos = app.ServicoService.ListarAtivos().ToList();

            Text = existente == null ? "Nova ordem de serviço" : "Editar ordem de serviço";
            Width = 1060;
            Height = 620;
            StartPosition = FormStartPosition.CenterParent;

            var clientes = app.ClienteService.Listar(null, null, true, 1, 500).Items.ToList();
            if (clientes.Count == 0)
                throw new BusinessValidationException("Cadastre ao menos um cliente antes de criar uma OS.");

            if (_servicos.Count == 0)
                throw new BusinessValidationException("Cadastre ao menos um serviço ativo antes de criar uma OS.");

            Cabecalho = existente == null
                ? new OrdemServico
                {
                    Id = 0,
                    Numero = "(novo)",
                    Status = StatusOrdemServico.Aberta,
                    DataAbertura = DateTime.Now,
                    ClienteId = clientes[0].Id,
                    Versao = 1
                }
                : app.OrdemServicoService.ObterCabecalho(existente.Id);

            if (Cabecalho == null)
                throw new BusinessValidationException("Ordem de serviço não encontrada.");

            StatusAnteriorAoEditar = existente == null ? null : Cabecalho.Status;

            var topo = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 4,
                RowCount = 4,
                Padding = new Padding(12),
                Height = 150
            };
            topo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            topo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            topo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            topo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _lblNumero = new Label { AutoSize = true, Text = $"Número: {Cabecalho.Numero}" };
            _lblVersao = new Label { AutoSize = true, Text = $"Versão (concorrência OS): {Cabecalho.Versao}" };

            _cliente = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
            _cliente.DisplayMember = nameof(Cliente.NomeRazaoSocial);
            _cliente.ValueMember = nameof(Cliente.Id);
            _cliente.DataSource = clientes;
            _cliente.SelectedValue = Cabecalho.ClienteId;

            _status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            _status.Items.AddRange(StatusOrdemServico.Todos());
            _status.SelectedItem = Cabecalho.Status;
            _status.SelectedIndexChanged += (_, __) => AplicarRegrasEdicaoPorStatus();

            _abertura = new DateTimePicker { Width = 220, Format = DateTimePickerFormat.Short, ShowCheckBox = false };
            _abertura.Value = Cabecalho.DataAbertura;

            _observacoes = new TextBox { Width = 860, Multiline = true, Height = 44 };

            topo.Controls.Add(new Label { Text = "Cliente:", AutoSize = true }, 0, 0);
            topo.Controls.Add(_cliente, 1, 0);
            topo.Controls.Add(new Label { Text = "Status:", AutoSize = true }, 2, 0);
            topo.Controls.Add(_status, 3, 0);

            topo.Controls.Add(new Label { Text = "Abertura:", AutoSize = true }, 0, 1);
            topo.Controls.Add(_abertura, 1, 1);
            topo.Controls.Add(_lblNumero, 2, 1);
            topo.SetColumnSpan(_lblNumero, 2);

            topo.Controls.Add(new Label { Text = "Observações:", AutoSize = true }, 0, 2);
            topo.Controls.Add(_observacoes, 1, 2);
            topo.SetColumnSpan(_observacoes, 3);

            topo.Controls.Add(_lblVersao, 0, 3);
            topo.SetColumnSpan(_lblVersao, 4);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AutoGenerateColumns = false
            };

            var colServico = new DataGridViewComboBoxColumn
            {
                Name = "ServicoId",
                HeaderText = "Serviço",
                Width = 320,
                DisplayMember = nameof(Servico.Descricao),
                ValueMember = nameof(Servico.Id),
                DataSource = _servicos
            };

            _grid.Columns.Add(colServico);
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantidade", HeaderText = "Qtd", Width = 70 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "PercentualDesconto", HeaderText = "Desc. %", Width = 70 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ValorUnitario", HeaderText = "Vlr unit.", Width = 90 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SubtotalLiquido", HeaderText = "Subtotal", Width = 90, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ValorImposto", HeaderText = "Imposto", Width = 90, ReadOnly = true });

            _grid.CellEndEdit += GridOnCellEndEdit;
            _grid.DataError += (_, args) => { args.ThrowException = false; };

            var barraItens = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(12) };
            var btnAdd = new Button { Text = "Adicionar item" };
            btnAdd.Click += (_, __) => AdicionarLinha();
            var btnRem = new Button { Text = "Remover item" };
            btnRem.Click += (_, __) => RemoverLinhaSelecionada();
            barraItens.Controls.Add(btnAdd);
            barraItens.Controls.Add(btnRem);

            _observacoes.Text = Cabecalho.Observacoes;

            if (existente == null)
            {
                AdicionarLinha();
            }
            else
            {
                var linhas = app.OrdemServicoService.ObterItens(Cabecalho.Id);
                foreach (var it in linhas)
                    AdicionarLinha(it);
            }

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
            var btnCancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };
            var btnSalvar = new Button { Text = "Salvar (confirmar)" };
            btnSalvar.Click += BtnSalvarOnClick;
            rodape.Controls.Add(btnCancelar);
            rodape.Controls.Add(btnSalvar);

            Controls.Add(_grid);
            Controls.Add(barraItens);
            Controls.Add(topo);
            Controls.Add(rodape);

            CancelButton = btnCancelar;

            AplicarRegrasEdicaoPorStatus();
        }

        private void AplicarRegrasEdicaoPorStatus()
        {
            var status = (_status.SelectedItem as string) ?? Cabecalho.Status ?? StatusOrdemServico.Aberta;
            var bloqueado = status == StatusOrdemServico.Concluida || status == StatusOrdemServico.Cancelada;
            _grid.ReadOnly = bloqueado;
            _grid.AllowUserToAddRows = !bloqueado;
        }

        private void AdicionarLinha(ItemOrdemServico baseLinha = null)
        {
            var status = (_status.SelectedItem as string) ?? Cabecalho.Status ?? StatusOrdemServico.Aberta;
            if (status == StatusOrdemServico.Concluida || status == StatusOrdemServico.Cancelada)
                throw new BusinessValidationException("Não é permitido editar itens de uma OS concluída ou cancelada.");

            var linha = baseLinha ?? new ItemOrdemServico
            {
                ServicoId = _servicos[0].Id,
                Quantidade = 1,
                PercentualDesconto = 0,
                ValorUnitario = _servicos[0].ValorUnitario,
                AliquotaImposto = _servicos[0].AliquotaImposto
            };

            var catalogo = _app.ServicoService.Obter(linha.ServicoId) ?? _servicos[0];
            CalculadoraLinhaOrdemServico.AplicarCalculo(linha, catalogo);

            var idx = _grid.Rows.Add();
            var row = _grid.Rows[idx];
            row.Cells["ServicoId"].Value = linha.ServicoId;
            row.Cells["Quantidade"].Value = linha.Quantidade.ToString(CultureInfo.CurrentCulture);
            row.Cells["PercentualDesconto"].Value = linha.PercentualDesconto.ToString(CultureInfo.CurrentCulture);
            row.Cells["ValorUnitario"].Value = linha.ValorUnitario.ToString(CultureInfo.CurrentCulture);
            row.Cells["SubtotalLiquido"].Value = linha.SubtotalLiquido.ToString(CultureInfo.CurrentCulture);
            row.Cells["ValorImposto"].Value = linha.ValorImposto.ToString(CultureInfo.CurrentCulture);
        }

        private void RemoverLinhaSelecionada()
        {
            var status = (_status.SelectedItem as string) ?? Cabecalho.Status ?? StatusOrdemServico.Aberta;
            if (status == StatusOrdemServico.Concluida || status == StatusOrdemServico.Cancelada)
                throw new BusinessValidationException("Não é permitido editar itens de uma OS concluída ou cancelada.");

            if (_grid.CurrentRow == null)
                return;

            _grid.Rows.Remove(_grid.CurrentRow);
        }

        private void GridOnCellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            var status = (_status.SelectedItem as string) ?? Cabecalho.Status ?? StatusOrdemServico.Aberta;
            if (status == StatusOrdemServico.Concluida || status == StatusOrdemServico.Cancelada)
                return;

            RecalcularLinha(e.RowIndex);
        }

        private void RecalcularLinha(int rowIndex)
        {
            var row = _grid.Rows[rowIndex];
            var item = new ItemOrdemServico();

            try
            {
                item.ServicoId = Convert.ToInt32(row.Cells["ServicoId"].Value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return;
            }

            decimal.TryParse(Convert.ToString(row.Cells["Quantidade"].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var qtd);
            decimal.TryParse(Convert.ToString(row.Cells["PercentualDesconto"].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var desc);
            decimal.TryParse(Convert.ToString(row.Cells["ValorUnitario"].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var vlr);

            item.Quantidade = qtd <= 0 ? 1 : qtd;
            item.PercentualDesconto = desc;
            item.ValorUnitario = vlr;

            var catalogo = _app.ServicoService.Obter(item.ServicoId);
            if (catalogo == null)
                return;

            CalculadoraLinhaOrdemServico.AplicarCalculo(item, catalogo);

            row.Cells["Quantidade"].Value = item.Quantidade.ToString(CultureInfo.CurrentCulture);
            row.Cells["PercentualDesconto"].Value = item.PercentualDesconto.ToString(CultureInfo.CurrentCulture);
            row.Cells["ValorUnitario"].Value = item.ValorUnitario.ToString(CultureInfo.CurrentCulture);
            row.Cells["SubtotalLiquido"].Value = item.SubtotalLiquido.ToString(CultureInfo.CurrentCulture);
            row.Cells["ValorImposto"].Value = item.ValorImposto.ToString(CultureInfo.CurrentCulture);
        }

        private void BtnSalvarOnClick(object sender, EventArgs e)
        {
            try
            {
                Cabecalho.ClienteId = (int)_cliente.SelectedValue;
                Cabecalho.Status = (_status.SelectedItem as string) ?? StatusOrdemServico.Aberta;
                Cabecalho.DataAbertura = _abertura.Value;
                Cabecalho.Observacoes = string.IsNullOrWhiteSpace(_observacoes.Text) ? null : _observacoes.Text.Trim();

                var lista = new List<ItemOrdemServico>();

                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.IsNewRow)
                        continue;

                    if (!TryMontarItem(row, out var item))
                        continue;

                    lista.Add(item);
                }

                if (lista.Count == 0)
                    throw new BusinessValidationException("Informe ao menos um item válido.");

                foreach (var it in lista)
                {
                    var cat = _app.ServicoService.Obter(it.ServicoId);
                    if (cat == null || !cat.Ativo)
                        throw new BusinessValidationException("Existem itens com serviço inválido ou inativo.");

                    CalculadoraLinhaOrdemServico.AplicarCalculo(it, cat);
                }

                CalculadoraLinhaOrdemServico.AcumularTotais(lista, Cabecalho);

                if (Cabecalho.Status == StatusOrdemServico.Concluida && Cabecalho.ValorTotal <= 0)
                    throw new BusinessValidationException("Não é permitido concluir uma OS com valor total igual a zero.");

                Itens = lista;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                UiFeedback.MostrarErro(this, ex);
            }
        }

        private bool TryMontarItem(DataGridViewRow row, out ItemOrdemServico item)
        {
            item = new ItemOrdemServico();

            try
            {
                item.ServicoId = Convert.ToInt32(row.Cells["ServicoId"].Value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return false;
            }

            if (item.ServicoId <= 0)
                return false;

            decimal.TryParse(Convert.ToString(row.Cells["Quantidade"].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var qtd);
            decimal.TryParse(Convert.ToString(row.Cells["PercentualDesconto"].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var desc);
            decimal.TryParse(Convert.ToString(row.Cells["ValorUnitario"].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var vlr);

            item.Quantidade = qtd;
            item.PercentualDesconto = desc;
            item.ValorUnitario = vlr;

            var catalogo = _app.ServicoService.Obter(item.ServicoId);
            if (catalogo == null)
                return false;

            CalculadoraLinhaOrdemServico.AplicarCalculo(item, catalogo);
            return true;
        }
    }
}
