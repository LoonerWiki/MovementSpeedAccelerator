// Compile-only game API. Never install this assembly.
using UnityEngine;
[assembly: System.Runtime.CompilerServices.ReferenceAssembly]

public class BalloonSimulator : MonoBehaviour
{
    public bool IsFlying { get; }
    public bool IsGrounded { get; }
}
