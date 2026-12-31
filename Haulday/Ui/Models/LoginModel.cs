using System;
using Haulday.Models;

namespace Haulday.Ui.Models
{
    internal sealed class LoginModel : Observable
    {
        private readonly Func<string, string, User> _login;
        private readonly Action<User> _signedIn;
        private string _name = "";
        private string _password = "";
        private string _message = "";

        /// <param name="login">Returns the user, or null when the name or the password is wrong.</param>
        public LoginModel(Func<string, string, User> login, Action<User> signedIn)
        {
            (_login, _signedIn) = (login, signedIn);
            SignIn = new Command(TrySignIn);
        }

        public string Name { get => _name; set => Set(ref _name, value); }
        public string Password { get => _password; set => Set(ref _password, value); }
        public string Message { get => _message; private set => Set(ref _message, value); }
        public Command SignIn { get; }

        private void TrySignIn()
        {
            var user = _login(Name.Trim(), Password);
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
