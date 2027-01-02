using System.Collections;
using UnityEngine;
using Apex.Core;

namespace Apex.Racing
{
    /// <summary>
    /// 3-2-1-GO sequence. Locks all vehicle input until GO, then releases.
    /// HUD subscribes to CountdownTickEvent; race timer starts on GO.
    /// </summary>
    public class CountdownController : MonoBehaviour
    {
        [SerializeField] private float _stepInterval = 1f;
        [SerializeField] private float _goHold = 0.7f;

        private bool _running;

        /// <summary>Total 3-2-1 span (intro cinematic match, #21).</summary>
        public float TotalDuration => 3f * _stepInterval + _goHold;

        public void Begin(System.Action onGo)
        {
            if (_running) return;
            StartCoroutine(Routine(onGo));
        }

        private IEnumerator Routine(System.Action onGo)
        {
            _running = true;
            for (int i = 3; i >= 1; i--)
            {
                EventBus.Publish(new CountdownTickEvent { Value = i, IsGo = false });
                yield return new WaitForSecondsRealtime(_stepInterval);
            }
            EventBus.Publish(new CountdownTickEvent { Value = 0, IsGo = true });
            onGo?.Invoke();
            yield return new WaitForSecondsRealtime(_goHold);
            _running = false;
        }
    }
}
