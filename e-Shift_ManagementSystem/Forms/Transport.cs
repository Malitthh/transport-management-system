using System;
using System.Data;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Transport : Form
    {
        private int? _id;

        public Transport()
        {
            InitializeComponent();
            Reload();
        }

        private void Reload()
        {
            TransportDGV.DataSource = TransportStore.All();
            TNumLbl.Text = Summary.Transports;
            SumIncomeLbl.Text = Summary.Income;
            Fill(CusCb, CustomerStore.All(), "Name");
            Fill(ProductCb, ProductStore.All(), "Name");
            Fill(VehiCb, VehicleStore.AvailableOr(""), "Plate");
            Clear();
        }

        private void Clear()
        {
            _id = null;
            CusCb.SelectedIndex = -1;
            VehiCb.SelectedIndex = -1;
            ProductCb.SelectedIndex = -1;
            PickupTb.Clear();
            DestinationTb.Clear();
            WeightTb.Clear();
            AmountTb.Clear();
            TransportDGV.ClearSelection();
        }

        private static void Fill(ComboBox box, DataTable table, string column)
        {
            box.DisplayMember = column;
            box.ValueMember = column;
            box.DataSource = table;
        }

        private void SaveBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            CheckFields();
            TransportStore.Add(CusCb.Text, VehiCb.Text, ProductCb.Text, PickDate.Value, DeliveryDate.Value,
                PickupTb.Text, DestinationTb.Text, Number(WeightTb, "Weight"), Number(AmountTb, "Amount"));
            Reload();
            Dialogs.Show("Transport created");
        });

        private void EditBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            var id = _id ?? throw new UserError("Select a transport");
            CheckFields();
            TransportStore.Update(id, CusCb.Text, VehiCb.Text, ProductCb.Text, PickDate.Value, DeliveryDate.Value,
                PickupTb.Text, DestinationTb.Text, Number(WeightTb, "Weight"), Number(AmountTb, "Amount"));
            Reload();
            Dialogs.Show("Transport updated");
        });

        private void DeleteBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            TransportStore.Delete(_id ?? throw new UserError("Select a transport"));
            Reload();
            Dialogs.Show("Transport deleted");
        });

        private void CheckFields() =>
            Dialogs.RequireAll(CusCb, VehiCb, ProductCb, PickupTb, DestinationTb, WeightTb, AmountTb);

        private static int Number(TextBox box, string name) =>
            int.TryParse(box.Text, out var number) && number > 0
                ? number
                : throw new UserError(name + " must be a whole number above zero");

        private void TransportDGV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return; // the header was clicked
            var cells = TransportDGV.Rows[e.RowIndex].Cells;
            var vehicle = (string)cells["Vehicle"].Value;
            _id = (int)cells["Id"].Value;
            Fill(VehiCb, VehicleStore.AvailableOr(vehicle), "Plate");
            CusCb.SelectedValue = cells["Customer"].Value;
            VehiCb.SelectedValue = vehicle;
            ProductCb.SelectedValue = cells["Product"].Value;
            PickDate.Value = (DateTime)cells["Pickup"].Value;
            DeliveryDate.Value = (DateTime)cells["Delivery"].Value;
            PickupTb.Text = (string)cells["From"].Value;
            DestinationTb.Text = (string)cells["To"].Value;
            WeightTb.Text = cells["Weight"].Value.ToString();
            AmountTb.Text = cells["Amount"].Value.ToString();
        }

        private void DashboardMenu_Click(object sender, EventArgs e) => Navigator.Go(new Dashboard());
        private void VehiclesMenu_Click(object sender, EventArgs e) => Navigator.Go(new Vehicles());
        private void ProductsMenu_Click(object sender, EventArgs e) => Navigator.Go(new Products());
        private void UsersMenu_Click(object sender, EventArgs e) => Navigator.Go(new Users());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
