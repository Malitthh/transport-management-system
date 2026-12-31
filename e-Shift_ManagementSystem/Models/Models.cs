using System;

namespace e_Shift_ManagementSystem.Models
{
    /// <summary>A problem the user can fix. The message is written for them.</summary>
    public class UserError : Exception
    {
        public UserError(string message) : base(message) { }
    }

    internal sealed record User(string Name, bool IsAdmin);

    internal sealed record Customer(
        string Name, string Phone, string Address, DateTime Born, DateTime Joined,
        string Gender, int Rating, string Email)
    {
        public string Phone { get; } = Rules.Phone(Phone);
        public string Email { get; } = Rules.Email(Email);
        public DateTime Born { get; } = Rules.BirthDate(Born);
    }

    internal sealed record Product(string Name, string Code, string Size, string Description);

    internal sealed record Vehicle(string Plate, string Type, string Fuel, string Size, int Year, string Available);

    internal sealed record TransportOrder(
        string Customer, string Vehicle, string Product, DateTime Pickup, DateTime Delivery,
        string From, string To, int Weight, int Amount)
    {
        public DateTime Delivery { get; } = Rules.Delivery(Pickup, Delivery);
        public int Weight { get; } = Rules.AboveZero(Weight, "Weight");
        public int Amount { get; } = Rules.AboveZero(Amount, "Amount");
    }
}

namespace System.Runtime.CompilerServices
{
    // C# records need this type, and .NET Framework 4.7.2 does not have it.
    internal static class IsExternalInit { }
}
