using UnityEngine;
using UnityEngine.UI;

namespace Apex.UI
{
    /// <summary>Credits screen: static text + a working Back button.</summary>
    public class CreditsUIController : MonoBehaviour
    {
        private Button _back;

        public void Wire(Button back) => _back = back;

        private void Start()
        {
            if (_back != null)
                _back.onClick.AddListener(() => UIManager.Instance?.Back());
        }
    }
}
