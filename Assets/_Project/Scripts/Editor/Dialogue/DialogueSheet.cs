using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace Game.Editor.Dialogues
{
    // Keep the original package, styles, header rows and untouched cells intact.
    internal sealed class DialogueSheet
    {
        internal sealed class Row
        {
            internal int Number;
            internal readonly Dictionary<string, string> Fields = new();
            public string this[string key] { get => Fields[key]; set => Fields[key] = value; }
            public int Int(string key) => int.Parse(this[key]);
            public int Id => Int("Id");
        }

        private const string Page = "xl/worksheets/sheet1.xml";
        private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private readonly byte[] _original;
        private readonly string[] _shared;
        private readonly string[] _keys;
        private readonly Dictionary<int, int> _numbers = new();
        internal readonly string Path;
        internal readonly List<Row> Rows = new();
        internal Row Find(int id) => Rows.FirstOrDefault(row => row.Id == id);

        internal DialogueSheet(string path, string fields)
        {
            Path = path;
            _keys = fields.Split(' ');
            _original = File.ReadAllBytes(path);
            using var archive = new ZipArchive(new MemoryStream(_original));
            var strings = archive.GetEntry("xl/sharedStrings.xml");
            _shared = strings == null ? Array.Empty<string>() : Read(strings).Root.Elements(Ns + "si").Select(Text).ToArray();
            var data = Read(archive.GetEntry(Page)).Root.Element(Ns + "sheetData");
            var header = data.Elements().First();
            for (int i = 0; i < _keys.Length; i++)
                if (Value(Cell(header, i)) != _keys[i])
                    throw new InvalidDataException($"请检查 {path} 的 {_keys[i]} 列");
            foreach (var line in data.Elements(Ns + "row"))
            {
                int number = (int)line.Attribute("r");
                if (number < 4 || string.IsNullOrWhiteSpace(Value(Cell(line, 0)))) continue;
                if (Value(Cell(line, -1)).StartsWith("##")) continue;
                var row = new Row { Number = number };
                for (int i = 0; i < _keys.Length; i++)
                    row[_keys[i]] = Value(Cell(line, i));
                _numbers.Add(row.Id, number);
                Rows.Add(row);
            }
        }

        private static XDocument Read(ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            return XDocument.Load(stream);
        }

        private static string Text(XElement x) => string.Concat(x.Descendants(Ns + "t").Select(t => t.Value));
        private static XElement Cell(XElement line, int index) => line.Elements(Ns + "c")
            .FirstOrDefault(c => (string)c.Attribute("r") == $"{(char)('B' + index)}{line.Attribute("r").Value}");
        private string Value(XElement cell)
        {
            if (cell == null) return "";
            string value = (string)cell.Element(Ns + "v") ?? "";
            return (string)cell.Attribute("t") switch
            {
                "s" => _shared[int.Parse(value)],
                "inlineStr" => Text(cell),
                _ => value
            };
        }

        internal Row Add(params string[] values)
        {
            var row = new Row();
            row["Id"] = (Math.Max(_numbers.Keys.DefaultIfEmpty(0).Max(), Rows.Select(r => r.Id).DefaultIfEmpty(0).Max()) + 1).ToString();
            for (int i = 1; i < _keys.Length; i++) row[_keys[i]] = values[i-1];
            Rows.Add(row);
            return row;
        }

        internal void CheckVersion()
        {
            if (!_original.SequenceEqual(File.ReadAllBytes(Path)))
                throw new IOException($"文件已被外部修改，请重新加载后编辑。{Path}");
        }

        internal void Write(string destination)
        {
            File.WriteAllBytes(destination, _original);
            using var zip = ZipFile.Open(destination, ZipArchiveMode.Update);
            var page = zip.GetEntry(Page);
            var xml = Read(page);
            var data = xml.Root.Element(Ns + "sheetData");
            var lines = data.Elements(Ns + "row").ToDictionary(x => (int)x.Attribute("r"));
            int number = lines.Keys.Max();
            foreach (var pair in _numbers)
                if (Find(pair.Key) == null) lines[pair.Value].Remove();
            foreach (var row in Rows)
            {
                int n = row.Number == 0 ? ++number : row.Number;
                if (!lines.TryGetValue(n, out var line))
                {
                    line = new XElement(Ns + "row", new XAttribute("r", n));
                    data.Add(line);
                }
                for (int i = 0; i < _keys.Length; i++)
                {
                    string key = _keys[i], value = row[key];
                    var cell = Cell(line, i);
                    if (Value(cell) == value) continue;
                    if (cell == null)
                    {
                        cell = new XElement(Ns + "c", new XAttribute("r", $"{(char)('B'+i)}{n}"));
                        var next = line.Elements(Ns + "c").FirstOrDefault(c => c.Attribute("r").Value[0] > 'B' + i);
                        if (next == null) line.Add(cell);
                        else next.AddBeforeSelf(cell);
                    }
                    if (cell.Element(Ns + "f") != null) throw new InvalidDataException("不覆盖公式单元格");
                    cell.RemoveNodes();
                    bool numeric = key.EndsWith("Id", StringComparison.Ordinal);
                    cell.SetAttributeValue("t", numeric ? "n" : "inlineStr");
                    cell.Add(numeric ? new XElement(Ns + "v", value) :
                        new XElement(Ns + "is", new XElement(Ns + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), value)));
                }
            }
            xml.Root.Element(Ns + "dimension")?.SetAttributeValue("ref", $"A1:{(char)('A'+_keys.Length)}{number}");
            page.Delete();
            using var output = zip.CreateEntry(Page).Open();
            xml.Save(output, SaveOptions.DisableFormatting);
        }
    }
}
