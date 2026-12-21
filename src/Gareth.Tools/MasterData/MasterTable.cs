using Gareth.Shared.MasterData;
using System.Buffers.Binary;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Gareth.Tools.MasterData;

public sealed class MasterTable(byte[] data)
{
    private const int FirstSlotOffset = 4;
    private const int SlotLength = 2;

    private static readonly JsonWriterOptions WriterOptions = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public int WriteJson(MasterTableLayout layout, Stream output)
    {
        try
        {
            var rows = Rows();
            using var writer = new Utf8JsonWriter(output, WriterOptions);
            writer.WriteStartArray();
            foreach (var row in rows)
            {
                writer.WriteStartObject();
                foreach (var column in layout.Columns)
                {
                    WriteColumn(writer, column, FieldAt(row, column.Slot));
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            return rows.Count;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidDataException($"{layout.Name} is damaged.", exception);
        }
    }

    private void WriteColumn(Utf8JsonWriter writer, MasterColumn column, int? field)
    {
        switch (column.Type)
        {
            case MasterColumnType.Text:
                writer.WriteString(column.Name, field is { } text ? TextAt(text) : null);
                break;
            case MasterColumnType.LongNumber:
                writer.WriteNumber(column.Name, field is { } number ? BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(number)) : 0);
                break;
            case MasterColumnType.RealNumber:
                writer.WriteNumber(column.Name, field is { } real ? BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(real)) : 0);
                break;
            case MasterColumnType.Flag:
                writer.WriteBoolean(column.Name, field is { } flag && data.AsSpan(flag)[0] != 0);
                break;
            default:
                writer.WriteNumber(column.Name, field is { } whole ? Int32At(whole) : 0);
                break;
        }
    }

    private List<int> Rows()
    {
        var rows = new List<int>();
        if (FieldAt(Follow(0), 0) is { } field)
        {
            var vector = Follow(field);
            var count = Int32At(vector);
            for (var index = 0; index < count; index++)
            {
                rows.Add(Follow(vector + sizeof(int) + (index * sizeof(int))));
            }
        }

        return rows;
    }

    private int? FieldAt(int table, int slot)
    {
        var slots = table - Int32At(table);
        var offset = FirstSlotOffset + (slot * SlotLength);
        if (offset >= UInt16At(slots))
        {
            return null;
        }

        var field = UInt16At(slots + offset);
        return field == 0 ? null : table + field;
    }

    private string TextAt(int field)
    {
        var text = Follow(field);
        return Encoding.UTF8.GetString(data.AsSpan(text + sizeof(int), Int32At(text)));
    }

    private int Follow(int position) => position + Int32At(position);

    private int Int32At(int position) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));

    private ushort UInt16At(int position) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(position));
}
