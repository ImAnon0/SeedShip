using UnityEngine;

/// <summary>
/// One individually mineable rock belonging to an ore deposit.
///
/// Its collider is deliberately larger than its visible mesh so the player
/// does not need pixel-perfect aim when mining an exposed ore cluster.
/// </summary>
[DisallowMultipleComponent]
public sealed class OreRock : MonoBehaviour
{
    [Header("Mining assistance")]
    [SerializeField, Range(1f, 2.5f)]
    private float hitboxMultiplier = 1.5f;

    private SurfaceOreDeposit owningDeposit;

    private int startingOre;
    private int remainingOre;

    private Vector3 startingScale;

    public int RemainingOre => remainingOre;

    public void Initialize(
        SurfaceOreDeposit incomingDeposit,
        int incomingOreAmount)
    {
        owningDeposit = incomingDeposit;

        startingOre = Mathf.Max(
            1,
            incomingOreAmount);

        remainingOre = startingOre;
        startingScale = transform.localScale;

        EnlargeMiningHitbox();
    }

    public void MinePulse()
    {
        if (owningDeposit == null ||
            remainingOre <= 0)
        {
            return;
        }

        int amountMined = Mathf.Min(
            owningDeposit.OrePerMiningPulse,
            remainingOre);

        remainingOre -= amountMined;

        owningDeposit.ReportOreMined(
            amountMined);

        if (remainingOre <= 0)
        {
            owningDeposit.ReportRockDepleted(this);

            gameObject.SetActive(false);
            Destroy(gameObject);

            return;
        }

        float remainingFraction =
            remainingOre / (float)startingOre;

        float visualScale = Mathf.Lerp(
            0.45f,
            1f,
            remainingFraction);

        transform.localScale =
            startingScale * visualScale;
    }

    private void EnlargeMiningHitbox()
    {
        SphereCollider sphereCollider =
            GetComponent<SphereCollider>();

        if (sphereCollider == null)
        {
            return;
        }

        sphereCollider.radius *=
            hitboxMultiplier;
    }
}