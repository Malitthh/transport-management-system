using Haulday.Data;
using Haulday.Models;
using Haulday.Tests.Support;
using Haulday.Ui.Models;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>Passwords and the sign-in form. Finding the user in the database is not part of this.</summary>
    [Trait("Risk", "R1")]
    public class SignInTests
    {
        // "dispatcher123" with the salt 1 to 16 and 100,000 rounds, worked out with another program.
        private const string Saved = "AQIDBAUGBwgJCgsMDQ4PEA==:lZ9UGPq7WISuUbCR7NptYag/CEokwSKqpnu25nuCVqE=";

        [Theory]
        [InlineData("dispatcher123", true)]
        [InlineData("DISPATCHER123", false)]
        [InlineData("dispatcher12", false)]
        [InlineData("dispatcher123 ", false)]
        [InlineData("", false)]
        [InlineData(Saved, false)]
        public void Only_the_right_password_opens_a_saved_account(string password, bool isRight) =>
            Assert.Equal(isRight, PasswordHash.Matches(password, Saved));

        [Fact]
        public void Password_is_never_saved_as_typed()
        {
            var (one, two) = (PasswordHash.Create("admin123"), PasswordHash.Create("admin123"));

            Assert.All(new[] { one, two }, saved =>
            {
                Assert.Matches("^[A-Za-z0-9+/=]{24}:[A-Za-z0-9+/=]{44}$", saved); // salt:hash
                Assert.True(PasswordHash.Matches("admin123", saved));
            });
            Assert.NotEqual(one, two); // the salt makes two equal passwords look different
        }

        [Fact]
        public void Wrong_sign_in_does_not_say_which_part_is_wrong_and_empties_the_password()
        {
            User signedIn = null;
            var form = new LoginModel((name, password) => null, user => signedIn = user)
            {
                Name = "dispatcher",
                Password = "wrong",
            };

            form.SignIn.Execute(null);

            Assert.Equal("Wrong user name or password.", form.Message);
            Assert.Equal(("dispatcher", ""), (form.Name, form.Password));
            Assert.Null(signedIn);
        }

        [Fact]
        public void Right_sign_in_lets_that_user_in()
        {
            User signedIn = null;
            var form = new LoginModel(
                (name, password) => (name, password) == ("olivia", " secret ") ? Sample.As("Dispatcher") : null,
                user => signedIn = user)
            {
                Name = " olivia ", // a space around a name is a slip, in a password it may be meant
                Password = " secret ",
            };

            form.SignIn.Execute(null);

            Assert.Equal(Sample.As("Dispatcher"), signedIn);
        }
    }
}
