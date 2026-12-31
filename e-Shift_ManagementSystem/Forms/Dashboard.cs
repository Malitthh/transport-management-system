using System;
using System.IO;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class Dashboard : Form
    {
        public Dashboard()
        {
            InitializeComponent();
            VNumLbl.Text = Summary.Vehicles;
            UNumLbl.Text = Summary.Users;
            CNumLbl.Text = Summary.Customers;
            TNumLbl.Text = Summary.Transports;
            PNumLbl.Text = Summary.Products;
            INumLbl.Text = Summary.Income;
            SumIncomeLbl.Text = Summary.Income;
            BestCustomerLbl.Text = Summary.BestCustomer;
        }

        private void PdfCreateBtn_Click(object sender, EventArgs e) => Dialogs.Try(() =>
        {
            var path = Dialogs.AskWhereToSave("transport-report.pdf");
            if (path == null)
                return;
            File.WriteAllBytes(path, TransportReport.CreatePdf());
            Dialogs.Show("Report saved to " + path);
        });

        private void TransportMenu_Click(object sender, EventArgs e) => Navigator.Go(new Transport());
        private void VehiclesMenu_Click(object sender, EventArgs e) => Navigator.Go(new Vehicles());
        private void UsersMenu_Click(object sender, EventArgs e) => Navigator.Go(new Users());
        private void ProductsMenu_Click(object sender, EventArgs e) => Navigator.Go(new Products());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
