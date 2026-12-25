using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.System;
using A = Microsoft.UI.Xaml.HorizontalAlignment;
using V = Microsoft.UI.Xaml.VerticalAlignment;
using Path = System.IO.Path;
namespace MindLeaf;

partial class Editor
{
    sealed class Document(Board board, string? path, bool unsaved)
    {
        internal Board Board = board;
        internal Topic Selection = board.First;
        internal Topic? Focus;
        internal string? File = path;
        internal string Saved = unsaved ? "" : board.Encode();
        internal readonly string Draft = NewDraft();
        internal readonly List<Snapshot> Undo = new(), Redo = new();
        internal double X, Y, Zoom = 1;
        internal (double X, double Y, double Z)? Prior;
        internal string Name => File == null ? Board.First.Text : Path.GetFileNameWithoutExtension(File);
    }
    Document current = new(new Board(Topic.Demo()), null, false);
    readonly List<Document> documents = new();
    Board board { get => current.Board; set => current.Board = value; }
    Topic root => board.First;
    Topic sel { get => current.Selection; set => current.Selection = value; }
    Topic? focus { get => current.Focus; set => current.Focus = value; }
    string? file { get => current.File; set => current.File = value; }
    string saved { get => current.Saved; set => current.Saved = value; }
    string draft => current.Draft;
    List<Snapshot> undo => current.Undo;
    List<Snapshot> redo => current.Redo;
    double dx { get => current.X; set => current.X = value; }
    double dy { get => current.Y; set => current.Y = value; }
    double zoom { get => current.Zoom; set => current.Zoom = value; }
    (double X,double Y,double Z)? priorView { get => current.Prior; set => current.Prior = value; }

    readonly StackPanel tabs = Row(4);
    readonly Dictionary<Document,TextBlock> captions = new();
    readonly Button tabMenu=Btn("\uE70D","所有标签页",()=>{});
    Button newTab=null!;
    readonly Grid tabArea=new() { Margin=new Thickness(6,0,4,0) };
    void InitTabBar(Grid head)
    {
        Grid.SetColumn(tabArea,1); head.Children.Add(tabArea);
        tabArea.ColumnDefinitions.Add(new() { Width=GridLength.Auto });
        tabArea.ColumnDefinitions.Add(new());
        var tools=Row(2); tabArea.Children.Add(tools);
        tools.Children.Add(tabs);
        newTab=Btn("\uE710","新建标签页  Ctrl+T",()=>_ = Load(true));
        tools.Children.Add(newTab); tools.Children.Add(tabMenu);
        var grip=new Grid { Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        Grid.SetColumn(grip,1); tabArea.Children.Add(grip); SetTitleBar(grip);
        tabArea.SizeChanged+=(_,_)=>SizeTabs();
        var fly = new MenuFlyout();
        fly.Opening += (_,_) => {
            fly.Items.Clear();
            foreach (var doc in documents)
            {
                var item = new MenuFlyoutItem { Text = (doc == current ? "✓  " : "") + doc.Name };
                item.Click += (_,_) => SwitchTo(doc);
                fly.Items.Add(item);
            }
            if (newTab.Visibility==Visibility.Collapsed)
            {
                var add=new MenuFlyoutItem { Text="新建标签页    Ctrl+T" };
                add.Click+=(_,_)=>_ = Load(true); fly.Items.Add(add);
            }
        };
        tabMenu.Flyout=fly;
    }
    void SizeTabs()
    {
        // Leave empty title-bar space for moving the window even with many tabs.
        double width=tabArea.ActualWidth;
        bool compact=width<190;
        tabMenu.Visibility=documents.Count>1 || compact ? Visibility.Visible : Visibility.Collapsed;
        newTab.Visibility=compact ? Visibility.Collapsed : Visibility.Visible;
        double buttons=(compact?0:38)+(tabMenu.Visibility==Visibility.Visible?38:0);
        double available=Math.Max(0,width-buttons-(width>=270?64:28));
        if (documents.Count==0 || tabs.Children.Count!=documents.Count) return;
        int count=Math.Clamp((int)(available/132),1,documents.Count);
        int first=Math.Clamp(documents.IndexOf(current)-count/2,0,documents.Count-count);
        double maxLabel=Math.Clamp(available/count-66,20,146);
        for(int i=0;i<documents.Count;i++)
        {
            bool visible=available>=86 && i>=first && i<first+count;
            tabs.Children[i].Visibility=visible ? Visibility.Visible : Visibility.Collapsed;
            captions[documents[i]].MaxWidth=maxLabel;
        }
    }
    void InitWorkspace(Grid body)
    {
        documents.Add(current);
        InitDetails(body);
        InitNavigator();
        BuildTabs();
    }
    void BuildTabs()
    {
        tabs.Children.Clear(); captions.Clear();
        foreach (var doc in documents)
        {
            var row = Row(0);
            var active = doc == current;
            var tab = new Border { Child=row, CornerRadius=new CornerRadius(9),
                Background=active ? Brush(dark ? "324F55" : "DCF3EF") : null };
            var select = Btn("", doc.Name, ()=>SwitchTo(doc), doc.Name);
            var text = (TextBlock)((StackPanel)select.Content).Children[0];
            captions[doc] = text;
            if (!active && doc.Board.Encode() != doc.Saved) text.Text = "•  "+doc.Name;
            text.MaxWidth=146; text.TextTrimming=TextTrimming.CharacterEllipsis;
            text.Foreground=active ? accentInk : secondary;
            var close = Btn("\uE711","关闭标签页  Ctrl+W",()=> _ = CloseTab(doc));
            close.Width=30; close.MinWidth=30;
            ((FontIcon)((StackPanel)close.Content).Children[0]).FontSize=11;
            row.Children.Add(select); row.Children.Add(close);
            tabs.Children.Add(tab);
        }
        SizeTabs();
    }
    void RefreshTab(bool dirty)
    {
        if (captions.TryGetValue(current,out var caption)) caption.Text = (dirty ? "•  " : "") + current.Name;
    }
    void FinishDocument()
    {
        FinishLine(false); Commit();
        if (finding) CloseFind();
        FlushDraft();
        EndDrag(); clicks.Reset(); group.Clear(); positions.Clear();
        noteSession = null;
    }
    void SwitchTo(Document doc, bool fresh = false)
    {
        if (doc == current || !documents.Contains(doc) || busy && !fresh) return;
        if (documents.Contains(current)) FinishDocument();
        current = doc;
        BuildTabs();
        if (fresh) Fit(); else Draw();
        if (saved == "") DraftSoon();
        paper.Focus(FocusState.Programmatic);
    }
    void OpenDocument(Topic tree,string? path,bool unsaved) => OpenDocument(new Board(tree),path,unsaved);
    void OpenDocument(Board tree,string? path,bool unsaved)
    {
        var doc = new Document(tree,path,unsaved);
        documents.Add(doc); SwitchTo(doc,true);
        if (path != null) Remember(path);
    }
    async Task CloseTab(Document doc)
    {
        if (busy || !documents.Contains(doc)) return;
        SwitchTo(doc);
        FinishDocument();
        if (!await Confirm()) return;
        timer.Stop();
        int index = documents.IndexOf(doc);
        documents.Remove(doc);
        if (documents.Count == 0) OpenDocument(new Topic("中心主题"),null,false);
        else SwitchTo(documents[Math.Min(index,documents.Count-1)]);
        DeleteDraft(doc);
    }
    static void DeleteDraft(Document doc)
    {
        try { File.Delete(doc.Draft); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    async Task CloseWorkspace()
    {
        if (busy || exiting) return;
        exiting = true;
        try
        {
            FinishDocument();
            foreach (var doc in documents.ToArray())
            {
                if (doc.Board.Encode() == doc.Saved) continue;
                SwitchTo(doc);
                if (!await Confirm()) return;
            }
            closing = true; DispatcherQueue.TryEnqueue(Close);
        }
        finally { exiting=false; }
    }
    bool exiting;
    bool WorkspaceKey(VirtualKey key, bool ctrl, bool shift)
    {
        if (!ctrl) return false;
        switch (key)
        {
            case VirtualKey.N when shift: AddMap(new Topic("中心主题"),null,true); break;
            case VirtualKey.T: _ = Load(true); break;
            case VirtualKey.W: _ = CloseTab(current); break;
            case VirtualKey.Tab: SwitchTo(documents[(documents.IndexOf(current)+documents.Count+(shift?-1:1))%documents.Count]); break;
            case VirtualKey.M: ToggleDetails(); break;
            case VirtualKey.S when notes.FocusState != FocusState.Unfocused: _ = Save(shift); break;
            default: return false;
        }
        return true;
    }
}
