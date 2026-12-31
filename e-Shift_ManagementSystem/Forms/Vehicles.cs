using System;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Vehicles : Form
    {
        public Vehicles()
        {
            InitializeComponent();
            for (var year = DateTime.Today.Year; year >= 1990; year--)
                VYearCb.Items.Add(year.ToString());
            Reload();
        }

        private void Reload()
        {
            VehicleDGV.DataSource = VehicleStore.All();
            VNumLbl.Text = Summary.Vehicles;
            Clear();
        }

        private void Clear()
        {
            LPlateTb.Clear();
            VTypeCb.SelectedIndex = -1;
            FTypeCb.SelectedIndex = -1;
            CSizeCb.SelectedIndex = -1;
            VYearCb.SelectedIndex = -1;
            VAvalCb.SelectedIndex = -1;
            VehicleDGV.ClearSelection();
        }

        private void SaveBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            CheckFields();
            VehicleStore.Add(LPlateTb.Text, VTypeCb.Text, FTypeCb.Text, CSizeCb.Text, int.Parse(VYearCb.Text), VAvalCb.Text);
            Reload();
            Dialogs.Show("Vehicle saved");
        });

        private void EditBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            CheckFields();
            VehicleStore.Update(LPlateTb.Text, VTypeCb.Text, FTypeCb.Text, CSizeCb.Text, int.Parse(VYearCb.Text), VAvalCb.Text);
            Reload();
            Dialogs.Show("Vehicle updated");
        });

        private void DeleteBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            if (LPlateTb.Text == "")
                throw new UserError("Select a vehicle");
            VehicleStore.Delete(LPlateTb.Text);
            Reload();
            Dialogs.Show("Vehicle deleted");
        });

        private void CheckFields() =>
            Dialogs.RequireAll(LPlateTb, VTypeCb, FTypeCb, CSizeCb, VYearCb, VAvalCb);

        private void VehicleDGV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return; // the header was clicked
            var cells = VehicleDGV.Rows[e.RowIndex].Cells;
            LPlateTb.Text = (string)cells["Plate"].Value;
            VTypeCb.SelectedItem = cells["Type"].Value;
            FTypeCb.SelectedItem = cells["Fuel"].Value;
            CSizeCb.SelectedItem = cells["Size"].Value;
            VYearCb.SelectedItem = cells["Year"].Value.ToString();
            VAvalCb.SelectedItem = cells["Available"].Value;
        }

        private void DashboardMenu_Click(object sender, EventArgs e) => Navigator.Go(new Dashboard());
        private void TransportMenu_Click(object sender, EventArgs e) => Navigator.Go(new Transport());
        private void ProductsMenu_Click(object sender, EventArgs e) => Navigator.Go(new Products());
        private void UsersMenu_Click(object sender, EventArgs e) => Navigator.Go(new Users());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
