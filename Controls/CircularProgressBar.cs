using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace zbeubarium_app.Controls
{
    public class CircularProgressBar : GraphicsView
    {
        public static readonly BindableProperty ProgressProperty =
            BindableProperty.Create(nameof(Progress), typeof(double), typeof(CircularProgressBar), 0.0,
                propertyChanged: (bindable, oldValue, newValue) =>
                {
                    ((CircularProgressBar)bindable).Invalidate();
                });

        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public static readonly BindableProperty StrokeWidthProperty =
            BindableProperty.Create(nameof(StrokeWidth), typeof(float), typeof(CircularProgressBar), 16f,
                propertyChanged: (bindable, oldValue, newValue) =>
                {
                    ((CircularProgressBar)bindable).Invalidate();
                });

        public float StrokeWidth
        {
            get => (float)GetValue(StrokeWidthProperty);
            set => SetValue(StrokeWidthProperty, value);
        }

        public static readonly BindableProperty ProgressColorProperty =
            BindableProperty.Create(nameof(ProgressColor), typeof(Color), typeof(CircularProgressBar), Colors.Green,
                propertyChanged: (bindable, oldValue, newValue) =>
                {
                    ((CircularProgressBar)bindable).Invalidate();
                });

        public Color ProgressColor
        {
            get => (Color)GetValue(ProgressColorProperty);
            set => SetValue(ProgressColorProperty, value);
        }

        public static readonly BindableProperty TrackColorProperty =
            BindableProperty.Create(nameof(TrackColor), typeof(Color), typeof(CircularProgressBar), Colors.LightGray,
                propertyChanged: (bindable, oldValue, newValue) =>
                {
                    ((CircularProgressBar)bindable).Invalidate();
                });

        public Color TrackColor
        {
            get => (Color)GetValue(TrackColorProperty);
            set => SetValue(TrackColorProperty, value);
        }

        public CircularProgressBar()
        {
            Drawable = new CircularProgressDrawable(this);
        }

        private class CircularProgressDrawable : IDrawable
        {
            private readonly CircularProgressBar _progressBar;

            public CircularProgressDrawable(CircularProgressBar progressBar)
            {
                _progressBar = progressBar;
            }

            public void Draw(ICanvas canvas, RectF dirtyRect)
            {
                var centerX = dirtyRect.Center.X;
                var centerY = dirtyRect.Center.Y;
                var radius = (Math.Min(dirtyRect.Width, dirtyRect.Height) / 2) - (_progressBar.StrokeWidth / 2);

                System.Diagnostics.Debug.WriteLine($"[CircularProgressBar] Drawing - Progress: {_progressBar.Progress}%, Radius: {radius}, Center: ({centerX}, {centerY})");

                // Dessiner le cercle de fond (track)
                canvas.StrokeColor = _progressBar.TrackColor;
                canvas.StrokeSize = _progressBar.StrokeWidth;
                canvas.StrokeLineCap = LineCap.Round;
                canvas.DrawCircle(centerX, centerY, radius);

                // Dessiner le cercle de progression
                if (_progressBar.Progress > 0)
                {
                    canvas.StrokeColor = _progressBar.ProgressColor;
                    canvas.StrokeSize = _progressBar.StrokeWidth;
                    canvas.StrokeLineCap = LineCap.Round;

                    // Calculer l'angle de fin basé sur le pourcentage (0-100 -> 0-360 degrés)
                    var sweepAngle = (_progressBar.Progress / 100.0) * 360.0;

                    // Créer un path pour l'arc
                    var path = new PathF();
                    
                    // Commencer en haut (angle -90°)
                    var startAngleDeg = -90.0;
                    var endAngleDeg = startAngleDeg + sweepAngle;
                    
                    // Convertir en radians
                    var startAngleRad = startAngleDeg * Math.PI / 180.0;
                    var endAngleRad = endAngleDeg * Math.PI / 180.0;
                    
                    // Point de départ
                    var startX = centerX + radius * Math.Cos(startAngleRad);
                    var startY = centerY + radius * Math.Sin(startAngleRad);
                    path.MoveTo((float)startX, (float)startY);
                    
                    // Dessiner l'arc avec plusieurs segments
                    var segments = Math.Max(1, (int)(sweepAngle / 5)); // 5° par segment
                    for (int i = 1; i <= segments; i++)
                    {
                        var angle = startAngleDeg + (sweepAngle * i / segments);
                        var angleRad = angle * Math.PI / 180.0;
                        var x = centerX + radius * Math.Cos(angleRad);
                        var y = centerY + radius * Math.Sin(angleRad);
                        path.LineTo((float)x, (float)y);
                    }
                    
                    canvas.DrawPath(path);
                }
            }
        }
    }
}
