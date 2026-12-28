using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class Cuttable : MonoBehaviour
{
    // 두 커서가 모두 자른 뒤에만 true가 됩니다.
    public bool cut;

    public List<Vector2> wasdPath;
    public List<Vector2> arrowPath;

    public bool HasWasdCut
    {
        get { return wasdPath != null && wasdPath.Count >= 2; }
    }

    public bool HasArrowCut
    {
        get { return arrowPath != null && arrowPath.Count >= 2; }
    }

    public bool BothCutsReady
    {
        get { return HasWasdCut && HasArrowCut; }
    }

    public bool AlreadyCutBy(CutCursor.ControlScheme controls)
    {
        if (controls == CutCursor.ControlScheme.Wasd)
            return HasWasdCut;

        return HasArrowCut;
    }

    public void SaveCut(CutCursor.ControlScheme controls, List<Vector2> path)
    {
        var copy = new List<Vector2>(path);
        if (controls == CutCursor.ControlScheme.Wasd)
            wasdPath = copy;
        else
            arrowPath = copy;
    }
}
