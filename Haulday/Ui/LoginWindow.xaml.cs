using System.Windows;
using Haulday.Data;
using Haulday.Models;
using Haulday.Ui.Models;

namespace Haulday.Ui
{
    internal partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            DataContext = new LoginModel(UserStore.Login, user =>
            {
                SignedIn = user;
                Close();
            });
        }

        /// <summary>The user after a correct sign-in, or null when the window was closed.</summary>
        public User SignedIn { get; private set; }
    }
}
