using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Haulday.Tests.Support;
using Xunit;

namespace Haulday.Tests
{
    /// <summary>The repo checks itself: code style, and that every test serves a risk in the strategy.</summary>
    [Trait("Category", "Rules")]
    public class RepoRulesTests
    {
        [Fact]
        public void Source_files_follow_the_writing_rules()
        {
            var problems = Directory.EnumerateFiles(Repo.Root, "*.cs", SearchOption.AllDirectories)
                .Where(path => !Regex.IsMatch(path, @"[\\/](bin|obj|packages)[\\/]"))
                .SelectMany(path => CodeRules.Check(path.Substring(Repo.Root.Length + 1), File.ReadAllLines(path)));

            Assert.Empty(problems);
        }

        [Fact]
        public void Screen_files_have_no_long_lines()
        {
            var app = Path.Combine(Repo.Root, "Haulday");
            var screens = Directory.EnumerateFiles(app, "*.xaml", SearchOption.AllDirectories)
                .Where(path => !Regex.IsMatch(path, @"[\\/](bin|obj)[\\/]"));

            Assert.All(screens, path => Assert.DoesNotContain(
                File.ReadAllLines(path), line => line.Length > CodeRules.MaxLineLength));
        }

        [Theory]
        [InlineData("// one\n// two\n// three\nvar x = 1;", "comment of 3 lines")]
        [InlineData("// TODO later\nvar x = 1;", "leftover")]
        [InlineData("// var x = 1;\nvar y = 2;", "leftover")]
        [InlineData("// a\n// b\n// c\n// d\n// e\n// f\nclass A { }", "comment of 6 lines")]
        public void Writing_rules_catch_bad_code(string code, string expected) =>
            Assert.Contains(expected, Assert.Single(CodeRules.Check("Sample.cs", code.Split('\n'))));

        [Fact]
        public void Every_risk_has_a_test_and_every_test_has_a_risk()
        {
            var strategy = File.ReadAllText(Path.Combine(Repo.Root, "docs", "TEST-STRATEGY.md"));
            var risks = Regex.Matches(strategy, @"^\| (R\d+) \|", RegexOptions.Multiline)
                .Cast<Match>().Select(row => row.Groups[1].Value);
            var tests = typeof(RepoRulesTests).Assembly.GetTypes()
                .Where(type => type != typeof(RepoRulesTests))
                .SelectMany(type => type.GetMethods())
                .Where(method => method.IsDefined(typeof(FactAttribute), true))
                .ToList();

            Assert.All(tests, test => Assert.NotEmpty(RisksOf(test)));
            Assert.Equal(risks.OrderBy(risk => risk), tests.SelectMany(RisksOf).Distinct().OrderBy(risk => risk));
        }

        private static IEnumerable<string> RisksOf(MethodInfo test) =>
            test.GetCustomAttributesData().Concat(test.DeclaringType.GetCustomAttributesData())
                .Where(data => data.AttributeType == typeof(TraitAttribute))
                .Where(data => (string)data.ConstructorArguments[0].Value == "Risk")
                .Select(data => (string)data.ConstructorArguments[1].Value);
    }
}
