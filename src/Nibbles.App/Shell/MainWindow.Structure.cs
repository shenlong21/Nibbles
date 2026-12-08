using Nibbles.App.Structure;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the Structure window sees it (<see cref="IStructureHost"/>).</summary>
internal sealed partial class MainWindow : IStructureHost
{
    private readonly StructureController structure;

    EditorTab? IStructureHost.Current => Active;

    void IStructureHost.Jump(Action go) => navigation.Jump(go);
}
