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
    readonly Canvas mini = new() { Width=178,Height=108, Background=Brush("FFFFFF") };
    readonly Border navigator = new() { Background=panel, BorderBrush=edge, BorderThickness=new Thickness(1),
        CornerRadius=new CornerRadius(12), Padding=new Thickness(6), Margin=new Thickness(0,0,18,78),
        HorizontalAlignment=A.Right, VerticalAlignment=V.Bottom };
    readonly Border viewport = new() { BorderBrush=accentInk,BorderThickness=new Thickness(1.5),CornerRadius=new CornerRadius(4),
        Background=new SolidColorBrush(Windows.UI.Color.FromArgb(24,27,169,155)),IsHitTestVisible=false };
    double miniScale, miniX, miniY;
    bool navigating, showMini=true;
    void InitNavigator()
    {
        navigator.Child=mini; view.Children.Add(navigator);
        mini.Clip=new RectangleGeometry { Rect=new Rect(0,0,mini.Width,mini.Height) };
        ToolTipService.SetToolTip(mini,"单击或拖动定位画布");
        mini.PointerPressed += (_,e)=>{
            if (busy || !e.GetCurrentPoint(mini).Properties.IsLeftButtonPressed) return;
            Commit(); navigating=mini.CapturePointer(e.Pointer);
            Navigate(e.GetCurrentPoint(mini).Position); e.Handled=true;
        };
        mini.PointerMoved += (_,e)=>{ if (navigating) Navigate(e.GetCurrentPoint(mini).Position); };
        mini.PointerReleased += (_,e)=>{ navigating=false; mini.ReleasePointerCapture(e.Pointer); };
        mini.PointerCaptureLost += (_,_)=>navigating=false;
    }
    void Navigate(Point p)
    {
        if (miniScale<=0) return;
        dx=(miniX-Math.Clamp(p.X,0,mini.Width))*zoom/miniScale;
        dy=(miniY-Math.Clamp(p.Y,0,mini.Height))*zoom/miniScale;
        Transform();
    }
    void ToggleNavigator() { showMini=!showMini; RefreshNavigator(); }
    void AvoidNavigator(Rect b)
    {
        if (!showMini || view.ActualWidth<390 || view.ActualHeight<285) return;
        double right=view.ActualWidth-mini.Width-46;
        double bottom=view.ActualHeight-mini.Height-105;
        if (OX+b.Right*zoom<=right || OY+b.Bottom*zoom<=bottom) return;
        // Prefer a small shift. If there isn't space, fit beside or above the navigator.
        double beside=(right-32)/b.Width, above=(bottom-32)/b.Height;
        if (beside>=above)
        {
            zoom=Math.Min(zoom,beside);
            dx=right-view.ActualWidth/2-b.Right*zoom;
            dy=-(b.Y+b.Height/2)*zoom-12;
        }
        else
        {
            zoom=Math.Min(zoom,above);
            dy=bottom-view.ActualHeight/2-b.Bottom*zoom;
            dx=-(b.X+b.Width/2)*zoom;
        }
    }
    void UpdateViewport()
    {
        if (miniScale<=0 || navigator.Visibility!=Visibility.Visible) return;
        double x=miniX-OX*miniScale/zoom, y=miniY-OY*miniScale/zoom;
        double left=Math.Clamp(x,1,mini.Width-6), top=Math.Clamp(y,1,mini.Height-6);
        viewport.Width=Math.Max(5,Math.Min(mini.Width-1,x+view.ActualWidth*miniScale/zoom)-left);
        viewport.Height=Math.Max(5,Math.Min(mini.Height-1,y+view.ActualHeight*miniScale/zoom)-top);
        Canvas.SetLeft(viewport,left);
        Canvas.SetTop(viewport,top);
    }
    void RefreshNavigator()
    {
        navigator.Visibility=showMini && view.ActualWidth>=390 && view.ActualHeight>=285 ? Visibility.Visible : Visibility.Collapsed;
        if (navigator.Visibility!=Visibility.Visible || all.Count==0) return;
        var b=MapBounds();
        miniScale=Math.Min((mini.Width-24)/Math.Max(240,b.Width),(mini.Height-22)/Math.Max(130,b.Height));
        miniX=mini.Width/2-(b.X+b.Width/2)*miniScale; miniY=mini.Height/2-(b.Y+b.Height/2)*miniScale;
        mini.Background=Brush(canvasColor); mini.Children.Clear();
        var strokes=new Dictionary<(string,double),PathGeometry>();
        Point P(double x,double y)=>new(miniX+x*miniScale,miniY+y*miniScale);
        void Stroke(string color,double width,PathFigure fig)
        {
            if (!strokes.TryGetValue((color,width),out var g))
            {
                g=new PathGeometry(); strokes.Add((color,width),g);
                mini.Children.Add(new Microsoft.UI.Xaml.Shapes.Path { Data=g, Stroke=Brush(color),StrokeThickness=width,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false });
            }
            g.Figures.Add(fig);
        }
        foreach(var n in all.Where(n=>n.Visible))
        {
            if (n.Parent != null)
            {
                var parent=n.Parent; var mid=(parent.X+n.X)/2;
                var curve=new PathFigure { StartPoint=P(parent.X,parent.Y) };
                curve.Segments.Add(new BezierSegment { Point1=P(mid,parent.Y),Point2=P(mid,n.Y),Point3=P(n.X,n.Y) });
                Stroke(colors[n.Hue],1,curve);
            }
            double half=n.W*.36;
            var line=new PathFigure { StartPoint=P(n.X-half,n.Y) };
            line.Segments.Add(new LineSegment { Point=P(n.X+half,n.Y) });
            Stroke(n==sel ? (dark ? "FFFFFF" : Navy) : n.IsRoot ? hub : colors[n.Hue], n.IsRoot ? 7 : n.Depth==1 ? 4 : 2.5,line);
        }
        mini.Children.Add(viewport); UpdateViewport();
    }
}
