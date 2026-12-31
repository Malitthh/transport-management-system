using System;
using System.Windows.Input;

namespace Haulday.Ui.Models
{
    /// <summary>Lets a button on the screen call a method of a model.</summary>
    internal sealed class Command : ICommand
    {
        private readonly Action _run;

        public Command(Action run) => _run = run;

        // Buttons here are hidden when they make no sense, so none is ever switched off.
        event EventHandler ICommand.CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object parameter) => true;

        public void Execute(object parameter) => _run();
    }
}
