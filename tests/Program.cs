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
var clicks = new NodeClicks();
bool Click(Topic node, long time, double x = 10) => clicks.Click(node, x, 10, time, 500);
Assert(!Click(demo, 0) && Click(demo, 200, 12), "Double click with pointer jitter");
Assert(!Click(demo, 300), "Triple click");
Assert(!Click(demo.Items[0], 350), "Different node");
Assert(!Click(demo.Items[0], 900), "Expired click");
Assert(!Click(demo.Items[0], 950, 32), "Different location");
clicks.Reset();
Assert(!Click(demo.Items[0], 1000, 32), "Drag cancelled click");
Assert(sample.Note == null && sample.Done == null, "Legacy document metadata");
Assert(!sample.Encode().Contains("\"Done\"") && !sample.Encode().Contains("\"Note\""), "Keep legacy JSON compact");
var details = new Topic("工作", new Topic("待办") { Done=false }, new Topic("完成") { Done=true }) { Note="中文\ncheck 🌿" };
var loaded = Topic.Decode(details.Encode());
Assert(loaded.Note==details.Note && loaded.Items[0].Done==false && loaded.Items[1].Done==true,"Task and note persistence");
try { Topic.Decode(new Topic("bad"){ Note=new string('n',8001) }.Encode()); throw new Exception("Oversized note"); }
catch (FormatException) { }
var board=Board.Decode(sample.Encode());
Assert(board.Maps.Count==1 && board.Encode()==sample.Encode(),"Single map backward compatibility");
board.Move(board.First,-123.5,260);
board.Maps.Add(new Board.Map(details,900,-500.25));
var reopened=Board.Decode(board.Encode());
Assert(reopened.Encode()==board.Encode() && reopened.Maps.Count==2,"Board round trip");
Assert(reopened.Maps[0].X==-123.5 && reopened.Maps[1].Y==-500.25 && reopened.Maps[1].Root.Items[0].Done==false,"Map positions and metadata");
foreach(var json in new[]{
    """{"BoardVersion":1,"Maps":[]}""",
    """{"BoardVersion":9,"Maps":[{}]}""",
    """{"BoardVersion":1,"Maps":[{"X":0,"Y":1e400,"Root":{"Text":"bad"}}]}""",
    """{"BoardVersion":1,"Maps":[{"X":0,"Y":10,"Root":{"Text":" "}}]}"""})
{
    try { Board.Decode(json); throw new Exception("Invalid board accepted"); }
    catch (FormatException) { }
}
clicks.Reset();
Assert(!clicks.Click(null,1,1,20,500) && !clicks.Click(null,2,2,210,500),"Ignore double click on empty space");
Assert(!Click(demo,300) && !clicks.Click(null,10,10,400,500) && !Click(demo,450) && Click(demo,550),
    "Background click resets node double click");
Console.WriteLine("MindLeaf board, model, click and metadata checks passed.");
