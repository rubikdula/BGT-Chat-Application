using BGTChat.Services;

namespace BGTChat;

public class LoginForm : Form
{
    private Label lblTitle;
    private Label lblUsername;
    private TextBox txtUsername;
    private Label lblRoomCode;
    private TextBox txtRoomCode;
    private Button btnJoin;
    private Label lblError;

    private readonly SupabaseService _supabase = new();

    public LoginForm()
    {
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        Text = "BGT Chat — Login";
        Size = new Size(420, 380);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(22, 27, 34);
        ForeColor = Color.FromArgb(230, 237, 243);
        Font = new Font("Segoe UI", 10f);

        lblTitle = new Label
        {
            Text = "💬 BGT Chat",
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(56, 139, 253),
            AutoSize = true,
            Location = new Point(0, 30),
            Anchor = AnchorStyles.Top
        };

        var pnl = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Color.Transparent };
        pnl.Controls.Add(lblTitle);
        pnl.Paint += (s, e) =>
        {
            var lbl = lblTitle;
            lbl.Left = (pnl.Width - lbl.Width) / 2;
        };
        Controls.Add(pnl);

        lblUsername = MakeLabel("Username", 100);
        txtUsername = MakeTextBox(130);
        txtUsername.Name = "txtUsername";
        txtUsername.PlaceholderText = "Enter your name...";

        lblRoomCode = MakeLabel("Room Code", 185);
        txtRoomCode = MakeTextBox(215);
        txtRoomCode.Name = "txtRoomCode";
        txtRoomCode.PlaceholderText = "e.g. BGT2026";
        txtRoomCode.CharacterCasing = CharacterCasing.Upper;

        lblError = new Label
        {
            Text = "",
            ForeColor = Color.FromArgb(248, 81, 73),
            AutoSize = false,
            Size = new Size(340, 30),
            Location = new Point(40, 265),
            Visible = false
        };

        btnJoin = new Button
        {
            Text = "Join Room",
            Size = new Size(340, 42),
            Location = new Point(40, 295),
            BackColor = Color.FromArgb(31, 111, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnJoin.FlatAppearance.BorderSize = 0;
        btnJoin.Click += BtnJoin_Click;

        txtRoomCode.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) BtnJoin_Click(s, e); };
        txtUsername.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) txtRoomCode.Focus(); };

        Controls.AddRange(new Control[] { lblUsername, txtUsername, lblRoomCode, txtRoomCode, lblError, btnJoin });
        ActiveControl = txtUsername;
    }

    private Label MakeLabel(string text, int top) => new Label
    {
        Text = text,
        ForeColor = Color.FromArgb(139, 148, 158),
        AutoSize = true,
        Location = new Point(40, top),
        Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
    };

    private TextBox MakeTextBox(int top) => new TextBox
    {
        Size = new Size(340, 36),
        Location = new Point(40, top),
        BackColor = Color.FromArgb(33, 38, 45),
        ForeColor = Color.FromArgb(230, 237, 243),
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 10.5f)
    };

    private void BtnJoin_Click(object? sender, EventArgs e)
    {
        lblError.Visible = false;
        var username = txtUsername.Text.Trim();
        var roomCode = txtRoomCode.Text.Trim().ToUpper();

        if (string.IsNullOrEmpty(username))
        {
            ShowError("Username is required.");
            txtUsername.Focus();
            return;
        }
        if (string.IsNullOrEmpty(roomCode))
        {
            ShowError("Room code is required.");
            txtRoomCode.Focus();
            return;
        }

        var chatForm = new ChatForm(username, roomCode, _supabase);
        Hide();
        chatForm.FormClosed += (s, args) => { Show(); txtUsername.Focus(); };
        chatForm.Show();
    }

    private void ShowError(string msg)
    {
        lblError.Text = msg;
        lblError.Visible = true;
    }
}
