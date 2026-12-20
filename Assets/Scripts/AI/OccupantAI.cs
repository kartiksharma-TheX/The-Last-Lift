using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;
using LastLift.Audio;
using LastLift.Player;
using LastLift.Horror;

namespace LastLift.AI
{
    public enum OccupantState
    {
        Dormant, Observing, Stalking, Listening, Investigating, Imitating,
        Manipulating, Ambushing, Hunting, Searching, Retreating, Disappearing
    }

    /// <summary>
    /// The Occupant. Offline state machine with sight, hearing, last-known-position
    /// memory, hiding-spot memory, flashlight sensitivity, fake retreats and a fair
    /// recovery window. Steering is direct with raycast obstacle avoidance, so no
    /// baked NavMesh is required at build time.
    /// </summary>
    public class OccupantAI : MonoBehaviour
    {
        public static OccupantAI Instance { get; private set; }

        public OccupantState State { get; private set; } = OccupantState.Dormant;
        public Vector3 LastKnownPlayerPos { get; private set; }
        public float Aggression { get; private set; } = 0.3f;

        public float WalkSpeed = 0.9f;
        public float StalkSpeed = 1.35f;
        public float HuntSpeed = 2.35f;
        public float SightRange = 16f;
        public float SightAngle = 62f;
        public float HearRadius = 9f;
        public float CatchDistance = 1.25f;

        PlayerRig _player;
        CharacterController _cc;
        Transform _body;
        float _stateTimer;
        float _memoryTimer;
        bool _hasMemory;
        Vector3 _investigateTarget;
        readonly List<Vector3> _hidingSpots = new List<Vector3>();
        readonly List<Vector3> _escapeRoutes = new List<Vector3>();
        float _retreatCooldown;
        float _imitationTimer;
        bool _isImitationActive;

        public static OccupantAI Spawn(Transform parent, Vector3 position, PlayerRig player)
        {
            if (Instance != null) return Instance;

            var go = new GameObject("TheOccupant");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var cc = go.AddComponent<CharacterController>();
            cc.radius = 0.34f;
            cc.height = 2.3f;
            cc.center = new Vector3(0f, 1.15f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 55f;

            var ai = go.AddComponent<OccupantAI>();
            ai._cc = cc;
            ai._player = player;
            ai.BuildBody(go.transform);
            ai.RegisterWorldKnowledge();
            Instance = ai;
            go.SetActive(false);
            return ai;
        }

        void BuildBody(Transform root)
        {
            var skin = MaterialKit.Flat("occupantSkin", new Color(0.52f, 0.54f, 0.50f), 0.42f);

            // elongated limbs, 2.3 m tall, wrong posture
            var torso = MeshKit.Spawn("torso", MeshKit.Cylinder(0.20f, 0.95f, 12), skin, root,
                new Vector3(0f, 1.45f, 0f), default, false);
            var head = MeshKit.Spawn("head", MeshKit.Cylinder(0.115f, 0.26f, 12), skin, root,
                new Vector3(0f, 2.05f, 0f), new Vector3(6f, 0f, 0f), false);
            MeshKit.Spawn("arm_l", MeshKit.Cylinder(0.055f, 1.05f, 8), skin, root,
                new Vector3(-0.26f, 1.30f, 0.02f), new Vector3(4f, 0f, 6f), false);
            MeshKit.Spawn("arm_r", MeshKit.Cylinder(0.055f, 1.05f, 8), skin, root,
                new Vector3(0.26f, 1.30f, 0.02f), new Vector3(4f, 0f, -6f), false);
            MeshKit.Spawn("leg_l", MeshKit.Cylinder(0.075f, 1.05f, 8), skin, root,
                new Vector3(-0.12f, 0.52f, 0f), default, false);
            MeshKit.Spawn("leg_r", MeshKit.Cylinder(0.075f, 1.05f, 8), skin, root,
                new Vector3(0.12f, 0.52f, 0f), default, false);

            _body = torso.transform;
        }

        void RegisterWorldKnowledge()
        {
            // Hiding spots and escape routes it learns about as the player uses them.
            _hidingSpots.Add(new Vector3(0f, 0f, 6.0f));
            _hidingSpots.Add(new Vector3(1.3f, 0f, 8.2f));
            _escapeRoutes.Add(new Vector3(0f, 0f, 10.0f));
        }

        public void Activate(Vector3 pos)
        {
            gameObject.SetActive(true);
            transform.position = pos;
            SetState(OccupantState.Observing);
        }

        public void Deactivate()
        {
            SetState(OccupantState.Disappearing);
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (_player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float dt = Time.deltaTime;
            _stateTimer += dt;
            _retreatCooldown = Mathf.Max(0f, _retreatCooldown - dt);

            bool canSee = CanSeePlayer();
            bool canHear = CanHearPlayer();

            if (canSee)
            {
                LastKnownPlayerPos = _player.transform.position;
                _hasMemory = true;
                _memoryTimer = 0f;
                if (State != OccupantState.Hunting && State != OccupantState.Ambushing)
                    SetState(OccupantState.Hunting);
            }
            else if (canHear && State != OccupantState.Hunting)
            {
                LastKnownPlayerPos = _player.transform.position;
                _hasMemory = true;
                _memoryTimer = 0f;
                SetState(OccupantState.Investigating);
            }
            else if (_hasMemory)
            {
                _memoryTimer += dt;
                if (_memoryTimer > 9f) { _hasMemory = false; SetState(OccupantState.Searching); }
            }

            TickState(dt, canSee);
            Aggression = Mathf.Lerp(Aggression, Mathf.Clamp01(HorrorDirector.Instance != null ? HorrorDirector.Instance.Fear / 100f : 0.3f), dt * 0.5f);
        }

        void TickState(float dt, bool canSee)
        {
            switch (State)
            {
                case OccupantState.Dormant:
                    break;

                case OccupantState.Observing:
                    FaceTarget(_player.transform.position, dt, 1.5f);
                    if (_stateTimer > Random.Range(5f, 9f)) SetState(OccupantState.Stalking);
                    break;

                case OccupantState.Stalking:
                    MoveToward(_player.transform.position, StalkSpeed, dt, 3.5f);
                    if (_stateTimer > 12f) SetState(OccupantState.Listening);
                    break;

                case OccupantState.Listening:
                    if (_stateTimer > 6f) SetState(_hasMemory ? OccupantState.Investigating : OccupantState.Searching);
                    break;

                case OccupantState.Investigating:
                    MoveToward(LastKnownPlayerPos, WalkSpeed * 1.15f, dt, 1.2f);
                    if (Vector3.Distance(transform.position, LastKnownPlayerPos) < 1.6f || _stateTimer > 10f)
                        SetState(OccupantState.Searching);
                    break;

                case OccupantState.Imitating:
                    if (!_isImitationActive)
                    {
                        _isImitationActive = true;
                        AudioDirector.Instance?.PlayAt("whisper_low", transform.position, 0.8f);
                        LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle("sub.fake_survivor"));
                    }
                    if (_stateTimer > 8f) { _isImitationActive = false; SetState(OccupantState.Ambushing); }
                    break;

                case OccupantState.Manipulating:
                    if (_stateTimer > 4f)
                    {
                        LastLift.World.ElevatorController.Instance?.SetMainLight(0.1f);
                        SetState(OccupantState.Ambushing);
                    }
                    break;

                case OccupantState.Ambushing:
                    if (_stateTimer > Random.Range(3f, 7f) || canSee) SetState(OccupantState.Hunting);
                    break;

                case OccupantState.Hunting:
                    MoveToward(_player.transform.position, HuntSpeed, dt, 0f);
                    if (Vector3.Distance(transform.position, _player.transform.position) < CatchDistance) OnCatch();
                    if (!canSee && _stateTimer > 6f) SetState(OccupantState.Searching);
                    break;

                case OccupantState.Searching:
                    if (_stateTimer > 9f)
                    {
                        // fake retreat: leave, then come back to the last hiding spot
                        SetState(_retreatCooldown <= 0f ? OccupantState.Retreating : OccupantState.Investigating);
                    }
                    else
                    {
                        Vector3 spot = _hidingSpots[(int)(_stateTimer * 0.5f) % _hidingSpots.Count];
                        MoveToward(spot, WalkSpeed, dt, 1.0f);
                    }
                    break;

                case OccupantState.Retreating:
                    MoveToward(_escapeRoutes[0], WalkSpeed * 1.4f, dt, 0f);
                    if (_stateTimer > 5f)
                    {
                        _retreatCooldown = 14f;
                        LastKnownPlayerPos = _hidingSpots[Random.Range(0, _hidingSpots.Count)];
                        SetState(OccupantState.Investigating);
                    }
                    break;

                case OccupantState.Disappearing:
                    break;
            }
        }

        void SetState(OccupantState s)
        {
            if (State == s) return;
            State = s;
            _stateTimer = 0f;
            if (s == OccupantState.Imitating) _imitationTimer = 0f;
        }

        bool CanSeePlayer()
        {
            if (_player == null) return false;
            Vector3 eye = transform.position + Vector3.up * 1.95f;
            Vector3 target = _player.EyePosition;
            Vector3 to = target - eye;
            float dist = to.magnitude;
            if (dist > SightRange) return false;

            // A lit flashlight makes the player far easier to spot.
            bool lit = _player.Flashlight.IsOn;
            float effectiveRange = lit ? SightRange : SightRange * 0.55f;
            if (dist > effectiveRange) return false;

            float angle = Vector3.Angle(transform.forward, to);
            if (angle > SightAngle) return false;

            if (Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != _player.transform.root) return false;
            }
            return true;
        }

        bool CanHearPlayer()
        {
            if (_player == null) return false;
            float dist = Vector3.Distance(transform.position, _player.transform.position);
            float radius = HearRadius;
            if (_player.Mover.IsSprinting) radius *= 1.6f;
            if (_player.Mover.IsCrouching) radius *= 0.4f;
            if (_player.Flashlight.IsOn) radius *= 1.15f;
            return dist <= radius;
        }

        void MoveToward(Vector3 target, float speed, float dt, float stopDistance)
        {
            Vector3 flatTarget = new Vector3(target.x, transform.position.y, target.z);
            Vector3 to = flatTarget - transform.position;
            if (to.magnitude <= stopDistance) { FaceTarget(target, dt, 3f); return; }

            Vector3 dir = to.normalized;

            // obstacle avoidance: probe left and right, pick the clearer side
            if (Physics.SphereCast(transform.position + Vector3.up * 1.0f, 0.35f, dir, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                Vector3 left = Quaternion.Euler(0f, -55f, 0f) * dir;
                Vector3 right = Quaternion.Euler(0f, 55f, 0f) * dir;
                bool leftClear = !Physics.SphereCast(transform.position + Vector3.up * 1.0f, 0.35f, left, out _, 1.6f, ~0, QueryTriggerInteraction.Ignore);
                dir = leftClear ? left : right;
            }

            Vector3 motion = dir * speed * dt;
            motion.y = -2f * dt;
            if (_cc != null && _cc.enabled) _cc.Move(motion);
            else transform.position += motion;

            FaceTarget(transform.position + dir, dt, 6f);
        }

        void FaceTarget(Vector3 target, float dt, float speed)
        {
            Vector3 flat = new Vector3(target.x, transform.position.y, target.z);
            Vector3 dir = flat - transform.position;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * speed);
        }

        void OnCatch()
        {
            LastLift.UI.HUD.Instance?.SetSubtitle(Loc.GetSubtitle("sub.caught"));
            _player?.Shake.AddBump(1f);
            AudioDirector.Instance?.Play2D("scream_far", 1f);
            HorrorDirector.Instance?.AddFear(40f);
            SetState(OccupantState.Retreating);
            _retreatCooldown = 20f;

            if (GameSettings.Difficulty == Difficulty.OneLife)
                LastLift.UI.HUD.Instance?.Toast("ONE LIFE — run over. Returning to menu.");
        }

        public void HearNoise(Vector3 pos, float loudness)
        {
            if (State == OccupantState.Dormant || State == OccupantState.Disappearing) return;
            if (Vector3.Distance(transform.position, pos) > HearRadius * loudness) return;
            LastKnownPlayerPos = pos;
            _hasMemory = true;
            _memoryTimer = 0f;
            SetState(OccupantState.Investigating);
        }
    }
}
