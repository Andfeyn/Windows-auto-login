using System.Drawing.Drawing2D;

namespace AutoLogin;

public sealed class MainForm : Form
{
    private static readonly Color Accent = Color.FromArgb(15, 108, 189);
    private static readonly Color AccentHover = Color.FromArgb(12, 90, 158);
    private static readonly Color AccentPressed = Color.FromArgb(9, 72, 128);
    private static readonly Color TextPrimary = Color.FromArgb(27, 33, 41);
    private static readonly Color TextSecondary = Color.FromArgb(91, 101, 115);
    private static readonly Color OkColor = Color.FromArgb(16, 124, 65);
    private static readonly Color ErrorColor = Color.FromArgb(196, 43, 28);

    private readonly TextBox _loginBox = new();
    private readonly TextBox _passwordBox = new();
    private readonly Label _statusLabel = new();
    private readonly Button _applyButton = new();
    private readonly Button _resetButton = new();

    public MainForm()
    {
        Text = "Автовход в Windows";
        ClientSize = new Size(560, 530);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(247, 248, 250);
        Font = new Font("Segoe UI", 9.75f);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;

        try
        {
            string? executable = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(executable))
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(executable);
            }
        }
        catch
        {
        }

        BuildUi();
        RefreshStatus();
    }

    private void BuildUi()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 98,
            BackColor = Accent,
        };
        header.Paint += (_, e) =>
        {
            if (header.ClientRectangle.Width <= 0 || header.ClientRectangle.Height <= 0)
            {
                return;
            }

            using var brush = new LinearGradientBrush(
                header.ClientRectangle,
                Color.FromArgb(26, 120, 202),
                Color.FromArgb(9, 66, 120),
                LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(brush, header.ClientRectangle);

            using var glow = new SolidBrush(Color.FromArgb(22, 255, 255, 255));
            e.Graphics.FillEllipse(glow, header.Width - 100, -80, 200, 200);
        };

        var title = new Label
        {
            Text = "Автовход в Windows",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 17),
            BackColor = Color.Transparent,
        };

        var subtitle = new Label
        {
            Text = "Вход в учётную запись Microsoft без экрана выбора пользователя",
            ForeColor = Color.FromArgb(214, 232, 248),
            Font = new Font("Segoe UI", 9.5f),
            AutoSize = true,
            Location = new Point(26, 56),
            BackColor = Color.Transparent,
        };

        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        Controls.Add(header);

        var card = new Panel
        {
            Location = new Point(24, 114),
            Size = new Size(512, 238),
            BackColor = Color.White,
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(225, 230, 236));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var loginLabel = MakeFieldLabel("Логин Microsoft", 24, 16);
        var passwordLabel = MakeFieldLabel("Пароль", 24, 82);

        _loginBox.Font = new Font("Segoe UI", 11f);
        _loginBox.BorderStyle = BorderStyle.FixedSingle;
        _loginBox.Location = new Point(24, 38);
        _loginBox.Size = new Size(464, 27);
        _loginBox.PlaceholderText = "name@example.com";
        _loginBox.TabIndex = 0;
        _loginBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _passwordBox.Focus();
            }
        };

        _passwordBox.Font = new Font("Segoe UI", 11f);
        _passwordBox.BorderStyle = BorderStyle.FixedSingle;
        _passwordBox.Location = new Point(24, 104);
        _passwordBox.Size = new Size(464, 27);
        _passwordBox.PlaceholderText = "Пароль учётной записи Microsoft";
        _passwordBox.UseSystemPasswordChar = true;
        _passwordBox.TabIndex = 1;

        var info = new Label
        {
            Text = "Пароль хранится в защищённом хранилище Windows (LSA), а не открытым текстом в реестре. "
                 + "Приложение не отправляет его в интернет.",
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 8.75f),
            Location = new Point(24, 146),
            Size = new Size(464, 70),
            AutoSize = false,
        };

        card.Controls.Add(loginLabel);
        card.Controls.Add(_loginBox);
        card.Controls.Add(passwordLabel);
        card.Controls.Add(_passwordBox);
        card.Controls.Add(info);
        Controls.Add(card);

        _statusLabel.Location = new Point(24, 362);
        _statusLabel.Size = new Size(512, 48);
        _statusLabel.Font = new Font("Segoe UI", 9.25f);
        _statusLabel.ForeColor = TextSecondary;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.AutoSize = false;
        Controls.Add(_statusLabel);

        StyleApplyButton();
        StyleResetButton();

        Controls.Add(_applyButton);
        Controls.Add(_resetButton);

        var hint = new Label
        {
            Text = "Совет: после «Готово» нажмите «Да» в запросе про Windows Hello — иначе автовход может не сработать.\n"
                 + "Удерживайте Shift при загрузке, чтобы один раз пропустить автовход.",
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 8.25f),
            Location = new Point(24, 470),
            Size = new Size(512, 44),
            TextAlign = ContentAlignment.TopLeft,
            AutoSize = false,
        };
        Controls.Add(hint);

        AcceptButton = _applyButton;
        ActiveControl = _loginBox;
    }

    private static Label MakeFieldLabel(string text, int x, int y) => new()
    {
        Text = text,
        ForeColor = Color.FromArgb(45, 55, 68),
        Font = new Font("Segoe UI", 9f),
        AutoSize = true,
        Location = new Point(x, y),
    };

    private void StyleApplyButton()
    {
        _applyButton.Text = "Готово";
        _applyButton.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _applyButton.ForeColor = Color.White;
        _applyButton.BackColor = Accent;
        _applyButton.FlatStyle = FlatStyle.Flat;
        _applyButton.FlatAppearance.BorderSize = 0;
        _applyButton.FlatAppearance.MouseOverBackColor = AccentHover;
        _applyButton.FlatAppearance.MouseDownBackColor = AccentPressed;
        _applyButton.Cursor = Cursors.Hand;
        _applyButton.Location = new Point(396, 422);
        _applyButton.Size = new Size(140, 40);
        _applyButton.TabIndex = 2;
        _applyButton.Click += (_, _) => ApplySettings();
    }

    private void StyleResetButton()
    {
        _resetButton.Text = "Сбросить";
        _resetButton.Font = new Font("Segoe UI", 10f);
        _resetButton.ForeColor = TextPrimary;
        _resetButton.BackColor = Color.White;
        _resetButton.FlatStyle = FlatStyle.Flat;
        _resetButton.FlatAppearance.BorderSize = 1;
        _resetButton.FlatAppearance.BorderColor = Color.FromArgb(199, 208, 218);
        _resetButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(242, 246, 250);
        _resetButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(232, 238, 245);
        _resetButton.Cursor = Cursors.Hand;
        _resetButton.Location = new Point(262, 422);
        _resetButton.Size = new Size(122, 40);
        _resetButton.TabIndex = 3;
        _resetButton.Click += (_, _) => ResetSettings();
    }

    private void RefreshStatus()
    {
        try
        {
            AutologonStatus status = AutologonService.ReadStatus();
            if (status.Enabled)
            {
                if (string.IsNullOrWhiteSpace(_loginBox.Text))
                {
                    _loginBox.Text = status.UserName ?? string.Empty;
                }

                string hello = status.HelloOnlyEnabled
                    ? " Сейчас включён режим «только Windows Hello» — при сохранении нажмите «Да», чтобы его отключить."
                    : string.Empty;
                SetStatus(
                    $"Автовход включён для {status.UserName}. Введите пароль заново, чтобы обновить данные.{hello}",
                    OkColor);
            }
            else
            {
                SetStatus(
                    "Автовход выключен. Введите логин и пароль, затем нажмите «Готово».",
                    TextSecondary);
            }
        }
        catch (Exception ex)
        {
            SetStatus("Не удалось прочитать текущие настройки: " + ex.Message, ErrorColor);
        }
    }

    private void ApplySettings()
    {
        string login = _loginBox.Text.Trim();
        string password = _passwordBox.Text;

        if (login.Length == 0)
        {
            Warn("Введите логин Microsoft — адрес электронной почты учётной записи.", _loginBox);
            return;
        }

        if (password.Length == 0)
        {
            Warn("Введите пароль учётной записи Microsoft.", _passwordBox);
            return;
        }

        if (password.Length > 256)
        {
            Warn("Пароль слишком длинный (максимум 256 символов).", _passwordBox);
            return;
        }

        try
        {
            AutologonStatus status = AutologonService.ReadStatus();
            bool disableHelloOnly = false;

            if (status.HelloOnlyEnabled)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "В Windows включено ограничение «Только Windows Hello для учётных записей Microsoft».\n\n"
                    + "Пока оно действует, автоматический вход по паролю может не работать.\n\n"
                    + "«Да» — отключить ограничение и продолжить\n"
                    + "«Нет» — продолжить, не меняя ограничение\n"
                    + "«Отмена» — ничего не менять",
                    "Windows Hello",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1);

                if (answer == DialogResult.Cancel)
                {
                    return;
                }

                disableHelloOnly = answer == DialogResult.Yes;
            }

            if (status.AzureAdJoined)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "Компьютер подключён к Microsoft Entra ID. Для таких устройств Windows обычно "
                    + "блокирует автоматический вход политикой.\n\nПродолжить?",
                    "Microsoft Entra ID",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            UseWaitCursor = true;
            try
            {
                AutologonService.Enable(login, password, disableHelloOnly);
            }
            finally
            {
                UseWaitCursor = false;
            }

            _passwordBox.Clear();
            AutologonStatus updated = AutologonService.ReadStatus();
            string helloNote = updated.HelloOnlyEnabled
                ? "\n\nОграничение Windows Hello всё ещё включено — автовход может не сработать. "
                  + "Отключите его в «Параметры → Учётные записи → Варианты входа»."
                : string.Empty;

            SetStatus(
                $"Готово. Автовход настроен для {updated.UserName}. Перезагрузите компьютер для проверки.",
                OkColor);

            MessageBox.Show(
                this,
                "Настройки сохранены.\n\n"
                + "Перезагрузите компьютер: Windows войдёт в аккаунт автоматически."
                + helloNote
                + "\n\nЧтобы один раз пропустить автовход, удерживайте Shift при загрузке.",
                "Готово",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            SetStatus("Не удалось сохранить настройки: " + ex.Message, ErrorColor);
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ResetSettings()
    {
        try
        {
            AutologonStatus status = AutologonService.ReadStatus();
            if (status.Enabled)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    $"Отключить автовход для «{status.UserName}» и удалить сохранённый пароль?",
                    "Сбросить настройки",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            UseWaitCursor = true;
            try
            {
                AutologonService.Disable();
            }
            finally
            {
                UseWaitCursor = false;
            }

            _loginBox.Clear();
            _passwordBox.Clear();
            SetStatus("Автовход отключён. Сохранённый пароль удалён из хранилища Windows.", TextSecondary);
        }
        catch (Exception ex)
        {
            SetStatus("Не удалось сбросить настройки: " + ex.Message, ErrorColor);
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetStatus(string text, Color color)
    {
        _statusLabel.Text = text;
        _statusLabel.ForeColor = color;
    }

    private void Warn(string message, Control focus)
    {
        MessageBox.Show(this, message, "Автовход в Windows", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
    }
}
