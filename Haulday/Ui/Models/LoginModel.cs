using System;
using Haulday.Data;
using Haulday.Models;

namespace Haulday.Ui.Models
{
    internal sealed class LoginModel : Observable
    {
        private readonly Action<User> _signedIn;
        private string _name = "";
        private string _password = "";
        private string _message = "";

        public LoginModel(Action<User> signedIn)
        {
            _signedIn = signedIn;
            SignIn = new Command(TrySignIn);
        }

        public string Name { get => _name; set => Set(ref _name, value); }
        public string Password { get => _password; set => Set(ref _password, value); }
        public string Message { get => _message; private set => Set(ref _message, value); }
        public Command SignIn { get; }

        private void TrySignIn()
        {
            var user = UserStore.Login(Name.Trim(), Password);
            if (user != null)
            {
                _signedIn(user);
                return;
            }
            Password = "";
            Message = "Wrong user name or password.";
        }
    }
}
