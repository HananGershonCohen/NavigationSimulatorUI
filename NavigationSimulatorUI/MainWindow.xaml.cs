using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using NavigationSimulatorUI.ViewModels;

namespace NavigationSimulatorUI
{
    public partial class MainWindow : Window
    {
        private MainViewModel _vm;
        private Polygon _planeShape;
        private DateTime _lastRenderTime;

        private class TrailPoint
        {
            public Ellipse Shape;
            public double WorldX, WorldY;
        }
        private List<TrailPoint> _activePoints = new List<TrailPoint>();

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainViewModel();
            DataContext = _vm;

            _planeShape = new Polygon
            {
                Points = new PointCollection { new Point(0, -15), new Point(-10, 10), new Point(10, 10) },
                Fill = Brushes.White,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            MapCanvas.Children.Add(_planeShape);

            _vm.OnGpsPointCreated += (x, y) => DrawPoint(x, y, Colors.Red, 10);
            _vm.OnInsPointCreated += (x, y) => DrawPoint(x, y, Colors.DarkRed, 5);
            _vm.OnEstimatedPointCreated += (x, y) => DrawPoint(x, y, Colors.Lime, 12);

            _lastRenderTime = DateTime.Now;
            CompositionTarget.Rendering += RenderLoop;
        }

        private void RenderLoop(object sender, EventArgs e)
        {
            double w = MapCanvas.ActualWidth;
            double h = MapCanvas.ActualHeight;
            if (w == 0 || h == 0) return;

            double dt = (DateTime.Now - _lastRenderTime).TotalSeconds;
            _lastRenderTime = DateTime.Now;
            if (dt > 0.1) dt = 0.1;

            // שימוש בשמות הפונקציות המעודכנים של ה-FlightModel
            if (_vm.IsSimulationRunning)
            {
                _vm.Flight.UpdateFlightPhysics(dt);
                _vm.Flight.UpdateInsSimulation(dt);
            }

            double cx = w / 2.0;
            double cy = h / 2.0;

            Canvas.SetLeft(_planeShape, cx);
            Canvas.SetTop(_planeShape, cy);
            _planeShape.RenderTransform = new RotateTransform((_vm.Flight.Heading * 180 / Math.PI) + 90);

            if (!_vm.IsSimulationRunning) return;

            double worldX = _vm.Flight.X;
            double worldY = _vm.Flight.Y;

            var brush = (DrawingBrush)MapCanvas.Background;
            double offsetX = -(worldX % 50);
            double offsetY = (worldY % 50);
            brush.Viewport = new Rect(offsetX, offsetY, 50, 50);

            for (int i = _activePoints.Count - 1; i >= 0; i--)
            {
                var tp = _activePoints[i];
                double screenX = cx + (tp.WorldX - worldX);
                double screenY = cy - (tp.WorldY - worldY);
                Canvas.SetLeft(tp.Shape, screenX - (tp.Shape.Width / 2));
                Canvas.SetTop(tp.Shape, screenY - (tp.Shape.Height / 2));
            }
        }

        private void DrawPoint(double worldX, double worldY, Color color, double size)
        {
            var ellipse = new Ellipse { Width = size, Height = size, Fill = new SolidColorBrush(color) };
            var trailPoint = new TrailPoint { Shape = ellipse, WorldX = worldX, WorldY = worldY };

            _activePoints.Add(trailPoint);
            MapCanvas.Children.Add(ellipse);

            DoubleAnimation fade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromSeconds(5));
            fade.Completed += (s, ev) =>
            {
                MapCanvas.Children.Remove(ellipse);
                _activePoints.Remove(trailPoint);
            };
            ellipse.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (!_vm.IsSimulationRunning) return;
            if (e.Key == Key.Up) _vm.Flight.IsUp = true;
            if (e.Key == Key.Down) _vm.Flight.IsDown = true;
            if (e.Key == Key.Left) _vm.Flight.IsLeft = true;
            if (e.Key == Key.Right) _vm.Flight.IsRight = true;
            if (e.Key == Key.PageUp) _vm.Flight.IsPgUp = true;
            if (e.Key == Key.PageDown) _vm.Flight.IsPgDn = true;
        }

        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up) _vm.Flight.IsUp = false;
            if (e.Key == Key.Down) _vm.Flight.IsDown = false;
            if (e.Key == Key.Left) _vm.Flight.IsLeft = false;
            if (e.Key == Key.Right) _vm.Flight.IsRight = false;
            if (e.Key == Key.PageUp) _vm.Flight.IsPgUp = false;
            if (e.Key == Key.PageDown) _vm.Flight.IsPgDn = false;
        }
    }
}