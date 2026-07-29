using UnityEngine;

public class BuildPieceDefinition : MonoBehaviour
{
    [SerializeField]
    private BuildSurfaceType surfaceType;

    public BuildSurfaceType SurfaceType =>
        surfaceType;
}