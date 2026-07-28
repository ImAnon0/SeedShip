[System.Serializable]
public class AtmosphereCell
{
    public bool topSealed;
    public bool bottomSealed;
    public bool northSealed;
    public bool southSealed;
    public bool eastSealed;
    public bool westSealed;

    public bool IsFaceSealed(CellDirection direction)
    {
        switch (direction)
        {
            case CellDirection.Top:
                return topSealed;

            case CellDirection.Bottom:
                return bottomSealed;

            case CellDirection.North:
                return northSealed;

            case CellDirection.South:
                return southSealed;

            case CellDirection.East:
                return eastSealed;

            case CellDirection.West:
                return westSealed;

            default:
                return false;
        }
    }

    public void SetFaceSealed(CellDirection direction, bool isSealed)
    {
        switch (direction)
        {
            case CellDirection.Top:
                topSealed = isSealed;
                break;

            case CellDirection.Bottom:
                bottomSealed = isSealed;
                break;

            case CellDirection.North:
                northSealed = isSealed;
                break;

            case CellDirection.South:
                southSealed = isSealed;
                break;

            case CellDirection.East:
                eastSealed = isSealed;
                break;

            case CellDirection.West:
                westSealed = isSealed;
                break;
        }
    }
}

