using System;
using System.Globalization;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Exceptions;

namespace GestaoOrdensServico.UI
{
    public sealed class ServicoEditForm : Form
    {
        private readonly TextBox _codigo;
        private readonly TextBox _descricao;
        private readonly TextBox _valor;
        private readonly TextBox _aliquota;
        private readonly CheckBox _ativo;

        public Servico Servico { get; private set; }

        public ServicoEditForm(Servico existente)
        {
            Text = existente == null ? "Novo serviço" : "Editar serviço";
            Width = 560;
            Height = 320;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            Servico = existente ?? new Servico { Ativo = true, Versao = 1 };

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(12)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _codigo = new TextBox { Width = 220 };
            _descricao = new TextBox { Width = 360 };
            _valor = new TextBox { Width = 140 };
            _aliquota = new TextBox { Width = 140 };
            _ativo = new CheckBox { Text = "Ativo", Checked = Servico.Ativo };

            int r = 0;
            void Add(string label, Control c)
            {
                panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
                panel.Controls.Add(c, 1, r);
                r++;
            }

            Add("Código", _codigo);
            Add("Descrição", _descricao);
            Add("Valor unitário", _valor);
            Add("Alíquota imposto (%)", _aliquota);
            Add("Situação", _ativo);

            if (existente != null)
            {
                _codigo.Text = existente.Codigo;
                _descricao.Text = existente.Descricao;
                _valor.Text = existente.ValorUnitario.ToString(CultureInfo.CurrentCulture);
                _aliquota.Text = existente.AliquotaImposto.ToString(CultureInfo.CurrentCulture);
                _ativo.Checked = existente.Ativo;
            }

            var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
            var btnCancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };
            var btnOk = new Button { Text = "Salvar" };
            btnOk.Click += BtnOkOnClick;
            botoes.Controls.Add(btnCancelar);
            botoes.Controls.Add(btnOk);

            Controls.Add(panel);
            Controls.Add(botoes);
            CancelButton = btnCancelar;
        }

        private void BtnOkOnClick(object sender, EventArgs e)
        {
            try
            {
                if (!decimal.TryParse(_valor.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var valorUnit) ||
                    !decimal.TryParse(_aliquota.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var aliq))
                    throw new BusinessValidationException("Valor unitário e alíquota devem ser numéricos.");

                Servico.Codigo = _codigo.Text?.Trim();
                Servico.Descricao = _descricao.Text?.Trim();
                Servico.ValorUnitario = valorUnit;
                Servico.AliquotaImposto = aliq;
                Servico.Ativo = _ativo.Checked;

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                UiFeedback.MostrarErro(this, ex);
            }
        }
    }
}
