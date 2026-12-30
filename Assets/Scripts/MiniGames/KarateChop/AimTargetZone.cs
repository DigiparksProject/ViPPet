using UnityEngine;

public enum TargetZone
{
    Bullseye,
    Near,
    Outer,
    Far
}

public class AimTargetZone : MonoBehaviour
{
    public TargetZone TargetZone;
}
