using UnityEngine;

namespace SaveEnergyEG
{
    public sealed class FanRotorSpin : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(0f, 0f, 420f * Time.deltaTime, Space.Self);
        }
    }
}
