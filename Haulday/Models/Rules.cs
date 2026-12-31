using System;
using System.Text.RegularExpressions;

namespace Haulday.Models
{
    /// <summary>
    /// The business rules. A model calls them while it is made, so wrong data cannot reach the database
    /// from any window. Each rule returns the cleaned value or explains the problem to the user.
    /// The Check rules need facts from the database, so a store reads the facts and asks here.
    /// </summary>
    internal static class Rules
    {
        public const int MinPasswordLength = 8;

        private static readonly string[] SizesSmallToLarge = { "Small", "Medium", "Large" };

        // 15 digits is the international limit; the shortest numbers in use here have 9.
        public static string Phone(string value) => Regex.IsMatch(value.Trim(), @"^\+?\d{9,15}$")
            ? value.Trim()
            : throw new UserError("The phone number must have 9 to 15 digits");

        // Only the shape is checked. Whether the address exists is known only after sending a mail.
        public static string Email(string value) => Regex.IsMatch(value.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")
            ? value.Trim()
            : throw new UserError("The e-mail must look like name@example.com");

        public static DateTime BirthDate(DateTime value) => value.Date < DateTime.Today
            ? value.Date
            : throw new UserError("The date of birth must be before today");

        public static DateTime Delivery(DateTime pickup, DateTime delivery) => delivery.Date >= pickup.Date
            ? delivery.Date
            : throw new UserError("The delivery date cannot be before the pickup date");

        public static int AboveZero(int value, string name) => value > 0
            ? value
            : throw new UserError(name + " must be a whole number above zero");

        public static string Password(string value) => value.Length >= MinPasswordLength
            ? value
            : throw new UserError($"The password needs at least {MinPasswordLength} characters");

        public static bool Fits(string productSize, string vehicleSize) =>
            Array.IndexOf(SizesSmallToLarge, productSize) <= Array.IndexOf(SizesSmallToLarge, vehicleSize);

        public static void CheckSize(string product, string productSize, string vehicleSize)
        {
            if (!Fits(productSize, vehicleSize))
                throw new UserError($"{product} ({productSize}) does not fit in a {vehicleSize} vehicle.");
        }

        /// <summary>A vehicle with work ahead cannot go to repair: someone would be left waiting.</summary>
        public static void CheckRepair(Vehicle vehicle, int jobsAhead)
        {
            if (vehicle.Condition == Vehicle.InRepair && jobsAhead > 0)
            {
                throw new UserError(
                    $"{vehicle.Plate} still has work ahead ({jobsAhead}). Give it to another vehicle first.");
            }
        }

        /// <summary>Nobody changes their own role, so there is always an admin left.</summary>
        public static void CheckRoleChange(User user, int id, Role newRole)
        {
            if (id == user.Id && newRole != user.Role)
                throw new UserError("You cannot change your own role. Ask another admin.");
        }

        public static void CheckAccountDelete(User user, int id)
        {
            if (id == user.Id)
                throw new UserError("You cannot delete your own account. Ask another admin.");
        }
    }
}
