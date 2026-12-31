using System;
using System.Collections.Generic;
using System.Linq;
using Haulday.Models;

namespace Haulday.Ui.Models
{
    internal sealed class NavItem : Observable
    {
        private bool _isCurrent;

        public NavItem(string title, Action open) => (Title, Open) = (title, new Command(open));

        public string Title { get; }
        public Command Open { get; }
        public bool IsCurrent { get => _isCurrent; set => Set(ref _isCurrent, value); }
    }

    /// <summary>The menu and the page that is open. A role only sees what it may use.</summary>
    internal sealed class MainModel : Observable
    {
        private readonly User _user;
        private Page _page;

        public MainModel(User user, DateTime today, Func<string> askWhereToSave, Action signOut)
        {
            _user = user;
            SignOut = new Command(signOut);
            Items = PagesFor(user, today, askWhereToSave)
                .Select(page => new NavItem(page.Title, () => Show(page.Title, page.Create))).ToList();
            Items[0].Open.Execute(null);
        }

        public IReadOnlyList<NavItem> Items { get; }
        public Page Page { get => _page; private set => Set(ref _page, value); }
        public Command SignOut { get; }

        /// <summary>"olivia, Dispatcher". Demo logins are named after their role; there once is enough.</summary>
        public string SignedInAs
        {
            get
            {
                var role = Roles.NameOf(_user.Role);
                var isNamedAfterRole = string.Equals(_user.Name, $"{_user.Role}", StringComparison.OrdinalIgnoreCase);
                return isNamedAfterRole ? role : $"{_user.Name}, {role}";
            }
        }

        /// <summary>The pages this user may open. None is made before somebody opens it.</summary>
        public static IReadOnlyList<(string Title, Func<Page> Create)> PagesFor(
            User user, DateTime today, Func<string> askWhereToSave)
        {
            var pages = new (string Title, Permission Needed, Func<Page> Create)[]
            {
                ("Board", Permission.SeeWork, () => new BoardPage(user, today)),
                ("Transports", Permission.SeeWork, () => new RecordPage(Pages.Transports(user, today))),
                ("Customers", Permission.SeeWork, () => new RecordPage(Pages.Customers(user))),
                ("Vehicles", Permission.SeeWork, () => new RecordPage(Pages.Vehicles(user, today))),
                ("Products", Permission.SeeWork, () => new RecordPage(Pages.Products(user))),
                ("Income", Permission.SeeIncome, () => new IncomePage(user, today, askWhereToSave)),
                ("Users", Permission.ManageUsers, () => new RecordPage(Pages.Users(user))),
            };
            return pages.Where(page => user.Can(page.Needed)).Select(page => (page.Title, page.Create)).ToList();
        }

        private void Show(string title, Func<Page> create)
        {
            foreach (var item in Items)
                item.IsCurrent = item.Title == title;
            try
            {
                Page = create();
            }
            catch (UserError error)
            {
                Page = new ProblemPage(error.Message);
            }
        }
    }
}
