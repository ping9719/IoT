using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

namespace Ping9719.AvaloniaEx;

/// <summary>
/// 图片查看器
/// </summary>
public class ImageViewer : TemplatedControl
{
    private Image? img;
    private MenuItem? menu_AutoSize;
    private MenuItem? menu_ActualSize;

    private bool isDowm = false;
    private Point dowmXY;
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        img = e.NameScope.Find<Image>("img");
        menu_AutoSize = e.NameScope.Find<MenuItem>("menu_AutoSize");
        menu_ActualSize = e.NameScope.Find<MenuItem>("menu_ActualSize");
        if (img != null)
        {
            //鼠标按下
            img.PointerPressed += (o, e) =>
            {
                if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
                    return;

                isDowm = true;
                dowmXY = e.GetPosition(this);
            };
            //鼠标抬起
            img.PointerReleased += (o, e) =>
            {
                if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased)
                    return;

                isDowm = false;
            };

            Point pointTop = new Point(0, 0);
            //鼠标移动
            this.PointerMoved += (o, e) =>
            {
                if (isDowm)
                {

                    var point = e.GetPosition(this);
                    if (pointTop == point)
                        return;
                    else
                    {
                        var bj = Math.Max(DragXY, 0);
                        //计算可拖动边界
                        if (point.X <= bj || point.Y <= bj || point.X >= this.Bounds.Width - bj || point.Y >= this.Bounds.Height - bj)
                            return;
                        else
                            pointTop = point;
                    }

                    TranslateX -= dowmXY.X - point.X;
                    TranslateY -= dowmXY.Y - point.Y;
                    dowmXY = point;
                }
            };

            //鼠标滚轮缩放
            this.PointerWheelChanged += (o, e) =>
            {
                var delta = ScaleXY < 2 ? e.Delta.Y * 0.1 : e.Delta.Y * 0.15;
                //大小限制
                var scaleXY = ScaleXY + delta;
                if (scaleXY < 0.05 || scaleXY > 5)
                    return;

                //校正
                var point = e.GetPosition(img);
                //图片外
                if (point.X < 0 || point.Y < 0 || point.X > img.Bounds.Width || point.Y > img.Bounds.Height)
                {
                    //不需要校正
                }
                else
                {
                    var lx = img.Bounds.Width / 2.00 - point.X;
                    var ly = img.Bounds.Height / 2.00 - point.Y;
                    var pyx = lx * scaleXY - lx * ScaleXY;
                    var pyy = ly * scaleXY - ly * ScaleXY;

                    TranslateX += pyx;
                    TranslateY += pyy;
                }

                ScaleXY = scaleXY;

            };
        }
        if (menu_AutoSize != null)
        {
            menu_AutoSize.Click += (_, _) =>
            {
                AutoSize();
            };
        }
        if (menu_ActualSize != null)
        {
            menu_ActualSize.Click += (_, _) =>
            {
                ActualSize();
            };
        }
    }

    /// <summary>
    /// 图片源
    /// </summary>
    public IImage? Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public static readonly StyledProperty<IImage?> SourceProperty = AvaloniaProperty.Register<ImageViewer, IImage?>(nameof(Source), null);

    public double ScaleXY { get => GetValue(ScaleXYProperty); set => SetValue(ScaleXYProperty, value); }
    public static readonly StyledProperty<double> ScaleXYProperty = AvaloniaProperty.Register<ImageViewer, double>(nameof(ScaleXY), 1);

    public double TranslateX { get => GetValue(TranslateXProperty); set => SetValue(TranslateXProperty, value); }
    public static readonly StyledProperty<double> TranslateXProperty = AvaloniaProperty.Register<ImageViewer, double>(nameof(TranslateX), 0);

    public double TranslateY { get => GetValue(TranslateYProperty); set => SetValue(TranslateYProperty, value); }
    public static readonly StyledProperty<double> TranslateYProperty = AvaloniaProperty.Register<ImageViewer, double>(nameof(TranslateY), 0);

    /// <summary>
    /// 可拖动最小边界，默认5，不能小于0
    /// </summary>
    public double DragXY { get => GetValue(DragXYProperty); set => SetValue(DragXYProperty, value); }
    public static readonly StyledProperty<double> DragXYProperty = AvaloniaProperty.Register<ImageViewer, double>(nameof(DragXY), 5);

    /// <summary>
    /// 自适应大小
    /// </summary>
    public void AutoSize()
    {
        ScaleXY = 1;
        TranslateX = 0;
        TranslateY = 0;
    }

    /// <summary>
    /// 实际大小
    /// </summary>
    public void ActualSize()
    {
        if (img == null || Source == null)
            return;

        ScaleXY = Source.Size.Width / img.Bounds.Width;
        TranslateX = 0;
        TranslateY = 0;
    }
}