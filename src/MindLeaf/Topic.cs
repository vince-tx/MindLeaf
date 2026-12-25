using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace MindLeaf;

public class Topic
{
    public string Text { get; set; } = "新主题";
    public List<Topic> Items { get; set; } = new();
    public bool Fold { get; set; }
    public int Side { get; set; }
    public int Color { get; set; } = -1;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Note { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Done { get; set; }
    public Topic() { }
    public Topic(string name, params Topic[] children) { Text = name; Items.AddRange(children); }
    internal Topic? Parent;
    internal bool IsRoot => Parent == null;
    internal Topic Tree => Parent?.Tree ?? this;
    internal double X, Y, W, H, Span;
    internal int Dir, Hue, Depth;
    internal bool Visible;
    internal bool Under(Topic t)
    {
        for (Topic? n = this; n != null; n = n.Parent) if (n == t) return true;
        return false;
    }
    internal static Topic Demo() => new("周末去露营",
        new Topic("营地选择", new("湖畔松林"), new("日落观景台")) { Side = -1, Color = 0 },
        new Topic("装备清单", new("帐篷和睡袋"), new("营灯 · 充电宝"), new("折叠桌椅")) { Side = 1, Color = 1 },
        new Topic("营地美食", new("手冲咖啡"), new("炭烤蔬菜"), new("烤棉花糖")) { Side = -1, Color = 2 },
        new Topic("一起玩", new("林间徒步"), new("星空摄影")) { Side = 1, Color = 3 });
    internal static readonly JsonSerializerOptions Options = new() { MaxDepth = 256 };
    internal string Encode() => JsonSerializer.Serialize(this, Options);
    internal static Topic Decode(string s)
    {
        var t = JsonSerializer.Deserialize<Topic>(s, Options) ?? throw new FormatException();
        using var doc = JsonDocument.Parse(s, new JsonDocumentOptions { MaxDepth = 256 });
        int count = 0;
        void Check(JsonElement e)
        {
            if (++count > 5000 || !e.TryGetProperty("Text", out var v) || string.IsNullOrWhiteSpace(v.GetString()) || v.GetString()!.Length > 500)
                throw new FormatException("导图内容无效或超出范围");
            if (e.TryGetProperty("Items", out var items)) foreach (var c in items.EnumerateArray()) Check(c);
            if (e.TryGetProperty("Note", out var note) && note.GetString()?.Length > 8000)
                throw new FormatException("备注不能超过 8000 字");
        }
        Check(doc.RootElement); return t;
    }
}
