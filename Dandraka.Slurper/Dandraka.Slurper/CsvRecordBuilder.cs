using System.Collections.Generic;
using System.Text;

namespace Dandraka.Slurper;

// Assembles CSV records (RFC 4180 quoting) from physical lines; a quoted field may span lines.
internal sealed class CsvRecordBuilder
{
    private readonly char delimiter;
    private readonly List<string> fields = new List<string>();
    private readonly StringBuilder field = new StringBuilder();
    private bool inQuotes;

    public CsvRecordBuilder(char delimiter)
    {
        this.delimiter = delimiter;
    }

    // True while a quoted field is open and the next line continues it.
    public bool IsPending => inQuotes;

    // Returns the record if the line completes it, otherwise null.
    public string[] AddLine(string line)
    {
        if (inQuotes)
        {
            field.Append('\n');
        }

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c != '"')
                {
                    field.Append(c);
                }
                else if (i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = false;
                }
            }
            else if (c == '"' && field.Length == 0)
            {
                inQuotes = true;
            }
            else if (c == delimiter)
            {
                EndField();
            }
            else
            {
                field.Append(c);
            }
        }

        return inQuotes ? null : TakeRecord();
    }

    // Returns the record of an unterminated quoted field at end of input, or null if nothing is pending.
    public string[] Flush()
    {
        return inQuotes ? TakeRecord() : null;
    }

    private string[] TakeRecord()
    {
        EndField();
        var record = fields.ToArray();
        fields.Clear();
        inQuotes = false;
        return record;
    }

    private void EndField()
    {
        fields.Add(field.ToString());
        field.Clear();
    }
}
