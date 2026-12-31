using System;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();
            AcceptButton = LoginBtn;
        }

        private void LoginBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            if (!UserStore.CanLogin(UNameTb.Text, PasswordTb.Text))
            {
                PasswordTb.Clear();
                throw new UserError("Wrong user name or password");
            }
            Navigator.Go(new Customers());
        });

        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
        private void AdminLink_Click(object sender, EventArgs e) => Navigator.Go(new AdminLogin());
    }
}
