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
    readonly Dictionary<Topic,Canvas> mapLayers = new();
    Canvas? movingLayer;
    bool detachOnDrop;
    string BoardStatus => board.Maps.Count == 1 ? $"{all.Count} 个主题" : $"{board.Maps.Count} 张导图   ·   {all.Count} 个主题";
    Point World(Point screen) => new((screen.X-OX)/zoom,(screen.Y-OY)/zoom);
    void InitBoardTools()
    {
        var tools=Row(2);
        var add=Btn("\uE710","在当前画板添加导图  Ctrl+Shift+N",()=>AddMap(new Topic("中心主题"),null,true),"添加导图");
        tools.Children.Add(add);
        tools.Children.Add(new Border { Background=edge,Width=1,Height=18,Margin=new Thickness(2,0,2,0) });
        var jump=Btn("\uE8FD","定位到导图",()=>{});
        var menu=new MenuFlyout();
        menu.Opening+=(_,_)=>{
            menu.Items.Clear();
            foreach(var map in board.Maps)
            {
                var tree=map.Root;
                var item=new MenuFlyoutItem { Text=(sel.Tree==tree ? "✓  " : "")+tree.Text };
                item.Click+=(_,_)=>{ Commit(); focus=null; SelectOnly(tree); Center(tree,true); Draw(); };
                menu.Items.Add(item);
            }
        };
        jump.Flyout=menu; tools.Children.Add(jump);
        var dock=new Border { Child=tools,Background=panel,BorderBrush=edge,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(13),Padding=new Thickness(4),Margin=new Thickness(14,0,14,18),
            HorizontalAlignment=A.Center,VerticalAlignment=V.Bottom };
        view.Children.Add(dock);
        view.SizeChanged+=(_,_)=>{
            bool narrow=view.ActualWidth<710;
            dock.HorizontalAlignment=narrow ? A.Left : A.Center;
            dock.Visibility=view.ActualWidth<375 ? Visibility.Collapsed : Visibility.Visible;
            status.Visibility=narrow ? Visibility.Collapsed : Visibility.Visible;
            ((StackPanel)add.Content).Children[1].Visibility=view.ActualWidth<485 ? Visibility.Collapsed : Visibility.Visible;
        };
    }

    void BoardMenu(Point p)
    {
        var location=World(p);
        var menu=new MenuFlyout();
        void Item(string text,Action action)
        {
            var item=new MenuFlyoutItem { Text=text };
            item.Click+=(_,_)=>action(); menu.Items.Add(item);
        }
        Item("在此新建导图",()=>AddMap(new Topic("中心主题"),location,true));
        Item("查看整个画板    Ctrl+0",Fit);
        menu.ShowAt(paper,p);
    }

    // Place automatic additions in the first free row below the selected map.
    // An explicit drop point is always in board coordinates, independent of zoom.
    void AddMap(Topic tree,Point? location,bool editTitle=false)
    {
        if (busy) return;
        Commit(); FinishLine(false);
        if (all.Count+TreeSize(tree)>5000) { status.Text="画板最多容纳 5000 个主题"; return; }
        if (location is Point requested && !Board.Valid(requested.X,requested.Y)) { status.Text="请在画板范围内添加导图"; return; }
        if (finding) CloseFind();
        focus=null; priorView=null;
        var snapshot=SnapshotNow();
        var previous=sel;
        board.Maps.Add(new Board.Map(tree,location?.X ?? 0,location?.Y ?? 0));
        Layout();
        if (location==null)
        {
            var bounds=all.Where(n=>n.Visible).GroupBy(n=>n.Tree).ToDictionary(g=>g.Key,g=>TopicBounds(g));
            var anchor=bounds[previous.Tree];
            var box=bounds[tree];
            double left=anchor.X+(anchor.Width-box.Width)/2, top=anchor.Bottom+90;
            foreach(var pair in bounds.OrderBy(p=>p.Value.Y))
            {
                if (pair.Key==tree) continue;
                var b=pair.Value;
                if (left+box.Width+60>b.Left && left<b.Right+60 && top+box.Height+60>b.Top && top<b.Bottom+60)
                    top=b.Bottom+90;
            }
            if (!Board.Valid(left-box.X,top-box.Y))
            {
                board.Maps.RemoveAt(board.Maps.Count-1); Draw(); status.Text="当前位置没有足够的空间"; return;
            }
            board.Move(tree,left-box.X,top-box.Y);
        }
        SelectOnly(tree);
        if (editTitle)
        {
            pending=snapshot; prior=previous;
            if (location==null) Fit(); else Draw();
            if (zoom<.55) Center(tree,false);
            Edit();
        }
        else
        {
            Push(snapshot); Fit();
        }
    }
    void DeleteMap(Topic tree)
    {
        Before();
        board.Maps.RemoveAll(m=>m.Root==tree);
        if (board.Maps.Count==0) board=new Board(new Topic("中心主题"));
        SelectOnly(root); focus=null; Fit();
    }
    void SplitMaps(Point? location)
    {
        var selected=Selected();
        if (selected.Count==0 || selected.Any(n=>n.IsRoot)) return;
        var b=MapBounds();
        double x=location?.X ?? sel.X, y=location?.Y ?? b.Bottom+140;
        if (!Board.Valid(x,y+selected.Sum(n=>n.Span+86)) || !Board.Valid(x,y)) { status.Text="请移到画板范围内"; return; }
        Before();
        foreach (var n in selected)
        {
            n.Parent!.Items.Remove(n);
            n.Side=0; n.Parent=null;
            board.Maps.Add(new Board.Map(n,x,y));
            y+=n.Span+86;
        }
        focus=null; SelectOnly(selected[0]);
        if (location==null) Fit(); else Draw();
    }
    void MergeMap(Topic tree,Topic target)
    {
        if (tree==target || !tree.IsRoot || !target.IsRoot) return;
        if (Levels(tree)>100) { status.Text="合并后将超出层级上限"; return; }
        Before();
        board.Maps.RemoveAll(m=>m.Root==tree);
        tree.Side=tree.X<target.X ? -1 : 1;
        tree.Color=target.Items.Count%6;
        target.Fold=false;
        target.Items.Add(tree); SelectOnly(tree); focus=null; Fit();
    }
    void MapMenu(MenuFlyout menu,Topic tree)
    {
        if (board.Maps.Count<2) return;
        var sub=new MenuFlyoutSubItem { Text="合并到其他导图" };
        foreach (var map in board.Maps.Where(m=>m.Root!=tree))
        {
            var item=new MenuFlyoutItem { Text=map.Root.Text };
            item.Click+=(_,_)=>MergeMap(tree,map.Root);
            sub.Items.Add(item);
        }
        menu.Items.Add(sub);
    }
    void PreviewMove(Topic tree,double x,double y)
    {
        if (!mapLayers.TryGetValue(tree,out movingLayer)) return;
        Canvas.SetZIndex(movingLayer,1);
        movingLayer.RenderTransform=new TranslateTransform { X=x,Y=y };
    }
    void FinishMove(Topic tree,double x,double y)
    {
        if (!Board.Valid(tree.X+x,tree.Y+y)) { status.Text="请移到画板范围内"; return; }
        if (x==0 && y==0) return;
        Before();
        board.Move(tree,tree.X+x,tree.Y+y);
        positions.Clear();
        bool wasDragging=dragging;
        dragging=true;
        try { Draw(); } finally { dragging=wasDragging; }
    }
}
