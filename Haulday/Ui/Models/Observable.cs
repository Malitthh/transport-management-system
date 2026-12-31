using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Haulday.Ui.Models
{
    /// <summary>Tells the screen when a value changes, so no code has to update the screen by hand.</summary>
    internal abstract class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;
            field = value;
            Tell(name);
        }

        protected void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
