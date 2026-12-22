namespace PCL.Core.UI.Theme;

public record ToneProfileConfig
{
    public static readonly ToneProfile DefaultLight = new();

    // 深色模式的 MD3 音阶：surface 压到 tone 6~7，容器 12/17，primary 抬到 tone 80
    public static readonly ToneProfile DefaultDark = new(
        L1: 0.9, L2: 0.86, L3: 0.8, L4: 0.7,
        L5: 0.5, L6: 0.3, L7: 0.17, L8: 0.12,
        LBackground: 0.07, LForeground: 1, LWhite: 0.22
    );

    public ToneProfile Light { get => field ?? DefaultLight; init; } = null!;

    public ToneProfile Dark { get => field ?? DefaultDark; init; } = null!;
}
