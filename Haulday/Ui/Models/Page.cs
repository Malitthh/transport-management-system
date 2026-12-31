namespace Haulday.Ui.Models
{
    /// <summary>What every page shows at the top: a headline, a line below it and one main action.</summary>
    internal abstract class Page : Observable
    {
        private string _headline;
        private string _subline;

        public string Headline { get => _headline; protected set => Set(ref _headline, value); }
        public string Subline { get => _subline; protected set => Set(ref _subline, value); }
        public string ActionText { get; protected set; }
        public Command Action { get; protected set; }
        public bool HasAction => Action != null;
    }

    /// <summary>Shown instead of a page that cannot be opened, for example after a role was taken away.</summary>
    internal sealed class ProblemPage : Page
    {
        public ProblemPage(string message)
        {
            Headline = "Not available";
            Subline = message;
        }
    }
}
