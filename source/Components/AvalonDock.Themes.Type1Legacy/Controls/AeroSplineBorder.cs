using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AvalonDock.Themes.Type1Legacy.Controls
{
	/// <summary>
	/// Represents a border control that renders a curved spline edge.
	/// </summary>
	/// <remarks>
	/// The spline geometry and the stroke pen are built once, frozen, and reused on every render pass. They are
	/// rebuilt only when the render size or a property that shapes them changes.
	/// </remarks>
	public class AeroSplineBorder : Control
	{
		private Geometry _fillGeometry;
		private Geometry _borderGeometry;
		private Size _geometrySize;
		private Pen _strokePen;

		/// <summary>
		/// Initializes a new instance of the <see cref="AeroSplineBorder"/> class.
		/// </summary>
		public AeroSplineBorder()
		{
			// RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
		}

		/// <summary>
		/// Thickness Dependency Property
		/// </summary>
		public static readonly DependencyProperty ThicknessProperty =
			DependencyProperty.Register(
				"Thickness",
				typeof(double),
				typeof(AeroSplineBorder),
				new FrameworkPropertyMetadata((double)1.0, FrameworkPropertyMetadataOptions.AffectsRender, OnShapePropertyChanged));

		/// <summary>
		/// Gets or sets the Thickness property. This dependency property
		/// indicates the border thickness.
		/// </summary>
		public double Thickness
		{
			get => (double)GetValue(ThicknessProperty);
			set => SetValue(ThicknessProperty, value);
		}

		/// <summary>
		/// Fill Dependency Property
		/// </summary>
		public static readonly DependencyProperty FillProperty =
			DependencyProperty.Register(
				"Fill",
				typeof(Brush),
				typeof(AeroSplineBorder),
				new FrameworkPropertyMetadata((Brush)null, FrameworkPropertyMetadataOptions.AffectsRender));

		/// <summary>
		/// Gets or sets the Fill property. This dependency property
		/// indicates the fill color.
		/// </summary>
		public Brush Fill
		{
			get => (Brush)GetValue(FillProperty);
			set => SetValue(FillProperty, value);
		}

		/// <summary>
		/// Stroke Dependency Property
		/// </summary>
		public static readonly DependencyProperty StrokeProperty =
			DependencyProperty.Register(
				"Stroke",
				typeof(Brush),
				typeof(AeroSplineBorder),
				new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender, OnStrokeChanged));

		/// <summary>
		/// Gets or sets the Stroke property. This dependency property
		/// indicates the stroke brush.
		/// </summary>
		public Brush Stroke
		{
			get => (Brush)GetValue(StrokeProperty);
			set => SetValue(StrokeProperty, value);
		}

		/// <summary>
		/// BottomBorderMargin Dependency Property
		/// </summary>
		public static readonly DependencyProperty BottomBorderMarginProperty =
			DependencyProperty.Register(
				"BottomBorderMargin",
				typeof(double),
				typeof(AeroSplineBorder),
				new FrameworkPropertyMetadata((double)0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnShapePropertyChanged));

		/// <summary>
		/// Gets or sets the BottomBorderMargin property. This dependency property
		/// indicates the adjustment for the bottom margin.
		/// </summary>
		public double BottomBorderMargin
		{
			get => (double)GetValue(BottomBorderMarginProperty);
			set => SetValue(BottomBorderMarginProperty, value);
		}

		/// <summary>
		/// Renders the spline fill and border geometry.
		/// </summary>
		/// <param name="drawingContext">The drawing context used to render the control.</param>
		protected override void OnRender(DrawingContext drawingContext)
		{
			var size = new Size(ActualWidth, ActualHeight);
			if (_fillGeometry == null || _geometrySize != size)
			{
				BuildGeometry(size);
			}

			drawingContext.DrawGeometry(Fill, null, _fillGeometry);
			drawingContext.DrawGeometry(null, GetStrokePen(), _borderGeometry);

			base.OnRender(drawingContext);
		}

		private static void OnShapePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			var border = (AeroSplineBorder)d;
			border._fillGeometry = null;
			border._borderGeometry = null;
			if (e.Property == ThicknessProperty)
			{
				border._strokePen = null;
			}
		}

		private static void OnStrokeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		{
			((AeroSplineBorder)d)._strokePen = null;
		}

		private void BuildGeometry(Size size)
		{
			var width = size.Width;
			var height = size.Height;

			var pfFill = new PathFigure() { IsFilled = true, IsClosed = true, StartPoint = new Point(width, 0.0) };
			pfFill.Segments.Add(new QuadraticBezierSegment() { Point1 = new Point(width * 2 / 3, 0.0), Point2 = new Point(width / 2.0, height / 2.0), IsStroked = false });
			pfFill.Segments.Add(new QuadraticBezierSegment() { Point1 = new Point(width / 3, height), Point2 = new Point(0, height), IsStroked = false });
			pfFill.Segments.Add(new LineSegment() { Point = new Point(width, height), IsStroked = false });
			var pgFill = new PathGeometry();
			pgFill.Figures.Add(pfFill);
			pgFill.Freeze();

			var pfBorder = new PathFigure() { IsFilled = false, IsClosed = false, StartPoint = new Point(width, Thickness / 2) };
			pfBorder.Segments.Add(new QuadraticBezierSegment() { Point1 = new Point(width * 2 / 3, 0.0), Point2 = new Point(width / 2.0, height / 2.0) });
			pfBorder.Segments.Add(new QuadraticBezierSegment() { Point1 = new Point(width / 3, height), Point2 = new Point(0.0, height - BottomBorderMargin) });
			var pgBorder = new PathGeometry();
			pgBorder.Figures.Add(pfBorder);
			pgBorder.Freeze();

			_fillGeometry = pgFill;
			_borderGeometry = pgBorder;
			_geometrySize = size;
		}

		private Pen GetStrokePen()
		{
			if (_strokePen == null)
			{
				var stroke = Stroke;
				var pen = new Pen(stroke, Thickness);

				// Freezing a pen also freezes its brush. Only do that when the brush is already frozen
				// (theme brushes are), so a mutable brush owned by someone else is never frozen here.
				if (stroke == null || stroke.IsFrozen)
				{
					pen.Freeze();
				}

				_strokePen = pen;
			}

			return _strokePen;
		}
	}
}