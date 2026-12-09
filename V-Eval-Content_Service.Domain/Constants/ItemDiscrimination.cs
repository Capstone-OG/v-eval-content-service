using System;

namespace V_Eval_Content_Service.Domain.Constants;

/// <summary>
/// Chuẩn hóa hệ số phân biệt câu hỏi (IRT Item Discrimination Parameter 'a' theo thang Logistic của Baker).
/// 4 mốc mặc định cho AI Parser/Generator và Giao diện Giám đốc Học vụ: 0.65 / 1.20 / 1.55 / 1.85;
/// cho phép hiệu chỉnh thủ công trong [0.35, 2.50].
/// </summary>
public static class ItemDiscrimination
{
    public const double Low = 0.65;
    public const double Standard = 1.20;
    public const double High = 1.55;
    public const double VeryHigh = 1.85;

    public const double MinValue = 0.35;
    public const double MaxValue = 2.50;

    public const string TierLow = "LOW";
    public const string TierStandard = "STANDARD";
    public const string TierHigh = "HIGH";
    public const string TierVeryHigh = "VERY_HIGH";

    /// <summary>
    /// Chuẩn hóa hệ số 'a' vào [0.35, 2.50] (trả về mặc định 1.20 nếu null/NaN/<= 0).
    /// </summary>
    public static double Normalize(double? value)
    {
        if (!value.HasValue || double.IsNaN(value.Value) || double.IsInfinity(value.Value) || value.Value <= 0)
        {
            return Standard;
        }

        double clamped = Math.Clamp(value.Value, MinValue, MaxValue);
        return Math.Round(clamped, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Chuyển đổi từ nhãn phân tầng hoặc giá trị số sang hệ số 'a' chuẩn hóa.
    /// </summary>
    public static double Resolve(double? value, string? tier)
    {
        if (value.HasValue && !double.IsNaN(value.Value) && !double.IsInfinity(value.Value) && value.Value > 0)
        {
            return Normalize(value);
        }

        return FromTier(tier);
    }

    /// <summary>
    /// Ánh xạ 4 mốc tier mặc định sang giá trị số Baker Logistic.
    /// </summary>
    public static double FromTier(string? tier) => (tier ?? string.Empty).Trim().ToUpperInvariant() switch
    {
        TierLow => Low,
        TierHigh => High,
        TierVeryHigh => VeryHigh,
        _ => Standard
    };

    /// <summary>
    /// Ánh xạ ngược từ giá trị số 'a' về nhãn phân tầng gần nhất để hiển thị trên UI/Báo cáo.
    /// </summary>
    public static string ResolveTier(double value)
    {
        double a = Normalize(value);
        if (a < 0.90) return TierLow;
        if (a < 1.38) return TierStandard;
        if (a < 1.70) return TierHigh;
        return TierVeryHigh;
    }
}

