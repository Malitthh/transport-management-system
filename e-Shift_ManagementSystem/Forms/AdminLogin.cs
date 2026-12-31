using System;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class AdminLogin : Form
    {
        public AdminLogin()
        {
            InitializeComponent();
            AcceptButton = LoginBtn;
        }

        private void LoginBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            if (!UserStore.IsAdminPassword(PasswordTb.Text))
            {
                PasswordTb.Clear();
                throw new UserError("Wrong admin password");
            }
            Navigator.Go(new Users());
        });

        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
        private void BackLink_Click(object sender, EventArgs e) => Navigator.Go(new Login());
    }
}
