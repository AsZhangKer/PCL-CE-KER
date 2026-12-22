namespace PCL.Core.UI.Theme;

// Material Design 3 的色调系统：明度取自 MD3 tonal palette（0~100 映射到 0~1），
// 颜色由 seed 色相推导，neutrals 只带极低彩度。
//   L1  on-surface          tone 12
//   L2  secondary 文字       tone 32
//   L3  primary              tone 42
//   L4  primary 悬停         tone 52
//   L5  primary 次级容器     tone 72
//   L6  primary-container    tone 90
//   L7  surface-container-high tone 93
//   L8  surface-container-low  tone 96
//   LBackground surface       tone 98
public record ToneProfile(
    double L1 = 0.12,
    double L2 = 0.32,
    double L3 = 0.42,
    double L4 = 0.52,
    double L5 = 0.72,
    double L6 = 0.90,
    double L7 = 0.93,
    double L8 = 0.96,
    double LWhite = 1,
    double LForeground = 0,
    double LBackground = 0.98,
    double C1 = 0.012,
    double C2 = 0.16,
    double C3 = 0.19,
    double C4 = 0.15,
    double C5 = 0.08,
    double C6 = 0.03,
    double C7 = 0.022,
    double C8 = 0.014,
    double ASemiWhite = 0.733,
    double AHalfWhite = 0.333,
    double ASemiTransparent = 0.004,
    double AHalfTransparent = 0.5,
    double ATransparent = 0,
    double ABackground = 0.824,
    double AToolTip = 0.9
);
