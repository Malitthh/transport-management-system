using System;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Products : Form
    {
        private int? _id;

        public Products()
        {
            InitializeComponent();
            Reload();
        }

        private void Reload()
        {
            ProductsDGV.DataSource = ProductStore.All();
            TNumLbl.Text = Summary.Transports;
            PLbl.Text = Summary.Products;
            Clear();
        }

        private void Clear()
        {
            _id = null;
            ProductNameTb.Clear();
            ProductIDTb.Clear();
            ProductSizeCb.SelectedIndex = -1;
            ProductDescriptionTb.Clear();
            ProductsDGV.ClearSelection();
        }

        private void SaveBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            CheckFields();
            ProductStore.Add(ProductNameTb.Text, ProductIDTb.Text, ProductSizeCb.Text, ProductDescriptionTb.Text);
            Reload();
            Dialogs.Show("Product saved");
        });

        private void EditBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            var id = _id ?? throw new UserError("Select a product");
            CheckFields();
            ProductStore.Update(id, ProductNameTb.Text, ProductIDTb.Text, ProductSizeCb.Text, ProductDescriptionTb.Text);
            Reload();
            Dialogs.Show("Product updated");
        });

        private void DeleteBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            ProductStore.Delete(_id ?? throw new UserError("Select a product"));
            Reload();
            Dialogs.Show("Product deleted");
        });

        private void CheckFields() =>
            Dialogs.RequireAll(ProductNameTb, ProductIDTb, ProductSizeCb, ProductDescriptionTb);

        private void ProductsDGV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return; // the header was clicked
            var cells = ProductsDGV.Rows[e.RowIndex].Cells;
            _id = (int)cells["Id"].Value;
            ProductNameTb.Text = (string)cells["Name"].Value;
            ProductIDTb.Text = (string)cells["Code"].Value;
            ProductSizeCb.SelectedItem = cells["Size"].Value;
            ProductDescriptionTb.Text = (string)cells["Description"].Value;
        }

        private void DashboardMenu_Click(object sender, EventArgs e) => Navigator.Go(new Dashboard());
        private void TransportMenu_Click(object sender, EventArgs e) => Navigator.Go(new Transport());
        private void VehiclesMenu_Click(object sender, EventArgs e) => Navigator.Go(new Vehicles());
        private void UsersMenu_Click(object sender, EventArgs e) => Navigator.Go(new Users());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
