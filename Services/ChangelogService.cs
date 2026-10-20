using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace NoBorders.Services
{
    public sealed record ChangelogSection(string Heading, List<string> Bullets);

    public sealed record ChangelogEntry(string Version, string Date, List<ChangelogSection> Sections);

    public static class ChangelogService
    {
        private static readonly Lazy<List<ChangelogEntry>> _entries = new(Parse);

        public static List<ChangelogEntry> Entries => _entries.Value;

        private static List<ChangelogEntry> Parse()
        {
            var result = new List<ChangelogEntry>();

            var asm = Assembly.GetExecutingAssembly();
            using Stream? stream = asm.GetManifestResourceStream("NoBorders.CHANGELOG.md");
            if (stream == null) return result;

            using var reader = new StreamReader(stream);
            string text = reader.ReadToEnd();

            ChangelogEntry? currentEntry = null;
            ChangelogSection? currentSection = null;

            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.TrimEnd('\r');

                if (line.StartsWith("## v"))
                {
                    string header = line[3..].Trim();
                    int dashIndex = header.IndexOf('—');
                    string version = dashIndex >= 0 ? header[..dashIndex].Trim() : header;
                    string date = dashIndex >= 0 ? header[(dashIndex + 1)..].Trim() : string.Empty;

                    currentEntry = new ChangelogEntry(version, date, new List<ChangelogSection>());
                    currentSection = null;
                    result.Add(currentEntry);
                }
                else if (line.StartsWith("### ") && currentEntry != null)
                {
                    currentSection = new ChangelogSection(line[4..].Trim(), new List<string>());
                    currentEntry.Sections.Add(currentSection);
                }
                else if (line.TrimStart().StartsWith("- ") && currentSection != null)
                {
                    string bullet = line.TrimStart()[2..].Trim();
                    currentSection.Bullets.Add(bullet);
                }
                else if (line.StartsWith("  ") && currentSection?.Bullets.Count > 0)
                {
                    int lastIndex = currentSection.Bullets.Count - 1;
                    currentSection.Bullets[lastIndex] += " " + line.Trim();
                }
            }

            return result;
        }
    }
}
