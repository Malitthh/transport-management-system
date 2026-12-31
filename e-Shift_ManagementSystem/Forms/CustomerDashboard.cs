using System;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Data;

namespace e_Shift_ManagementSystem
{
    public partial class CustomerDashboard : Form
    {
        public CustomerDashboard()
        {
            InitializeComponent();
            VNumLbl.Text = Summary.Vehicles;
            CNumLbl.Text = Summary.Customers;
            TNumLbl.Text = Summary.Transports;
            BestCustomerLbl.Text = Summary.BestCustomer;
        }

        private void CustomersMenu_Click(object sender, EventArgs e) => Navigator.Go(new Customers());
        private void LogoutMenu_Click(object sender, EventArgs e) => Navigator.Go(new Login());
        private void ExitMenu_Click(object sender, EventArgs e) => Application.Exit();
    }
}
