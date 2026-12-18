using System;
using System.Globalization;
using System.Text;

/// <summary>
/// Shared text and TMP sprite-tag formatting utilities.
/// </summary>
public static class SlotTextUtility
{
    public static string FormatCurrencyValue(double value)
    {
        return value.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }

    public static string FormatCurrencyValue(decimal value)
    {
        return value.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }

    public static string FormatSpriteInteger(int value)
    {
        int clamped = value < 0 ? 0 : value;
        return ToSpriteTags(clamped.ToString(CultureInfo.InvariantCulture));
    }

    public static string FormatSpriteAmount(double amount)
    {
        double clamped = amount < 0 ? 0 : amount;
        return ToSpriteTags(clamped.ToString("0.00", CultureInfo.InvariantCulture));
    }

    public static string ToSpriteTags(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        var sb = new StringBuilder(text.Length * 11);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c >= '0' && c <= '9')
            {
                sb.Append("<sprite=").Append(c).Append('>');
            }
            else if (c == '.')
            {
                sb.Append("<sprite=10>");
            }
            else if (c == ',')
            {
                sb.Append("<sprite=11>");
            }
        }
        return sb.ToString();
    }
}
