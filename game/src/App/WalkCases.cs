using Godot;
using Sootline.Core;
namespace Sootline.Game;
public partial class Walk { async Task Case(string what) { await Frames(1); _fail = "no walk called " + what; } }
