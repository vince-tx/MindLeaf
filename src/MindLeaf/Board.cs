using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace MindLeaf;

// Coordinates are in canvas units. A plain, unmoved single map retains the legacy format.
internal sealed class Board
{
    internal sealed record Map(Topic Root, double X, double Y);
    internal List<Map> Maps { get; } = new();
    internal Topic First => Maps[0].Root;
    internal Board(Topic tree) => Maps.Add(new Map(tree,0,0));
    Board() { }

    internal string Encode()
    {
        if (Maps.Count == 1 && Maps[0].X == 0 && Maps[0].Y == 0) return First.Encode();
        return JsonSerializer.Serialize(new { BoardVersion = 1, Maps },BoardOptions);
    }

    static readonly JsonSerializerOptions BoardOptions=new(Topic.Options) { MaxDepth=260 };
    internal static Board Decode(string json)
    {
        using var doc = JsonDocument.Parse(json,new JsonDocumentOptions { MaxDepth=BoardOptions.MaxDepth });
        var obj=doc.RootElement;
        if (obj.ValueKind!=JsonValueKind.Object) throw new FormatException("无效的画板");
        if (!obj.TryGetProperty("BoardVersion",out var version)) return new Board(Topic.Decode(json));
        if (!version.TryGetInt32(out int number) || number!=1 || !obj.TryGetProperty("Maps",out var maps) ||
            maps.ValueKind!=JsonValueKind.Array || maps.GetArrayLength() is 0 or >5000)
            throw new FormatException("画板版本或内容无效");
        var board=new Board();
        int count=0;
        static int Size(Topic n) => 1+n.Items.Sum(Size);
        foreach (var entry in maps.EnumerateArray())
        {
            if (entry.ValueKind!=JsonValueKind.Object || !entry.TryGetProperty("Root",out var tree) ||
                !entry.TryGetProperty("X",out var x) || !entry.TryGetProperty("Y",out var y) ||
                !x.TryGetDouble(out double left) || !y.TryGetDouble(out double top) ||
                !Valid(left,top)) throw new FormatException("无效的导图位置");
            var root=Topic.Decode(tree.GetRawText());
            count+=Size(root);
            if (count>5000) throw new FormatException("每个画板最多容纳 5000 个主题");
            board.Maps.Add(new Map(root,left,top));
        }
        return board;
    }

    internal static bool Valid(double x,double y) => Math.Abs(x)<=10000000 && Math.Abs(y)<=10000000;
    internal void Move(Topic tree,double x,double y)
    {
        int index=Maps.FindIndex(m=>m.Root==tree);
        if(index<0 || !Valid(x,y)) throw new ArgumentException("无效的导图位置");
        Maps[index]=new Map(tree,x,y);
    }
}
