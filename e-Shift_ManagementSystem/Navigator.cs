using System.Windows.Forms;

namespace e_Shift_ManagementSystem
{
    /// <summary>Shows one window at a time. The app ends when the current window is closed.</summary>
    internal sealed class Navigator : ApplicationContext
    {
        private static readonly Navigator Instance = new Navigator();

        public static Form Current => Instance.MainForm;

        public static ApplicationContext Start(Form first)
        {
            Go(first);
            return Instance;
        }

        public static void Go(Form next)
        {
            var previous = Instance.MainForm;
            Instance.MainForm = next;
            next.Show();
            previous?.Close();
        }
    }
}
