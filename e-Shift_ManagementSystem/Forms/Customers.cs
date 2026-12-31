using System;
using System.Drawing;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Customers : Form
    {
        private int? _id;

        public Customers()
        {
            InitializeComponent();
            Reload();
        }

        private void Reload()
        {
            CustomerDGV.DataSource = CustomerStore.All();
            TNumLbl.Text = Summary.Transports;
            Clear();
        }

        private void Clear()
        {
            _id = null;
            CustomerNameTb.Clear();
            CustomerEmailTb.Clear();
            CustomerPhoneTb.Clear();
            CustomerAddressTb.Clear();
            GenderCb.SelectedIndex = -1;
            RatingCb.SelectedIndex = -1;
            RateLbl.Text = "-";
            LevelLbl.Text = "";
            CustomerDGV.ClearSelection();
        }

        private void SaveBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            CheckFields();
            CustomerStore.Add(CustomerNameTb.Text, CustomerPhoneTb.Text, CustomerAddressTb.Text, DOB.Value, DOJ.Value,
                GenderCb.Text, int.Parse(RatingCb.Text), CustomerEmailTb.Text);
            Reload();
            Dialogs.Show("Customer saved");
        });

        private void EditBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            var id = _id ?? throw new UserError("Select a customer");
            CheckFields();
            CustomerStore.Update(id, CustomerNameTb.Text, CustomerPhoneTb.Text, CustomerAddressTb.Text, DOB.Value, DOJ.Value,
                GenderCb.Text, int.Parse(RatingCb.Text), CustomerEmailTb.Text);
            Reload();
            Dialogs.Show("Customer updated");
        });

        private void DeleteBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            CustomerStore.Delete(_id ?? throw new UserError("Select a customer"));
            Reload();
            Dialogs.Show("Customer deleted");
        });

        private void CheckFields() =>
            Dialogs.RequireAll(CustomerNameTb, CustomerEmailTb, CustomerPhoneTb, CustomerAddressTb, GenderCb, RatingCb);

        private void CustomerDGV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return; // the header was clicked
            var cells = CustomerDGV.Rows[e.RowIndex].Cells;
            _id = (int)cells["Id"].Value;
            CustomerNameTb.Text = (string)cells["Name"].Value;
            CustomerPhoneTb.Text = (string)cells["Phone"].Value;
            CustomerAddressTb.Text = (string)cells["Address"].Value;
            DOB.Value = (DateTime)cells["Dob"].Value;
            DOJ.Value = (DateTime)cells["Joined"].Value;
            GenderCb.SelectedItem = cells["Gender"].Value;
            RatingCb.SelectedItem = cells["Rating"].Value.ToString();
            CustomerEmailTb.Text = (string)cells["Email"].Value;
            ShowLevel((int)cells["Rating"].Value);
        }

        private void ShowLevel(int rating)
        {
            RateLbl.Text = rating.ToString();
            LevelLbl.Text = rating <= 2 ? "OK" : rating <= 4 ? "Good" : "Excellent";
            LevelLbl.ForeColor = rating <= 2 ? Color.Orange : rating <= 4 ? Color.DeepSkyBlue : Color.LightSkyBlue;
        }

        private void DashboardMenu_Click(object sender, EventArgs e) => Navigator.Go(new CustomerDashboard());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
