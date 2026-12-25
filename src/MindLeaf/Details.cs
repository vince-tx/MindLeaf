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
    readonly Border inspector = new() { Background=panel, Width=284, BorderBrush=edge, BorderThickness=new Thickness(1,0,0,0), Visibility=Visibility.Collapsed };
    readonly TextBox notes = new() { AcceptsReturn=true, TextWrapping=TextWrapping.Wrap, PlaceholderText="记录想法、链接或下一步…",
        MaxLength=8000, Height=132, Padding=new Thickness(12,9,12,9), CornerRadius=new CornerRadius(9) };
    readonly TextBlock topicName = Label("",18,Navy,true), summary=Label("",12,Muted);
    readonly StackPanel tasks = new() { Spacing=3 }, taskActions=Row(6);
    readonly ProgressBar progress = new() { Minimum=0, Height=5, Foreground=accentInk };
    readonly ToggleSwitch remaining = new() { OnContent="只看未完成", OffContent="全部任务", MinWidth=0 };
    Topic? noteSession;
    bool bindingNote;
    void InitDetails(Grid body)
    {
        body.ColumnDefinitions.Add(new() { Width=GridLength.Auto });
        Grid.SetColumn(inspector,2); body.Children.Add(inspector);
        var stack = new StackPanel { Spacing=13, Margin=new Thickness(17,10,17,24) };
        inspector.Child = new ScrollViewer { Content=stack };
        var header = new Grid();
        var heading=Label("备注与任务",15,Teal,true);
        header.Children.Add(heading);
        var close=Btn("\uE711","收起侧栏",ToggleDetails); close.HorizontalAlignment=A.Right; header.Children.Add(close);
        stack.Children.Add(header);
        topicName.TextWrapping=TextWrapping.Wrap; topicName.MaxLines=3; topicName.TextTrimming=TextTrimming.CharacterEllipsis;
        stack.Children.Add(topicName); stack.Children.Add(taskActions);
        stack.Children.Add(Label("节点备注",13,Muted,true)); stack.Children.Add(notes);
        stack.Children.Add(new Border { Background=edge, Height=1, Margin=new Thickness(0,7,0,3) });
        stack.Children.Add(Label("导图任务",16,Navy,true)); stack.Children.Add(summary);
        stack.Children.Add(progress); stack.Children.Add(remaining); stack.Children.Add(tasks);
        remaining.Toggled += (_,_) => RefreshTasks();
        notes.LostFocus += (_,_) => noteSession=null;
        notes.TextChanging += (_,_) => {
            if (bindingNote || inspector.Visibility != Visibility.Visible) return;
            string? value = notes.Text.Length==0 ? null : notes.Text;
            if (sel.Note == value) return;
            if (noteSession != sel) { Before(); noteSession=sel; }
            bool changed = (sel.Note == null) != (value == null);
            sel.Note=value; DraftSoon();
            if (changed) Draw();
            else RefreshTab(true);
        };
        shell.SizeChanged += (_,_) => inspector.Width = Math.Min(284,Math.Max(220,shell.ActualWidth*.38));
    }
    void ToggleDetails()
    {
        if (inspector.Visibility != Visibility.Visible) { ShowDetails(false); return; }
        refit=true; inspector.Visibility=Visibility.Collapsed;
        paper.Focus(FocusState.Programmatic);
    }
    void ShowDetails(bool write)
    {
        Commit(); FinishLine(false);
        if (shell.ActualWidth < 850) outline.Visibility=Visibility.Collapsed;
        bool opening=inspector.Visibility!=Visibility.Visible;
        inspector.Visibility=Visibility.Visible;
        if (opening && ready)
        {
            inspector.UpdateLayout();
            Fit();
        }
        else RefreshDetails();
        if (write) DispatcherQueue.TryEnqueue(()=>notes.Focus(FocusState.Programmatic));
    }
    void RefreshDetails()
    {
        if (inspector.Visibility != Visibility.Visible) return;
        topicName.Text=sel.Text;
        bindingNote=true;
        try { if (notes.Text != (sel.Note ?? "")) notes.Text=sel.Note ?? ""; }
        finally { bindingNote=false; }
        taskActions.Children.Clear();
        var n=sel;
        if (n.Done == null) taskActions.Children.Add(Btn("\uE739","标记为任务",()=>SetTask(n,false),"设为任务"));
        else
        {
            bool done=n.Done.Value;
            taskActions.Children.Add(Btn(done ? "\uE73E" : "\uE739","切换完成状态",()=>SetTask(n,!done),done ? "已完成" : "标为完成",done));
            taskActions.Children.Add(Btn("\uE711","取消任务标记",()=>SetTask(n,null),"移除"));
        }
        RefreshTasks();
    }
    void RefreshTasks()
    {
        var list=all.Where(t=>t.Done.HasValue).ToList();
        int completed=list.Count(t=>t.Done==true);
        summary.Text=$"完成 {completed} / {list.Count}    ·    还剩 {list.Count-completed} 项";
        progress.Maximum=Math.Max(1,list.Count); progress.Value=completed;
        tasks.Children.Clear();
        foreach (var n in list.Where(t=>remaining.IsOn==false || t.Done==false))
        {
            var row=Row(0);
            var check = new CheckBox { IsChecked=n.Done, MinWidth=32, Width=32, VerticalAlignment=V.Center };
            ToolTipService.SetToolTip(check,"切换完成状态");
            check.Click += (_,_)=>SetTask(n,check.IsChecked==true);
            var jump=Btn("",n.Text,()=> {
                Commit(); FinishLine(false);
                if (finding) CloseFind();
                if (!n.Visible) { Before(); for(var p=n.Parent;p!=null;p=p.Parent) p.Fold=false; }
                focus=null; SelectOnly(n); Draw(true);
            },n.Text);
            var label=(TextBlock)((StackPanel)jump.Content).Children[0];
            label.MaxWidth=inspector.Width-105; label.TextTrimming=TextTrimming.CharacterEllipsis;
            if (n.Done==true) { label.Foreground=secondary; label.TextDecorations=Windows.UI.Text.TextDecorations.Strikethrough; }
            if (n==sel) jump.Background=Brush(Mix(canvasColor,Teal,.14));
            row.Children.Add(check); row.Children.Add(jump); tasks.Children.Add(row);
        }
        if (tasks.Children.Count==0)
        {
            var empty=Label(list.Count==0 ? "选中主题，点击「设为任务」开始跟踪。" : "所有任务都已完成。",13,Muted);
            empty.TextWrapping=TextWrapping.Wrap;
            tasks.Children.Add(empty);
        }
    }
    void SetTask(Topic n,bool? value)
    {
        Commit(); FinishLine(false);
        if (!all.Contains(n) || n.Done==value) return;
        Before(); n.Done=value; Draw();
    }
    static void AddMarkers(Border frame,Topic n)
    {
        var grid=new Grid();
        if (frame.Child is UIElement text) { frame.Child=null; grid.Children.Add(text); }
        void Mark(bool left,string glyph,string color)
        {
            var icon=new FontIcon { Glyph=glyph,FontSize=11,Foreground=Ink("FFFFFF") };
            var dot=new Border { Width=18,Height=18,Background=Brush(color),CornerRadius=new CornerRadius(9),Child=icon,
                HorizontalAlignment=left ? A.Left : A.Right,VerticalAlignment=V.Center,
                Margin=left ? new Thickness(5,0,0,0) : new Thickness(0,0,5,0) };
            grid.Children.Add(dot);
        }
        if (n.Done.HasValue) Mark(true,n.Done.Value ? "\uE73E" : "\uE739", n.Done.Value ? "098675" : "577491");
        if (n.Note != null) Mark(false,"\uE70B","B97725");
        frame.Child=grid;
    }
}
