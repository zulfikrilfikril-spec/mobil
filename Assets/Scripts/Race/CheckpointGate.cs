using UnityEngine;

namespace USR
{
    /// <summary>Trigger checkpoint. Indeks 0 adalah garis start/finish.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CheckpointGate : MonoBehaviour
    {
        public int index;
        public int pathIndex;
    }
}
