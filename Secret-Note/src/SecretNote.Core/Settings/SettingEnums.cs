namespace SecretNote.Core.Settings;

/// <summary>主题模式。</summary>
public enum ThemeMode { System = 0, Light = 1, Dark = 2 }

/// <summary>Ribbon 显示方式。</summary>
public enum RibbonDisplay { Auto = 0, Expanded = 1, Collapsed = 2 }

/// <summary>笔盒停靠位置。</summary>
public enum PenBoxPosition { Right = 0, Left = 1, Floating = 2 }

/// <summary>手指操作模式（与触控笔书写区分）。</summary>
public enum FingerMode { PanCanvas = 0, Scroll = 1, Disabled = 2 }

/// <summary>橡皮擦模式。</summary>
public enum EraserMode { PartialErase = 0, StrokeErase = 1 }

/// <summary>页面显示模式。</summary>
public enum PageDisplayMode { SinglePage = 0, Continuous = 1 }

/// <summary>批注保存方式。</summary>
public enum AnnotationSaveMode { Sidecar = 0 }

/// <summary>AI 运行模式。</summary>
public enum AIMode { Disabled = 0, Local = 1, Cloud = 2 }
