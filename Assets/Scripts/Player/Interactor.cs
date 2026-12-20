using UnityEngine;
using LastLift.Core;

namespace LastLift.Gameplay
{
    public interface IInteractable
    {
        string PromptKey { get; }
        bool CanInteract { get; }
        void OnInteract(LastLift.Player.PlayerRig rig);
    }
}

namespace LastLift.Player
{
    using LastLift.Gameplay;

    /// <summary>Camera raycast interaction, 3.2 m reach, with a HUD prompt.</summary>
    public class Interactor : MonoBehaviour
    {
        public float Reach = 3.2f;
        public LayerMask Mask = ~0;

        Camera _cam;
        PlayerInput _input;
        IInteractable _hovered;

        public void Init(Camera cam, PlayerInput input)
        {
            _cam = cam;
            _input = input;
        }

        void Update()
        {
            if (_cam == null || _input == null) return;
            _hovered = null;

            if (!_input.InputLocked)
            {
                Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, Reach, Mask, QueryTriggerInteraction.Collide))
                {
                    var target = hit.collider.GetComponentInParent<IInteractable>();
                    if (target != null && target.CanInteract)
                    {
                        _hovered = target;
                        LastLift.UI.HUD.Instance?.SetPrompt(Loc.Get(target.PromptKey));
                    }
                    else
                    {
                        LastLift.UI.HUD.Instance?.SetPrompt("");
                    }
                }
                else
                {
                    LastLift.UI.HUD.Instance?.SetPrompt("");
                }

                if (_hovered != null && _input.InteractPressed)
                {
                    _hovered.OnInteract(GetComponentInParent<PlayerRig>());
                }
            }
            else
            {
                LastLift.UI.HUD.Instance?.SetPrompt("");
            }
        }
    }
}
