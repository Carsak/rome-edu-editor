using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace EDU_tool;

public sealed partial class EduFileService
{
    public IReadOnlyList<string> FindEduFiles(string root)
    {
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
        var results = new List<string>();
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            try
            {
                results.AddRange(Directory.EnumerateFiles(directory, "export_descr_unit.txt"));
                foreach (var child in Directory.EnumerateDirectories(directory)) pending.Push(child);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        return results.OrderBy(p => p.Count(c => c is '\\' or '/')).ThenBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public int CountCavalryUnits(string path) => ParseBlocks(ReadDocument(path).Text).Count(IsEditableCavalry);

    public EduCopyResult CreateModifiedCopy(string sourcePath, decimal recruitmentMultiplier, int minimumRecruitmentCost,
        decimal upkeepMultiplier, int minimumUpkeep)
    {
        if (recruitmentMultiplier < 0 || upkeepMultiplier < 0) throw new ArgumentOutOfRangeException(nameof(recruitmentMultiplier));
        if (minimumRecruitmentCost < 0) throw new ArgumentOutOfRangeException(nameof(minimumRecruitmentCost));
        if (minimumUpkeep < 0) throw new ArgumentOutOfRangeException(nameof(minimumUpkeep));
        var document = ReadDocument(sourcePath);
        var blocks = ParseBlocks(document.Text);
        var modified = 0;
        foreach (var block in blocks.Where(IsEditableCavalry))
            if (TryUpdateCost(block, recruitmentMultiplier, minimumRecruitmentCost, upkeepMultiplier, minimumUpkeep)) modified++;
        if (modified == 0) throw new InvalidDataException("Нет кавалерийских записей с корректной строкой stat_cost.");

        var outputDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EDU-tool", "Exports", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(outputDirectory);
        var outputPath = Path.Combine(outputDirectory, "export_descr_unit.txt");
        File.WriteAllBytes(outputPath, document.Encoding.GetBytes(string.Concat(blocks.Select(b => b.Text))));
        return new EduCopyResult(outputPath, modified);
    }

    private static bool IsEditableCavalry(EduBlock block) =>
        CategoryRegex().IsMatch(block.Text) && !GeneralUnitAttributeRegex().IsMatch(block.Text);

    private static bool TryUpdateCost(EduBlock block, decimal recruitmentMultiplier, int minimumRecruitmentCost,
        decimal upkeepMultiplier, int minimumUpkeep)
    {
        var match = StatCostRegex().Match(block.Text);
        if (!match.Success) return false;
        var values = match.Groups["values"].Value.Split(',');
        if (values.Length < 3 || !TryScale(values[1], recruitmentMultiplier, minimumRecruitmentCost, out values[1]) ||
            !TryScale(values[2], upkeepMultiplier, minimumUpkeep, out values[2])) return false;
        var replacement = match.Groups["prefix"].Value + string.Join(',', values);
        block.Text = block.Text[..match.Index] + replacement + block.Text[(match.Index + match.Length)..];
        return true;
    }

    private static bool TryScale(string token, decimal multiplier, int minimum, out string result)
    {
        var trimmed = token.Trim();
        if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) { result = token; return false; }
        var scaled = Math.Max(minimum, decimal.Round(value * multiplier, 0, MidpointRounding.AwayFromZero));
        var leading = token[..(token.Length - token.TrimStart().Length)];
        var trailing = token[token.TrimEnd().Length..];
        result = leading + scaled.ToString(CultureInfo.InvariantCulture) + trailing;
        return true;
    }

    private static List<EduBlock> ParseBlocks(string text)
    {
        var starts = TypeLineRegex().Matches(text).Select(m => m.Index).ToList();
        if (starts.Count == 0) return [new EduBlock(text)];
        var blocks = new List<EduBlock> { new(text[..starts[0]]) };
        for (var i = 0; i < starts.Count; i++)
        {
            var end = i + 1 < starts.Count ? starts[i + 1] : text.Length;
            blocks.Add(new EduBlock(text[starts[i]..end]));
        }
        return blocks;
    }

    private static TextDocument ReadDocument(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return new(Encoding.UTF8.GetString(bytes), new UTF8Encoding(true));
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return new(Encoding.Unicode.GetString(bytes), Encoding.Unicode);
        // Latin-1 preserves every original byte in legacy, non-Unicode EDU files.
        return new(Encoding.Latin1.GetString(bytes), Encoding.Latin1);
    }

    [GeneratedRegex(@"(?im)^\s*type\s+.+$")] private static partial Regex TypeLineRegex();
    [GeneratedRegex(@"(?im)^\s*category\s+cavalry\s*(?:;.*)?$")] private static partial Regex CategoryRegex();
    [GeneratedRegex(@"(?im)^\s*attributes\s+[^;\r\n]*\bgeneral_unit\b")]
    private static partial Regex GeneralUnitAttributeRegex();
    [GeneratedRegex(@"(?im)^(?<prefix>\s*stat_cost\s+)(?<values>[^\r\n]+)")] private static partial Regex StatCostRegex();

    private sealed class EduBlock(string text) { public string Text { get; set; } = text; }
    private sealed record TextDocument(string Text, Encoding Encoding);
}

public sealed record EduCopyResult(string OutputPath, int ModifiedUnits);
