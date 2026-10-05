using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

class TestParser
{
    static void Main()
    {
        string sqlPath = @"C:\Users\HB Studio Dev\Desktop\backup_oticarenata_plain.sql";
        if (!File.Exists(sqlPath))
        {
            Console.WriteLine("File not found!");
            return;
        }

        Dictionary<string, long> tables = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        using (FileStream stream = File.OpenRead(sqlPath))
        {
            using (StreamReader reader = new StreamReader(stream))
            {
                string line;
                string currentCopyTable = null;

                while ((line = reader.ReadLine()) != null)
                {
                    string trimmed = line.Trim();

                    if (currentCopyTable != null)
                    {
                        if (trimmed == @"\." ||
                            trimmed.StartsWith("CREATE ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("ALTER ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("COPY ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("INSERT ", StringComparison.OrdinalIgnoreCase) ||
                            trimmed.StartsWith("SET ", StringComparison.OrdinalIgnoreCase))
                        {
                            currentCopyTable = null;
                        }
                        else
                        {
                            tables[currentCopyTable]++;
                            continue;
                        }
                    }

                    if (string.IsNullOrEmpty(trimmed)) continue;

                    System.Text.RegularExpressions.Match copyMatch = System.Text.RegularExpressions.Regex.Match(trimmed, @"COPY\s+(?:([^\s\(\""]+|\""[^\""]+\"")\.)?([^\s\(\""]+|\""[^\""]+\"")", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (copyMatch.Success)
                    {
                        string rawTbl = copyMatch.Groups[2].Value.Replace("\"", "").Trim();
                        if (rawTbl.Contains(".")) rawTbl = rawTbl.Split('.').Last();
                        currentCopyTable = rawTbl.ToLower();
                        if (!tables.ContainsKey(currentCopyTable)) tables[currentCopyTable] = 0;
                    }
                }
            }
        }

        Console.WriteLine(string.Format("TOTAL TABLES FOUND: {0}", tables.Count));
        Console.WriteLine("--- TOP 30 TABLES ---");
        foreach (KeyValuePair<string, long> kv in tables.OrderByDescending(x => x.Value).Take(30))
        {
            Console.WriteLine(string.Format("{0,-30}: {1,10:N0} rows", kv.Key, kv.Value));
        }
    }
}
