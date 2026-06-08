using BGTChat.Services;
using ChatMessage = BGTChat.Models.Message;

namespace BGTChat;

public class ChatForm : Form
{
    public RichTextBox rtbMessages;
    public TextBox txtMessage;
    public Button btnSend;
    public System.Windows.Forms.Timer timerRefresh;

    private readonly string _username;
    private readonly string _roomCode;
    private readonly SupabaseService _supabase;
    private int _lastMessageCount = 0;

    public ChatForm(string username, string roomCode, SupabaseService supabase)
    {
        _username = username;
        _roomCode = roomCode;
        _supabase = supabase;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        Text = $"BGT Chat — #{_roomCode}  ({_username})";
        Size = new Size(700, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(13, 17, 23);
        ForeColor = Color.FromArgb(230, 237, 243);
        Font = new Font("Segoe UI", 10f);
        MinimumSize = new Size(480, 400);

        // ── Header ──
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(22, 27, 34),
            Padding = new Padding(16, 0, 16, 0)
        };
        var lblRoom = new Label
        {
            Text = $"# {_roomCode}",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Color.FromArgb(230, 237, 243),
            Dock = DockStyle.Left,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false,
            Width = 200
        };
        var lblUser = new Label
        {
            Text = $"Logged in as: {_username}",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(139, 148, 158),
            Dock = DockStyle.Right,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false,
            Width = 220
        };
        header.Controls.AddRange(new Control[] { lblRoom, lblUser });
        Controls.Add(header);

        // ── Messages ──
        rtbMessages = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.FromArgb(13, 17, 23),
            ForeColor = Color.FromArgb(230, 237, 243),
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 10f),
            ScrollBars = RichTextBoxScrollBars.Vertical,
            WordWrap = true
        };
        Controls.Add(rtbMessages);

        // ── Input panel ──
        var inputPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 62,
            BackColor = Color.FromArgb(22, 27, 34),
            Padding = new Padding(12, 10, 12, 10)
        };

        btnSend = new Button
        {
            Text = "Send",
            Dock = DockStyle.Right,
            Width = 90,
            BackColor = Color.FromArgb(31, 111, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSend.FlatAppearance.BorderSize = 0;
        btnSend.Click += BtnSend_Click;

        txtMessage = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(33, 38, 45),
            ForeColor = Color.FromArgb(230, 237, 243),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10.5f),
            PlaceholderText = "Type a message..."
        };
        txtMessage.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                BtnSend_Click(s, e);
            }
        };

        inputPanel.Controls.Add(txtMessage);
        inputPanel.Controls.Add(btnSend);
        Controls.Add(inputPanel);

        // ── Timer ──
        timerRefresh = new System.Windows.Forms.Timer { Interval = 4000 };
        timerRefresh.Tick += async (s, e) => await RefreshMessages();
        timerRefresh.Start();

        // Load on open
        Load += async (s, e) => await RefreshMessages();
    }

    private async void BtnSend_Click(object? sender, EventArgs e)
    {
        var text = txtMessage.Text.Trim();
        if (string.IsNullOrEmpty(text))
        {
            MessageBox.Show("Message cannot be empty.", "Validation",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtMessage.Focus();
            return;
        }

        btnSend.Enabled = false;
        try
        {
            await _supabase.SendMessageAsync(_roomCode, _username, text);
            txtMessage.Clear();
            _lastMessageCount = 0;
            await RefreshMessages();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to send:\n{ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnSend.Enabled = true;
            txtMessage.Focus();
        }
    }

    private async Task RefreshMessages()
    {
        try
        {
            var messages = await _supabase.LoadMessagesAsync(_roomCode);
            if (messages.Count == _lastMessageCount) return;

            _lastMessageCount = messages.Count;
            RenderMessages(messages);
        }
        catch
        {
            // Silent retry on next tick
        }
    }

    private void RenderMessages(List<ChatMessage> messages)
    {
        if (rtbMessages.InvokeRequired)
        {
            rtbMessages.Invoke(() => RenderMessages(messages));
            return;
        }

        var atBottom = rtbMessages.SelectionStart == rtbMessages.TextLength ||
                       rtbMessages.TextLength == 0;

        rtbMessages.Clear();

        foreach (var msg in messages)
        {
            var time = msg.CreatedAt.ToLocalTime().ToString("HH:mm");
            var line = $"[{time}] {msg.Username}: {msg.MessageText}{Environment.NewLine}";

            var start = rtbMessages.TextLength;
            rtbMessages.AppendText(line);

            // Highlight own messages
            if (msg.Username == _username)
            {
                rtbMessages.Select(start, line.Length);
                rtbMessages.SelectionColor = Color.FromArgb(56, 139, 253);
                rtbMessages.SelectionLength = 0;
            }
        }

        if (atBottom)
        {
            rtbMessages.SelectionStart = rtbMessages.TextLength;
            rtbMessages.ScrollToCaret();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timerRefresh.Stop();
        timerRefresh.Dispose();
        base.OnFormClosed(e);
    }
}
