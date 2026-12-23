#!/usr/bin/env dotnet

using System.Diagnostics;
using System.Globalization;
using System.Xml.Linq;
using Gareth.Scripts.Providers;

const string ResultFile = "coverage.cobertura.xml";
const double MinimumBranchCoverage = 90.0;
const int CoverageBelowMinimumExitCode = 3;
var reportDirectory = Path.Combine("artifacts", "coverage");
string[] scriptDirectories = ["scripts", Path.Combine(".github", "scripts")];

var root = RepositoryRoot();
RepositoryFileProvider.MoveInto(root);

Run("tool", "restore");

var thisScript = AppContext.GetData("EntryPointFilePath") as string;
foreach (var script in scriptDirectories
    .SelectMany(directory => RepositoryFileProvider.FilesIn(directory, "*.cs"))
    .Where(script => Path.GetFullPath(script) != thisScript))
{
    var buildExitCode = Run("build", script);
    if (buildExitCode != 0)
    {
        return buildExitCode;
    }
}

foreach (var staleResult in RepositoryFileProvider.DirectoriesIn("tests")
    .Select(project => Path.Combine(project, "bin", "TestResults", ResultFile))
    .Where(RepositoryFileProvider.FileExists))
{
    RepositoryFileProvider.DeleteFile(staleResult);
}

RepositoryFileProvider.DeleteDirectory(reportDirectory);

var testExitCode = Run(
    "test",
    "--coverage",
    "--coverage-output-format", "cobertura",
    "--coverage-output", ResultFile,
    "--coverage-settings", Path.Combine(root, "tests", "CodeCoverage.xml"));

var reportExitCode = Run(
    "reportgenerator",
    $"-reports:{Path.Combine("tests", "*", "bin", "TestResults", ResultFile)}",
    $"-targetdir:{reportDirectory}",
    "-reporttypes:Html;TextSummary;MarkdownSummaryGithub;Cobertura",
    "-assemblyfilters:+Gareth*;-Gareth.Testing;-*.Tests",
    "-filefilters:-*/obj/*",
    "-title:Gareth");

if (reportExitCode != 0)
{
    return reportExitCode;
}

var summary = RepositoryFileProvider.ReadLines(Path.Combine(reportDirectory, "Summary.txt")).TakeWhile(line => line.Length > 0);
Console.WriteLine();
Console.WriteLine(string.Join(Environment.NewLine, summary));

var report = Path.Combine(root, reportDirectory, "index.html");
Console.WriteLine($"HTML report: {report}");

var cobertura = XDocument.Load(Path.Combine(reportDirectory, "Cobertura.xml"));
var lineCoverage = PercentOf(cobertura, "line-rate");
var branchCoverage = PercentOf(cobertura, "branch-rate");

var badgeDirectory = Path.Combine(reportDirectory, "badges");
RepositoryFileProvider.WriteFile(Path.Combine(badgeDirectory, "line-coverage.svg"), Badge("line coverage", lineCoverage));
RepositoryFileProvider.WriteFile(Path.Combine(badgeDirectory, "branch-coverage.svg"), Badge("branch coverage", branchCoverage));

if (args.Contains("--open"))
{
    Process.Start(new ProcessStartInfo(report) { UseShellExecute = true });
}

if (testExitCode != 0)
{
    return testExitCode;
}

var assemblies = cobertura.Descendants("package")
    .Select(package => (Name: package.Attribute("name")?.Value ?? "?", Branch: PercentOf(package, "branch-rate")))
    .OrderBy(assembly => assembly.Name, StringComparer.Ordinal)
    .ToList();

Console.WriteLine();
foreach (var (name, branch) in assemblies)
{
    Console.WriteLine($"  {name,-24} {branch,5:0.0}% branch coverage");
}

var belowMinimum = assemblies.Where(assembly => assembly.Branch < MinimumBranchCoverage).ToList();
if (branchCoverage < MinimumBranchCoverage || belowMinimum.Count > 0)
{
    Console.Error.WriteLine(
        $"Coverage gate failed: every assembly needs {MinimumBranchCoverage:0}% branch coverage, and so does the whole. " +
        $"The whole has {branchCoverage:0.0}%{string.Concat(belowMinimum.Select(assembly => $"; {assembly.Name} has {assembly.Branch:0.0}%"))}.");
    return CoverageBelowMinimumExitCode;
}

Console.WriteLine(
    $"Coverage gate passed: branch coverage is {branchCoverage:0.0}%, and every assembly has at least {MinimumBranchCoverage:0}%.");

return 0;

static double PercentOf(XContainer report, string rateAttribute)
{
    var element = report as XElement ?? (report as XDocument)?.Root;
    var rate = element?.Attribute(rateAttribute)?.Value
        ?? throw new InvalidOperationException($"The merged Cobertura report has no {rateAttribute}.");

    return double.Parse(rate, CultureInfo.InvariantCulture) * 100;
}

static string Badge(string label, double percent)
{
    const int CharacterWidth = 7;
    const int Padding = 10;

    var value = percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    var color = percent >= MinimumBranchCoverage ? "#4c1" : percent >= MinimumBranchCoverage - 10 ? "#dfb317" : "#e05d44";
    var labelWidth = label.Length * CharacterWidth + Padding;
    var valueWidth = value.Length * CharacterWidth + Padding;
    var width = labelWidth + valueWidth;

    return $"""
        <svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="20" role="img" aria-label="{label}: {value}">
          <title>{label}: {value}</title>
          <linearGradient id="shine" x2="0" y2="100%"><stop offset="0" stop-color="#bbb" stop-opacity=".1"/><stop offset="1" stop-opacity=".1"/></linearGradient>
          <clipPath id="round"><rect width="{width}" height="20" rx="3" fill="#fff"/></clipPath>
          <g clip-path="url(#round)">
            <rect width="{labelWidth}" height="20" fill="#555"/>
            <rect x="{labelWidth}" width="{valueWidth}" height="20" fill="{color}"/>
            <rect width="{width}" height="20" fill="url(#shine)"/>
          </g>
          <g fill="#fff" text-anchor="middle" font-family="Verdana,Geneva,DejaVu Sans,sans-serif" font-size="11">
            <text x="{labelWidth / 2.0}" y="15" fill="#010101" fill-opacity=".3">{label}</text>
            <text x="{labelWidth / 2.0}" y="14">{label}</text>
            <text x="{labelWidth + valueWidth / 2.0}" y="15" fill="#010101" fill-opacity=".3">{value}</text>
            <text x="{labelWidth + valueWidth / 2.0}" y="14">{value}</text>
          </g>
        </svg>

        """;
}

static int Run(params string[] arguments)
{
    var startInfo = new ProcessStartInfo("dotnet");
    foreach (var argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    using var process = Process.Start(startInfo)!;
    process.WaitForExit();

    return process.ExitCode;
}

static string RepositoryRoot()
{
    var start = AppContext.GetData("EntryPointFileDirectoryPath") as string ?? RepositoryFileProvider.CurrentDirectory();

    for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
    {
        if (RepositoryFileProvider.FileExists(Path.Combine(directory.FullName, "Gareth.slnx")))
        {
            return directory.FullName;
        }
    }

    throw new InvalidOperationException($"Gareth.slnx was not found above {start}.");
}

namespace Gareth.Scripts.Providers
{
    file static class RepositoryFileProvider
    {
        public static string CurrentDirectory() => Directory.GetCurrentDirectory();

        public static void MoveInto(string directory) => Directory.SetCurrentDirectory(directory);

        public static IEnumerable<string> DirectoriesIn(string directory) => Directory.EnumerateDirectories(directory);

        public static IEnumerable<string> FilesIn(string directory, string pattern) => Directory.EnumerateFiles(directory, pattern);

        public static bool FileExists(string path) => File.Exists(path);

        public static void DeleteFile(string path) => File.Delete(path);

        public static void DeleteDirectory(string directory)
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        public static IEnumerable<string> ReadLines(string path) => File.ReadLines(path);

        public static void WriteFile(string path, string contents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, contents);
        }
    }
}
