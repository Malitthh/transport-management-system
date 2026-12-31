using System;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Users : Form
    {
        private int? _id;

        public Users()
        {
            InitializeComponent();
            Reload();
        }

        private void Reload()
        {
            UserDGV.DataSource = UserStore.All();
            BestCustomerLbl.Text = Summary.BestCustomer;
            Clear();
        }

        private void Clear()
        {
            _id = null;
            UserNameTb.Clear();
            UserPhoneTb.Clear();
            PasswordTb.Clear();
            UserDGV.ClearSelection();
        }

        private void SaveBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            Dialogs.RequireAll(UserNameTb, UserPhoneTb, PasswordTb);
            UserStore.Add(UserNameTb.Text, UserPhoneTb.Text, PasswordTb.Text, JoinDate.Value);
            Reload();
            Dialogs.Show("User saved");
        });

        // The password box may stay empty here: the old password is then kept.
        private void EditBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            var id = _id ?? throw new UserError("Select a user");
            Dialogs.RequireAll(UserNameTb, UserPhoneTb);
            UserStore.Update(id, UserNameTb.Text, UserPhoneTb.Text, PasswordTb.Text, JoinDate.Value);
            Reload();
            Dialogs.Show("User updated");
        });

        private void DeleteBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            UserStore.Delete(_id ?? throw new UserError("Select a user"));
            Reload();
            Dialogs.Show("User removed");
        });

        private void UserDGV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return; // the header was clicked
            var cells = UserDGV.Rows[e.RowIndex].Cells;
            _id = (int)cells["Id"].Value;
            UserNameTb.Text = (string)cells["Name"].Value;
            UserPhoneTb.Text = (string)cells["Phone"].Value;
            PasswordTb.Clear();
            JoinDate.Value = (DateTime)cells["Joined"].Value;
        }

        private void DashboardMenu_Click(object sender, EventArgs e) => Navigator.Go(new Dashboard());
        private void TransportMenu_Click(object sender, EventArgs e) => Navigator.Go(new Transport());
        private void VehiclesMenu_Click(object sender, EventArgs e) => Navigator.Go(new Vehicles());
        private void ProductsMenu_Click(object sender, EventArgs e) => Navigator.Go(new Products());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
