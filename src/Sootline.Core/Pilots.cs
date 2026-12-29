namespace Sootline.Core;

/// <summary>Who drives what. Colours are sRGB hex. Every rival is told apart by number, hull shape, paint and flame.</summary>
public sealed record Pilot(string Id, string Name, string Short, string Number, string Paint, string Trim, string Flame, string Visor, string Temper);

public static class Pilots
{
    public static readonly Pilot[] All =
    [
        new("seven", "Seven", "Seven", "07", "#a5311c", "#d9cfbb", "#ff9a2e", "#ffd95a", "You. Faceless, from Marl's Yard 9."),
        new("vex", "Vex Harrow", "Vex", "44", "#6f8f72", "#d6a21f", "#7db8ff", "#eef4e6", "Proud and vengeful."),
        new("doc", "Doc Mallory", "Doc", "19", "#b9b09a", "#3f5d78", "#ffc25a", "#ff9d2a", "Calm. Hides behind shields and shares them."),
        new("hob", "Hob Tarrow", "Hob", "31", "#3f688c", "#c9452a", "#5fd0e8", "#dff0ff", "Anxious and loyal."),
        new("silas", "Silas Crane", "Silas", "88", "#5c3558", "#e0b04a", "#ff6fae", "#ffb8e0", "A showman who races for the crowd."),
        new("latch", "Latch", "Latch", "12", "#c8781e", "#26241f", "#ff5a3a", "#ff4a30", "Reckless. Slams first."),
        new("quill", "Brother Quill", "Quill", "60", "#3a4038", "#c9d6ff", "#b79cff", "#cfd8ff", "Works expert. Talks to the storm."),
        new("nan", "Nan Oster", "Nan", "03", "#1f6660", "#e7dcc4", "#6fe0b0", "#b8ffe0", "Sump expert. Has seen worse."),
    ];
    public static Pilot Get(string id) => Array.Find(All, p => p.Id == id) ?? All[0];
}
