using MindLeaf;
using System.Text.Json;

static void Assert(bool condition, string detail)
{
    if (!condition) throw new Exception(detail);
}
var demo = Topic.Demo();
demo.Items[0].Fold = true;
var saved = demo.Encode();
var copy = Topic.Decode(saved);
Assert(copy.Encode() == saved, "Round trip");
Assert(copy.Items[0].Fold && copy.Items[0].Side == -1, "Branch properties");
Assert(Topic.Decode("""{"Text":"中文 🪴"}""").Items.Count == 0, "Unicode leaf");
var sample = Topic.Decode(File.ReadAllText("examples/launch.leaf"));
Assert(sample.Items.Count == 4, "Bundled example");
foreach (string json in new[] { "null", "{}", """{"Text":" "}""", """{"Text":"A","Items":[null]}""", """{"Text":"root","Items":null}""", new Topic(new string('x',501)).Encode() })
{
    bool rejected = false;
    try { Topic.Decode(json); }
    catch (Exception e) when (e is FormatException or JsonException or InvalidOperationException) { rejected = true; }
    Assert(rejected, "Invalid file accepted");
}
Console.WriteLine("MindLeaf model checks passed.");
