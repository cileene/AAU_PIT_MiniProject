using UnityEngine;

namespace sequencing
{
    public class PlayerSpawn : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.8f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.25f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.6f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 1.6f, Vector3.one * 0.15f);
        }
    }
}
