using System;
using System.Drawing;
using System.Windows.Forms;
using GestaoOrdensServico.Entities;
using GestaoOrdensServico.Services;

namespace GestaoOrdensServico.UI
{
    public sealed class ClienteEditForm : Form
    {
        private readonly ComboBox _tipo;
        private readonly MaskedTextBox _documento;
        private readonly TextBox _nome;
        private readonly TextBox _email;
        private readonly TextBox _telefone;
        private readonly TextBox _logradouro;
        private readonly TextBox _cidade;
        private readonly TextBox _uf;
        private readonly TextBox _cep;
        private readonly CheckBox _ativo;
        private readonly Label _dataCadastro;

        public Cliente Cliente { get; private set; }

        public ClienteEditForm(Cliente existente)
        {
            Text = existente == null ? "Novo cliente" : "Editar cliente";
            Width = 560;
            Height = 460;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            Cliente = existente ?? new Cliente { TipoDocumento = "CPF", Ativo = true, Versao = 1 };

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 14,
                Padding = new Padding(12)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int r = 0;
            void AddRow(string label, Control editor)
            {
                panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
                panel.Controls.Add(editor, 1, r);
                r++;
            }

            _tipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
            _tipo.Items.AddRange(new object[] { "CPF", "CNPJ" });
            _tipo.SelectedItem = Cliente.TipoDocumento;
            _tipo.SelectedIndexChanged += (_, __) => AtualizarMascaraDocumento();

            _documento = new MaskedTextBox { Width = 220 };
            _nome = new TextBox { Width = 360 };
            _email = new TextBox { Width = 360 };
            _telefone = new TextBox { Width = 200 };
            _logradouro = new TextBox { Width = 360 };
            _cidade = new TextBox { Width = 260 };
            _uf = new TextBox { Width = 60, MaxLength = 2 };
            _cep = new TextBox { Width = 120 };
            _ativo = new CheckBox { Text = "Ativo", Checked = Cliente.Ativo, AutoSize = true };
            _dataCadastro = new Label { AutoSize = true };

            AddRow("Tipo documento", _tipo);
            AddRow("Documento", _documento);
            AddRow("Nome / Razão social", _nome);
            AddRow("E-mail", _email);
            AddRow("Telefone", _telefone);
            AddRow("Logradouro", _logradouro);
            AddRow("Cidade", _cidade);
            AddRow("UF", _uf);
            AddRow("CEP", _cep);
            AddRow("Status", _ativo);
            AddRow("Data cadastro", _dataCadastro);

            if (existente != null)
            {
                _nome.Text = existente.NomeRazaoSocial;
                _email.Text = existente.Email;
                _telefone.Text = existente.Telefone;
                _logradouro.Text = existente.Logradouro;
                _cidade.Text = existente.Cidade;
                _uf.Text = existente.Uf;
                _cep.Text = existente.Cep;
                _documento.Text = DocumentoBrasil.FormatarExibicao(existente.TipoDocumento, existente.Documento);
                _ativo.Checked = existente.Ativo;
            }

            _dataCadastro.Text = existente == null ? "(novo)" : existente.DataCadastro.ToString("dd/MM/yyyy HH:mm");

            AtualizarMascaraDocumento();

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

        private void AtualizarMascaraDocumento()
        {
            var tipo = (_tipo.SelectedItem as string) ?? "CPF";
            _documento.Mask = tipo == "CPF" ? "000,000,000-00" : "00,000,000/0000-00";
        }

        private void BtnOkOnClick(object sender, EventArgs e)
        {
            try
            {
                Cliente.TipoDocumento = (_tipo.SelectedItem as string) ?? "CPF";
                Cliente.Documento = _documento.Text;
                Cliente.NomeRazaoSocial = _nome.Text?.Trim();
                Cliente.Email = string.IsNullOrWhiteSpace(_email.Text) ? null : _email.Text.Trim();
                Cliente.Telefone = string.IsNullOrWhiteSpace(_telefone.Text) ? null : _telefone.Text.Trim();
                Cliente.Logradouro = string.IsNullOrWhiteSpace(_logradouro.Text) ? null : _logradouro.Text.Trim();
                Cliente.Cidade = string.IsNullOrWhiteSpace(_cidade.Text) ? null : _cidade.Text.Trim();
                Cliente.Uf = string.IsNullOrWhiteSpace(_uf.Text) ? null : _uf.Text.Trim().ToUpperInvariant();
                Cliente.Cep = string.IsNullOrWhiteSpace(_cep.Text) ? null : _cep.Text.Trim();
                Cliente.Ativo = _ativo.Checked;

                var digitos = DocumentoBrasil.SomenteDigitos(Cliente.Documento);
                DocumentoBrasil.ValidarFormatoETipo(Cliente.TipoDocumento, digitos);
                Cliente.Documento = digitos;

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
