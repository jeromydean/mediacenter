using System.Windows;
using ButtonBase = System.Windows.Controls.Primitives.ButtonBase;
using System.Windows.Documents;
using System.Windows.Media;

namespace MediaCenter.Views
{
  public enum BevelEdge
  {
    None,
    Raised,
    RaisedRound,
    Recessed
  }

  public static class ControlBevel
  {
    public static readonly DependencyProperty EdgeProperty = DependencyProperty.RegisterAttached(
      "Edge", typeof(BevelEdge), typeof(ControlBevel), new PropertyMetadata(BevelEdge.None, EdgeChanged));

    private static readonly DependencyProperty DecorationProperty = DependencyProperty.RegisterAttached(
      "Decoration", typeof(BevelAdorner), typeof(ControlBevel));

    public static BevelEdge GetEdge(DependencyObject element)
    {
      return (BevelEdge)element.GetValue(EdgeProperty);
    }

    public static void SetEdge(DependencyObject element, BevelEdge value)
    {
      element.SetValue(EdgeProperty, value);
    }

    private static void EdgeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
      if (sender is not FrameworkElement element)
      {
        return;
      }

      element.Loaded -= AddDecoration;
      element.Unloaded -= RemoveDecoration;
      RemoveDecoration(element, new RoutedEventArgs());

      if (e.NewValue is BevelEdge.None)
      {
        return;
      }

      element.Loaded += AddDecoration;
      element.Unloaded += RemoveDecoration;

      if (element.IsLoaded)
      {
        AddDecoration(element, new RoutedEventArgs());
      }
    }

    private static void AddDecoration(object sender, RoutedEventArgs e)
    {
      var element = (FrameworkElement)sender;

      if (element.GetValue(DecorationProperty) == null && AdornerLayer.GetAdornerLayer(element) is { } layer)
      {
        var decoration = new BevelAdorner(element, layer, GetEdge(element));
        element.SetValue(DecorationProperty, decoration);
        layer.Add(decoration);
      }
    }

    private static void RemoveDecoration(object sender, RoutedEventArgs e)
    {
      var element = (FrameworkElement)sender;

      if (element.GetValue(DecorationProperty) is BevelAdorner decoration)
      {
        decoration.Layer.Remove(decoration);
        element.ClearValue(DecorationProperty);
      }
    }

    private sealed class BevelAdorner : Adorner
    {
      private static readonly SolidColorBrush LightEdge = CreateBrush(0x77);
      private static readonly SolidColorBrush DarkEdge = CreateBrush(0x10);
      private static readonly System.Windows.Media.Pen RaisedRoundEdge = CreateRoundEdge(LightEdge, DarkEdge);
      private static readonly System.Windows.Media.Pen PressedRoundEdge = CreateRoundEdge(DarkEdge, LightEdge);
      private readonly BevelEdge _edge;

      private static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
        "IsPressed", typeof(bool), typeof(BevelAdorner), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

      public AdornerLayer Layer { get; }

      public BevelAdorner(FrameworkElement element, AdornerLayer layer, BevelEdge edge)
        : base(element)
      {
        Layer = layer;
        _edge = edge;
        IsHitTestVisible = false;

        SetBinding(VisibilityProperty, new System.Windows.Data.Binding(nameof(UIElement.IsVisible))
        {
          Source = element,
          Converter = new System.Windows.Controls.BooleanToVisibilityConverter()
        });

        if (edge is BevelEdge.Raised or BevelEdge.RaisedRound && element is ButtonBase button)
        {
          SetBinding(IsPressedProperty, new System.Windows.Data.Binding(nameof(ButtonBase.IsPressed)) { Source = button });
        }
      }

      protected override void OnRender(DrawingContext drawingContext)
      {
        var width = RenderSize.Width;
        var height = RenderSize.Height;

        if (width < 2 || height < 2)
        {
          return;
        }

        var raised = _edge != BevelEdge.Recessed && !(bool)GetValue(IsPressedProperty);

        if (_edge == BevelEdge.RaisedRound)
        {
          drawingContext.DrawEllipse(null, raised ? RaisedRoundEdge : PressedRoundEdge,
            new System.Windows.Point(width / 2, height / 2), (width - 1) / 2, (height - 1) / 2);

          return;
        }

        var leading = raised ? LightEdge : DarkEdge;
        var trailing = raised ? DarkEdge : LightEdge;

        var guides = new GuidelineSet();
        guides.GuidelinesX.Add(1);
        guides.GuidelinesX.Add(width - 1);
        guides.GuidelinesY.Add(1);
        guides.GuidelinesY.Add(height - 1);

        drawingContext.PushGuidelineSet(guides);
        drawingContext.DrawRectangle(leading, null, new Rect(0, 0, width - 1, 1));
        drawingContext.DrawRectangle(leading, null, new Rect(0, 1, 1, height - 1));
        drawingContext.DrawRectangle(trailing, null, new Rect(1, height - 1, width - 1, 1));
        drawingContext.DrawRectangle(trailing, null, new Rect(width - 1, 0, 1, height - 1));

        drawingContext.Pop();
      }

      private static System.Windows.Media.Pen CreateRoundEdge(SolidColorBrush leading, SolidColorBrush trailing)
      {
        var brush = new LinearGradientBrush(leading.Color, trailing.Color, new System.Windows.Point(0, 0), new System.Windows.Point(1, 1));
        var pen = new System.Windows.Media.Pen(brush, 1);
        pen.Freeze();

        return pen;
      }

      private static SolidColorBrush CreateBrush(byte shade)
      {
        var brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(shade, shade, shade));
        brush.Freeze();

        return brush;
      }
    }
  }
}
