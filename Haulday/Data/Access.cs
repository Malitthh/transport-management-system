using System;
using Haulday.Models;

namespace Haulday.Data
{
    /// <summary>
    /// The lock behind the menus. Every store method asks here first, and the role is read from the database
    /// each time. Someone who lost a role an hour ago cannot go on using it from a window that is still open.
    /// </summary>
    internal static class Access
    {
        public static void Require(User user, Permission permission) =>
            Check(Database.Value("select Role from Users where Id = @id", ("@id", user.Id)), permission);

        /// <summary>Decides with the role as it is saved now. Null means the account was deleted.</summary>
        public static void Check(object savedRole, Permission permission)
        {
            if (savedRole == null)
                throw new UserError("Your account no longer exists. Ask an admin.");
            if (!Roles.Allows(ParseRole(savedRole), permission))
                throw new UserError("Your role does not allow this. Ask an admin.");
        }

        public static Role ParseRole(object saved) => (Role)Enum.Parse(typeof(Role), (string)saved);
    }
}
