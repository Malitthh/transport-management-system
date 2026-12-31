using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using e_Shift_ManagementSystem.Models;
using static e_Shift_ManagementSystem.Ui.Theme;

namespace e_Shift_ManagementSystem.Ui
{
    /// <summary>The menu on the left and one page beside it. Staff and admin get different menus.</summary>
    internal sealed class MainWindow : Form
    {
        private readonly Panel _content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        private readonly Dictionary<string, Button> _menu;

        public MainWindow(User user)
        {
            Text = "e-Shift";
            Icon = Logo.Icon;
            BackColor = Page;
            MinimumSize = new Size(Px(1100), Px(700));
            Size = new Size(Px(1280), Px(800));
            StartPosition = FormStartPosition.CenterScreen;

            var pages = PagesFor(user);
            _menu = pages.ToDictionary(page => page.Key, page => Make.MenuItem(page.Key, () => Open(page)));

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(210)));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.Controls.Add(Sidebar(user), 0, 0);
            layout.Controls.Add(_content, 1, 0);
            _content.Padding = new Padding(Px(24), Px(20), Px(24), Px(24));
            Controls.Add(layout);
            Open(pages.First());
        }

        /// <summary>True after "Sign out", so the app shows the sign-in again instead of closing.</summary>
        public bool SignedOut { get; private set; }

        private static Dictionary<string, Func<Control>> PagesFor(User user) => user.IsAdmin
            ? new Dictionary<string, Func<Control>>
            {
                ["Dashboard"] = () => new DashboardPage(forAdmin: true),
                ["Transports"] = Pages.Transports,
                ["Vehicles"] = Pages.Vehicles,
                ["Products"] = Pages.Products,
                ["Users"] = Pages.Users,
            }
            : new Dictionary<string, Func<Control>>
            {
                ["Customers"] = Pages.Customers,
                ["Dashboard"] = () => new DashboardPage(forAdmin: false),
            };

        private Control Sidebar(User user)
        {
            var items = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = Padding.Empty,
            };
            foreach (var item in _menu.Values)
            {
                item.Dock = DockStyle.None;
                item.Width = Px(178);
                items.Controls.Add(item);
            }

            var signOut = Make.MenuItem("Sign out", () =>
            {
                SignedOut = true;
                Close();
            });
            var sidebar = Make.Rows(
                (84, Logo.OnDark()),
                (-1, items),
                (28, Make.Text("Signed in as " + user.Name, 13, OnSidebar)),
                (44, signOut));
            sidebar.BackColor = Theme.Sidebar;
            sidebar.Padding = new Padding(Px(Gap));
            return sidebar;
        }

        private void Open(KeyValuePair<string, Func<Control>> page)
        {
            foreach (var item in _menu)
                item.Value.BackColor = item.Key == page.Key ? SidebarSelected : Theme.Sidebar;
            var previous = _content.Controls.Cast<Control>().ToList();
            _content.Controls.Clear();
            previous.ForEach(control => control.Dispose());
            _content.Controls.Add(page.Value());
        }
    }
}
