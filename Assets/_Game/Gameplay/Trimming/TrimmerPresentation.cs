using UnityEngine;

namespace LawnEmpire.Gameplay.Trimming
{
    public sealed class TrimmerPresentation : MonoBehaviour
    {
        [SerializeField] private Transform cuttingHead;
        [SerializeField] private Transform guard;
        [SerializeField] private Transform shaft;
        [SerializeField] private Transform motorHousing;
        [SerializeField] private Transform grip;
        [SerializeField] private Transform contactShadow;

        public void Configure(
            Transform head,
            Transform protectiveGuard,
            Transform toolShaft,
            Transform motor,
            Transform handle,
            Transform shadow)
        {
            cuttingHead = head;
            guard = protectiveGuard;
            shaft = toolShaft;
            motorHousing = motor;
            grip = handle;
            contactShadow = shadow;
        }

        private void Update()
        {
            if (cuttingHead != null)
            {
                cuttingHead.Rotate(Vector3.up, 900f * Time.deltaTime, Space.Self);
            }
        }
    }
}
