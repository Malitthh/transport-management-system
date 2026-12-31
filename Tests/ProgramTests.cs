using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using Haulday.Tests.Support;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>
    /// Starts Haulday.exe itself and uses it from outside, through the same door as a screen reader.
    /// The other tests open single windows; only this one proves that they work together as a program.
    /// </summary>
    [Trait("Risk", "R6")]
    public class ProgramTests : TestDatabase
    {
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

        [Fact]
        public void Program_starts_signs_in_signs_out_and_ends()
        {
            var start = new ProcessStartInfo(typeof(App).Assembly.Location) { UseShellExecute = false };
            start.EnvironmentVariables["HAULDAY_DATABASE"] = Connection;
            using (var program = Process.Start(start))
            {
                try
                {
                    Type(program, "User name", "accountant");
                    Type(program, "Password", "accountant123");
                    Press(program, "Sign in");
                    Press(program, "Income");
                    Assert.NotNull(Find(program, "$9,825"));

                    Press(program, "Sign out");
                    Assert.NotNull(Find(program, "Sign in"));
                    Assert.False(program.HasExited);

                    Assert.True(program.CloseMainWindow());
                    Assert.True(program.WaitForExit((int)Patience.TotalMilliseconds), "The program did not end");
                    Assert.Equal(0, program.ExitCode);
                }
                finally
                {
                    if (!program.HasExited)
                        program.Kill();
                }
            }
        }

        private static void Type(Process program, string name, string text)
        {
            var box = Find(program, name, ValuePattern.Pattern);
            ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(text);
        }

        private static void Press(Process program, string name)
        {
            var button = Find(program, name, InvokePattern.Pattern);
            ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }

        // Looks again until the thing is there. A fixed wait would be too short on a slow day and too long on others.
        private static AutomationElement Find(Process program, string name, AutomationPattern pattern = null)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < Patience)
            {
                var found = AutomationElement.RootElement
                    .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, program.Id))
                    .Cast<AutomationElement>()
                    .SelectMany(window => window.FindAll(
                        TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name))
                        .Cast<AutomationElement>())
                    .FirstOrDefault(element => pattern == null || element.GetSupportedPatterns().Contains(pattern));
                if (found != null)
                    return found;
                Thread.Sleep(100);
            }
            throw new TimeoutException($"'{name}' did not appear");
        }
    }
}
