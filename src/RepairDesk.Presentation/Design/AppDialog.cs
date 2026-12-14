using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Design;

internal abstract class AppDialog : AppForm
{
    private readonly Button _primary;
    private readonly TableLayoutPanel _footer;
    private readonly Button _cancel = Buttons.Default(Strings.Cancel);
    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TableLayoutPanel _body = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1, ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
        Padding = new Padding(Theme.Space.Xl),
    };
    private readonly Label _alert = new()
    {
        AutoSize = true, Dock = DockStyle.Fill, Visible = false, UseMnemonic = false,
        BackColor = Theme.Colors.ErrorTint, ForeColor = Theme.Colors.Error,
        Padding = new Padding(Theme.Space.Md), Margin = new Padding(0, 0, 0, Theme.Space.Lg),
    };
    private readonly int _width;
    private bool _busy;

    protected AppDialog(string title, string verb, int width = Theme.Sizes.DialogMedium, bool confirm = false, bool danger = false)
    {
        Text = title;
        _width = width;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Colors.Surface;
        _primary = Buttons.Primary(verb);
        if (danger)
        {
            _primary.Type = AntdUI.TTypeMini.Error;
            _primary.BackColor = Theme.Colors.Error;
        }
        _primary.Anchor = _cancel.Anchor = AnchorStyles.None;
        _footer = ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Xxl,
            new Panel { Dock = DockStyle.Fill }, _primary, _cancel);
        _footer.Dock = DockStyle.Bottom;
        _footer.Padding = new Padding(Theme.Space.Lg, 0, Theme.Space.Lg, 0);
        _footer.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Colors.Border);
            e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
        };
        _scroll.Controls.Add(_body);
        Controls.AddRange([_scroll, _footer]);
        AddContent(_alert);
        _cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        _primary.Click += async (_, _) => await SubmitAsync();
        AcceptButton = confirm ? _cancel : _primary;
        CancelButton = _cancel;
        DpiChanged += (_, _) => BeginInvoke(Fit);
        if (confirm) Shown += (_, _) => _cancel.Focus();
    }

    protected void AddContent(Control control)
    {
        _body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _body.Controls.Add(control, 0, _body.RowCount++);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Fit();
    }

    protected void Fit()
    {
        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        var frame = Size - ClientSize;
        ClientSize = new Size(Math.Min(Theme.Scale(this, _width), area.Width - frame.Width), ClientSize.Height);
        var height = _body.GetPreferredSize(new Size(ClientSize.Width, 0)).Height + _footer.Height;
        ClientSize = new Size(ClientSize.Width, Math.Min(height, area.Height - frame.Height));
        _scroll.PerformLayout();
        if (Visible) Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }

    protected virtual bool ValidateInput() => true;
    protected virtual TextField? ErrorField(BusinessRuleCode code) => null;
    protected abstract Task ExecuteAsync();

    private async Task SubmitAsync()
    {
        if (_busy) return;
        _alert.Hide();
        if (!ValidateInput())
        {
            Fit();
            return;
        }
        _busy = true;
        _body.Enabled = _primary.Enabled = _cancel.Enabled = false;
        _primary.Loading = true;
        TextField? invalid = null;
        var outcome = await Dialogs.RunAsync(this, ExecuteAsync, message =>
        {
            _alert.Text = message;
            _alert.Show();
        }, error =>
        {
            invalid = ErrorField(error.Code);
            invalid?.SetError(error.Message);
            return invalid != null;
        });
        _primary.Loading = false;
        _body.Enabled = _primary.Enabled = _cancel.Enabled = true;
        _busy = false;
        if (outcome == ActionOutcome.Succeeded) DialogResult = DialogResult.OK;
        else if (outcome == ActionOutcome.Stale) DialogResult = DialogResult.Retry;
        else
        {
            Fit();
            _scroll.ScrollControlIntoView((Control?)invalid ?? _alert);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy) e.Cancel = true;
        base.OnFormClosing(e);
    }
}
