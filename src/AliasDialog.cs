using System;
using System.Drawing;
using System.Windows.Forms;

namespace SerialInfo
{
    internal sealed class AliasDialog : Form
    {
        private readonly UiFonts _fonts;
        private readonly float _scale;
        private readonly TextBox _input;

        public string Alias { get; private set; }

        public AliasDialog(SerialPortInfo info, string currentAlias)
        {
            _scale = UiTheme.GetSystemScale();
            _fonts = new UiFonts();

            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            ClientSize = new Size(Sc(380), Sc(190));
            Font = _fonts.Subtitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "设置串口别名";
            TopMost = true;

            Label heading = new Label();
            heading.AutoSize = false;
            heading.BackColor = Color.Transparent;
            heading.Font = _fonts.CardPort;
            heading.ForeColor = UiTheme.TextPrimary;
            heading.Text = "为 " + info.PortName + " 设置别名";
            heading.SetBounds(Sc(24), Sc(18), Sc(332), Sc(26));
            Controls.Add(heading);

            Label hint = new Label();
            hint.AutoSize = false;
            hint.BackColor = Color.Transparent;
            hint.Font = _fonts.Footer;
            hint.ForeColor = UiTheme.TextMuted;
            hint.Text = "例如：机械臂、温控器、传感器 A";
            hint.SetBounds(Sc(24), Sc(44), Sc(332), Sc(20));
            Controls.Add(hint);

            _input = new TextBox();
            _input.BorderStyle = BorderStyle.FixedSingle;
            _input.Font = _fonts.Search;
            _input.ForeColor = UiTheme.TextPrimary;
            _input.MaxLength = AliasStore.MaxAliasLength;
            _input.Text = currentAlias ?? string.Empty;
            _input.SetBounds(Sc(24), Sc(76), Sc(332), Sc(28));
            Controls.Add(_input);

            Label clearHint = new Label();
            clearHint.AutoSize = false;
            clearHint.BackColor = Color.Transparent;
            clearHint.Font = _fonts.Footer;
            clearHint.ForeColor = UiTheme.TextMuted;
            clearHint.Text = "留空保存可清除已有别名";
            clearHint.SetBounds(Sc(24), Sc(108), Sc(332), Sc(20));
            Controls.Add(clearHint);

            Button cancelButton = new Button();
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.FlatStyle = FlatStyle.System;
            cancelButton.Font = _fonts.Subtitle;
            cancelButton.Text = "取消";
            cancelButton.SetBounds(Sc(180), Sc(143), Sc(82), Sc(30));
            Controls.Add(cancelButton);

            Button saveButton = new Button();
            saveButton.DialogResult = DialogResult.OK;
            saveButton.FlatStyle = FlatStyle.System;
            saveButton.Font = _fonts.Subtitle;
            saveButton.Text = "保存";
            saveButton.SetBounds(Sc(274), Sc(143), Sc(82), Sc(30));
            saveButton.Click += delegate
            {
                Alias = (_input.Text ?? string.Empty).Trim();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(saveButton);

            AcceptButton = saveButton;
            CancelButton = cancelButton;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _input.Focus();
            _input.SelectAll();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fonts.Dispose();
            }
            base.Dispose(disposing);
        }

        private int Sc(float value)
        {
            return (int)Math.Round(value * _scale);
        }
    }
}