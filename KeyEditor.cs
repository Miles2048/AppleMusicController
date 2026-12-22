namespace AppleMusicController;

internal sealed class KeyEditor : Form
{
    private readonly Keys[] pair;
    private readonly Button[] buttons = { new(), new() };
    private readonly Label hint = new() { AutoSize = false, Dock = DockStyle.Fill };
    private int recording = -1;
    private readonly Func<Layout, string?> apply;

    internal KeyEditor(Layout current, Func<Layout, string?> apply)
    {
        this.apply = apply;
        pair = new[] { current.First, current.Second };
        Text = "Apple Music · 自定义快捷键";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(510, 270);
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        Controls.Add(grid);
        var title = new Label { Text = "点击右侧按钮，再按键盘或映射好的背键。长按 0.5 秒开始调音量。", Dock = DockStyle.Fill };
        grid.Controls.Add(title, 0, 0);
        grid.SetColumnSpan(title, 2);
        for (int i = 0; i < 2; i++)
        {
            int index = i;
            grid.Controls.Add(new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                Text = i == 0 ? "短按播放 / 暂停　长按音量 +" : "短按下一首　长按音量 −" }, 0, i + 1);
            buttons[i].Dock = DockStyle.Fill;
            buttons[i].Click += (_, _) => Record(index);
            grid.Controls.Add(buttons[i], 1, i + 1);
        }
        grid.Controls.Add(hint, 0, 3);
        grid.SetColumnSpan(hint, 2);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "保存", AutoSize = true };
        var cancel = new Button { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) =>
        {
            Record(-1);
            var error = this.apply(new Layout(pair[0], pair[1]));
            if (error == null) DialogResult = DialogResult.OK;
            else hint.Text = error;
        };
        footer.Controls.AddRange(new Control[] { save, cancel });
        grid.Controls.Add(footer, 0, 4);
        grid.SetColumnSpan(footer, 2);
        foreach (int height in new[] { 38, 46, 46, 60, 44 })
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        CancelButton = cancel;
        Deactivate += (_, _) => { if (recording >= 0) Record(-1); };
        Record(-1);
    }

    private void Record(int which)
    {
        recording = which;
        for (int i = 0; i < 2; i++)
            buttons[i].Text = i == which ? "请按键 …" : AppleMusicController.Layout.Label(pair[i]);
        hint.Text = which >= 0 ? "按 Esc 取消录入。支持单键或 Ctrl、Alt、Shift 组合。" :
            "全局快捷键会占用对应按键，建议选游戏和打字不常用的键。背键需按住持续输出，关闭连发。";
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (recording < 0) return base.ProcessCmdKey(ref msg, keyData);
        if (keyData == Keys.Escape) { Record(-1); return true; }
        if (AppleMusicController.Layout.Valid(keyData))
        {
            pair[recording] = keyData;
            Record(-1);
        }
        else hint.Text = "请用字母、数字、F 键或导航键，可配合 Ctrl、Alt、Shift。";
        return true;
    }
}
