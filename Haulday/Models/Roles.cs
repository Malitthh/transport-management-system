using System;
using System.Collections.Generic;
using System.Linq;

namespace Haulday.Models
{
    internal enum Role { Admin, Dispatcher, FrontDesk, Accountant }

    internal enum Permission { SeeWork, ChangeCustomers, ChangeTransports, ChangeFleet, SeeIncome, ManageUsers }

    /// <summary>
    /// Who may do what, in one table. The menus read it to hide things and Data/Access.cs reads it to refuse
    /// them, so the two can never disagree. A new role is one new line here and one word in Schema.sql.
    /// </summary>
    internal static class Roles
    {
        private static readonly Dictionary<Role, Permission[]> Table = new Dictionary<Role, Permission[]>
        {
            [Role.Admin] = (Permission[])Enum.GetValues(typeof(Permission)),
            [Role.Dispatcher] = new[] { Permission.SeeWork, Permission.ChangeTransports, Permission.ChangeFleet },
            [Role.FrontDesk] = new[] { Permission.SeeWork, Permission.ChangeCustomers },
            [Role.Accountant] = new[] { Permission.SeeWork, Permission.SeeIncome },
        };

        public static IReadOnlyList<Role> All { get; } = Table.Keys.ToList();

        public static bool Allows(Role role, Permission permission) => Table[role].Contains(permission);

        public static string NameOf(Role role) => role == Role.FrontDesk ? "Front desk" : role.ToString();
    }
}
