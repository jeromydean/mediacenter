using System.Windows;
using System.Windows.Media;

namespace MediaCenter.Views
{
  public sealed class StartupLoadingCircle : FrameworkElement
  {
    private const int SPOKE_COUNT = 100;
    private const int SPOKE_THICKNESS = 20;
    private const int INNER_RADIUS = 40;
    private const int OUTER_RADIUS = 100;
    private const int CENTER = OUTER_RADIUS + SPOKE_THICKNESS / 2;

    private static readonly DrawingGroup Spokes = CreateSpokes();

    protected override void OnRender(DrawingContext drawingContext)
    {
      base.OnRender(drawingContext);
      drawingContext.DrawDrawing(Spokes);
    }

    private static DrawingGroup CreateSpokes()
    {
      var spokes = new DrawingGroup();

      using (var drawing = spokes.Open())
      {
        for (var index = 0; index < SPOKE_COUNT; index++)
        {
          var angle = index * 2 * Math.PI / SPOKE_COUNT;
          var x = Math.Cos(angle);
          var y = Math.Sin(angle);

          var opacity = index == 0 ? byte.MaxValue : (byte)(index * (byte.MaxValue / SPOKE_COUNT));

          var pen = new System.Windows.Media.Pen(new SolidColorBrush(System.Windows.Media.Color.FromArgb(opacity, 128, 255, 255)), SPOKE_THICKNESS)
          {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
          };

          drawing.DrawLine(pen,
            new System.Windows.Point(CENTER + INNER_RADIUS * x, CENTER + INNER_RADIUS * y),
            new System.Windows.Point(CENTER + OUTER_RADIUS * x, CENTER + OUTER_RADIUS * y));
        }
      }

      spokes.Freeze();

      return spokes;
    }
  }
}
