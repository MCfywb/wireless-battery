namespace BatteryMonitor.App;

/// <summary>
/// 设备列表弹层：固定 320 宽，12 内边距，每行 44 高。没有标题、页脚、按钮。
/// </summary>
internal sealed class PopoverForm : Form
{
    private readonly List<DeviceRowData> _rows = [];
    private int _hovered = -1;

    public PopoverForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = Theme.Canvas;
        AutoScaleMode = AutoScaleMode.None;
    }

    public void SetRows(IReadOnlyList<DeviceRowData> rows)
    {
        _rows.Clear();
        _rows.AddRange(rows);
        ApplySize();
        Invalidate();
    }

    public void ToggleAt(Point anchor)
    {
        if (Visible)
        {
            Hide();
            return;
        }

        ApplySize();
        Location = PlaceNear(anchor);
        Show();
        Activate();
    }

    private void ApplySize()
    {
        var content = _rows.Count == 0 ? Theme.RowHeight : _rows.Count * Theme.RowHeight;
        ClientSize = new Size(Theme.PopoverWidth, content + Theme.Pad * 2);
    }

    private Point PlaceNear(Point anchor)
    {
        var area = Screen.FromPoint(anchor).WorkingArea;
        var x = Math.Clamp(anchor.X - Theme.PopoverWidth / 2, area.Left, area.Right - Width);
        var y = anchor.Y - Height - Theme.Pad;

        if (y < area.Top)
        {
            y = area.Top;
        }

        return new Point(x, y);
    }

    private Rectangle RowBounds(int index) =>
        new(Theme.Pad, Theme.Pad + index * Theme.RowHeight, ClientSize.Width - Theme.Pad * 2, Theme.RowHeight);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (_rows.Count == 0)
        {
            using var brush = new SolidBrush(Theme.Meta);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };

            e.Graphics.DrawString("无设备", Theme.MetaFont, brush, ClientRectangle, format);
            return;
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            var bounds = RowBounds(i);

            if (i == _hovered)
            {
                using var hover = new SolidBrush(Theme.Hover);
                e.Graphics.FillRectangle(hover, bounds);
            }

            DeviceRow.Draw(e.Graphics, bounds, _rows[i]);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var index = _rows.Count == 0 ? -1 : (e.Y - Theme.Pad) / Theme.RowHeight;

        if (index < 0 || index >= _rows.Count)
        {
            index = -1;
        }

        if (index != _hovered)
        {
            _hovered = index;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);

        if (_hovered != -1)
        {
            _hovered = -1;
            Invalidate();
        }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Hide();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Hide();
        }

        base.OnKeyDown(e);
    }
}
