using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Ping9719.AvaloniaEx;

public class StateInfo : Button
{
    /// <summary>
    /// 标题
    /// </summary>
    public string Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public static readonly StyledProperty<string> HeaderProperty = AvaloniaProperty.Register<StateInfo, string>(nameof(Header), "xxx");

    /// <summary>
    /// 标题的边距
    /// </summary>
    public Thickness HeaderMargin { get => GetValue(HeaderMarginProperty); set => SetValue(HeaderMarginProperty, value); }
    public static readonly StyledProperty<Thickness> HeaderMarginProperty = AvaloniaProperty.Register<StateInfo, Thickness>(nameof(HeaderMargin), new Thickness(0));

    /// <summary>
    /// 标题字体粗细
    /// </summary>
    public FontWeight HeaderFontWeight { get => GetValue(HeaderFontWeightProperty); set => SetValue(HeaderFontWeightProperty, value); }
    public static readonly StyledProperty<FontWeight> HeaderFontWeightProperty = AvaloniaProperty.Register<StateInfo, FontWeight>(nameof(HeaderFontWeight), FontWeight.Normal);

    /// <summary>
    /// 后缀文本
    /// </summary>
    public string Postfix { get => GetValue(PostfixProperty); set => SetValue(PostfixProperty, value); }
    public static readonly StyledProperty<string> PostfixProperty = AvaloniaProperty.Register<StateInfo, string>(nameof(Postfix), string.Empty);

    /// <summary>
    /// 值，字符串
    /// </summary>
    public string ValueStr { get => GetValue(ValueStrProperty); internal set => SetValue(ValueStrProperty, value); }
    public static readonly StyledProperty<string> ValueStrProperty = AvaloniaProperty.Register<StateInfo, string>(nameof(ValueStr), string.Empty);

    /// <summary>
    /// 值，bool
    /// </summary>
    public bool ValueBool { get => GetValue(ValueBoolProperty); internal set => SetValue(ValueBoolProperty, value); }
    public static readonly StyledProperty<bool> ValueBoolProperty = AvaloniaProperty.Register<StateInfo, bool>(nameof(ValueBool), false);

    /// <summary>
    /// 值为null时显示的内容
    /// </summary>
    public string ValueNull { get => GetValue(ValueNullProperty); set => SetValue(ValueNullProperty, value); }
    public static readonly StyledProperty<string> ValueNullProperty = AvaloniaProperty.Register<StateInfo, string>(nameof(ValueNull), string.Empty);

    /// <summary>
    /// 是否bool类型
    /// </summary>
    public bool IsBool { get => GetValue(IsBoolProperty); internal set => SetValue(IsBoolProperty, value); }
    public static readonly StyledProperty<bool> IsBoolProperty = AvaloniaProperty.Register<StateInfo, bool>(nameof(IsBool), false);

    /// <summary>
    /// 是否字符串bool也当做bool
    /// </summary>
    public bool IsBoolStr { get => GetValue(IsBoolStrProperty); set => SetValue(IsBoolStrProperty, value); }
    public static readonly StyledProperty<bool> IsBoolStrProperty = AvaloniaProperty.Register<StateInfo, bool>(nameof(IsBoolStr), true);

    /// <summary>
    /// 值
    /// </summary>
    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public static readonly StyledProperty<object?> ValueProperty = AvaloniaProperty.Register<StateInfo, object?>(nameof(Value), null, coerce: ValueChanged);

    /// <summary>
    /// 类型格式化字符串
    /// </summary>
    public string Formattable { get => GetValue(FormattableProperty); set => SetValue(FormattableProperty, value); }
    public static readonly StyledProperty<string> FormattableProperty = AvaloniaProperty.Register<StateInfo, string>(nameof(Formattable), string.Empty);

    private static object? ValueChanged(AvaloniaObject a, object? val)
    {
        if (a is StateInfo tbl)
        {
            if (val == null)
            {
                tbl.IsBool = false;
                tbl.ValueBool = false;
                tbl.ValueStr = tbl.ValueNull ?? string.Empty;
            }
            else if (val is bool bo)
            {
                tbl.IsBool = true;
                tbl.ValueBool = bo;
                tbl.ValueStr = string.Empty;
            }
            else
            {
                var str = val?.ToString() ?? string.Empty;
                if (tbl.IsBoolStr && string.Equals(str, bool.TrueString, StringComparison.OrdinalIgnoreCase))
                {
                    tbl.IsBool = true;
                    tbl.ValueBool = true;
                    tbl.ValueStr = string.Empty;
                }
                else if (tbl.IsBoolStr && string.Equals(str, bool.FalseString, StringComparison.OrdinalIgnoreCase))
                {
                    tbl.IsBool = true;
                    tbl.ValueBool = false;
                    tbl.ValueStr = string.Empty;
                }
                else
                {
                    tbl.IsBool = false;
                    tbl.ValueBool = false;

                    if (!string.IsNullOrEmpty(tbl.Formattable) && val is IFormattable form)
                    {
                        try
                        {
                            tbl.ValueStr = form?.ToString(tbl.Formattable, null) ?? string.Empty;
                        }
                        catch
                        {
                            tbl.ValueStr = str;
                        }
                    }
                    else
                        tbl.ValueStr = str;
                }
            }

            //if (IsBool == true)
            //{
            //    ShowValueText = false;
            //    ShowToggle = true;
            //}
            //else
            //{
            //    ShowValueText = true;
            //    ShowToggle = false;
            //}

            //ToggleCheckedVisible = ValueBool;
            //ToggleUncheckedVisible = !ValueBool;
        }
        return val;
    }

    /// <summary>
    /// 状态为true时的颜色
    /// </summary>
    public IBrush? TrueBrush { get => GetValue(TrueBrushProperty); set => SetValue(TrueBrushProperty, value); }
    public static readonly StyledProperty<IBrush?> TrueBrushProperty = AvaloniaProperty.Register<StateInfo, IBrush?>(nameof(TrueBrush));

    /// <summary>
    /// 状态为False时的颜色
    /// </summary>
    public IBrush? FalseBrush { get => GetValue(FalseBrushProperty); set => SetValue(FalseBrushProperty, value); }
    public static readonly StyledProperty<IBrush?> FalseBrushProperty = AvaloniaProperty.Register<StateInfo, IBrush?>(nameof(FalseBrush));

    /// <summary>
    /// bool 的圆的直径
    /// </summary>
    public double BoolHeight { get => GetValue(BoolHeightProperty); set => SetValue(BoolHeightProperty, value); }
    public static readonly StyledProperty<double> BoolHeightProperty = AvaloniaProperty.Register<StateInfo, double>(nameof(BoolHeight), double.NaN);
}