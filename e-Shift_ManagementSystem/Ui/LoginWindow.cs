using System.Drawing;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;
using e_Shift_ManagementSystem.Models;
using static e_Shift_ManagementSystem.Ui.Theme;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>One sign-in for everybody. The account decides which pages open.</summary>
    internal sealed class LoginWindow : Form
    {
        private readonly TextBox _name = Make.Input("User name");
        private readonly TextBox _password = Make.Input("Password");
        private readonly Label _status = Make.Text("", 13, Bad);

        public LoginWindow()
        {
            Text = "e-Shift · Sign in";
            Icon = Logo.Icon;
            ClientSize = new Size(Px(820), Px(460));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Surface;
            _name.Font = _password.Font = Theme.Font(16);
            _password.UseSystemPasswordChar = true;
            _status.AccessibleName = "Status";

            var signIn = Make.MainButton("Sign in", SignIn);
            AcceptButton = signIn;
            var form = Make.Rows(
                (56, Make.Text("Sign in", 26, Ink, FontStyle.Bold)),
                (24, Make.Text("User name", 13, Muted)),
                (52, _name),
                (24, Make.Text("Password", 13, Muted)),
                (52, _password),
                (32, _status),
                (44, signIn),
                (-1, new Panel()));
            form.Padding = new Padding(Px(48), Px(72), Px(48), Px(24));

            var brand = Make.Rows(
                (120, Logo.OnDark()),
                (-1, Make.Text("The right vehicle for every load,\non the right day.", 18, OnSidebar)));
            brand.BackColor = Theme.Sidebar;
            brand.Padding = new Padding(Px(40), Px(110), Px(40), Px(24));

            var halves = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            halves.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            halves.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            halves.Controls.Add(brand, 0, 0);
            halves.Controls.Add(form, 1, 0);
            Controls.Add(halves);
        }

        public User SignedIn { get; private set; }

        private void SignIn()
        {
            SignedIn = UserStore.Login(_name.Text.Trim(), _password.Text);
            if (SignedIn == null)
            {
                // It does not say which one is wrong, because that would help someone who is guessing.
                _status.Text = "Wrong user name or password";
                _password.Clear();
                _password.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        }
    }
}
