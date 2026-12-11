using System;
using UnityEngine;

namespace FrozenJourney
{
    /// <summary>
    /// Region 01 tutorial. Shows one localized card at a time when the penguin reaches its spot on the route;
    /// each card disappears as soon as its action has been performed.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public enum StepType { Move, Strafe, Jump, Slide, Fish, Bars, Peck }

        [Serializable]
        public class Step
        {
            public StepType type;
            public float showAtDistance;
            public string titleKey;
            public string bodyKey;
            public string keyLabel;
        }

        public Step[] steps = new Step[0];
        public PracticeTarget[] practiceTargets = new PracticeTarget[0];

        public int CurrentIndex { get; private set; } = -1;
        public bool Finished { get; private set; }

        int _next;
        bool _showing;
        float _shownAt, _strafeTime, _slideTime, _moveStartS;
        bool _jumped;
        int _fishAtStart;
        PenguinController _player;

        void Start()
        {
            _player = PenguinController.Instance;
            if (_player != null) _player.Jumped += () => _jumped = true;
        }

        public void SkipAll()
        {
            Finished = true;
            _showing = false;
            foreach (var t in practiceTargets) if (t != null) t.BreakSilently();
            HUDController.Instance?.HideTutorial();
        }

        void Update()
        {
            if (Finished || _player == null) return;
            var tracker = DistanceTracker.Instance;
            if (tracker == null) return;

            if (!_showing)
            {
                if (_next >= steps.Length) { Finished = true; return; }
                var s = steps[_next];
                if (tracker.Travelled >= s.showAtDistance && GameStateManager.IsPlaying) Show(_next);
                return;
            }

            var step = steps[CurrentIndex];
            var input = _player.InputSource;
            bool done = false;
            switch (step.type)
            {
                case StepType.Move:
                    done = tracker.Travelled - _moveStartS > 5f;
                    break;
                case StepType.Strafe:
                    if (_player.HasControl && Mathf.Abs(input.Move.x) > 0.3f) _strafeTime += Time.deltaTime;
                    done = _strafeTime > 0.5f;
                    break;
                case StepType.Jump:
                    done = _jumped;
                    break;
                case StepType.Slide:
                    if (_player.IsSliding) _slideTime += Time.deltaTime;
                    done = _slideTime > 0.6f;
                    break;
                case StepType.Fish:
                    done = GameSession.FishCollected > _fishAtStart;
                    break;
                case StepType.Bars:
                    done = Time.time - _shownAt > 5f;
                    break;
                case StepType.Peck:
                    done = practiceTargets.Length == 0;
                    foreach (var t in practiceTargets) if (t != null && t.IsBroken) { done = true; break; }
                    break;
            }
            // Never block later cards: a card closes once the penguin has moved well past where it appeared
            // (also the Peck card, in case the crystal was bypassed).
            if (!done && tracker.Travelled > step.showAtDistance + 45f) done = true;
            if (done) Complete();
        }

        void Show(int index)
        {
            CurrentIndex = index;
            _next = index + 1;
            _showing = true;
            _shownAt = Time.time;
            _strafeTime = 0f; _slideTime = 0f; _jumped = false;
            _fishAtStart = GameSession.FishCollected;
            _moveStartS = DistanceTracker.Instance.Travelled;
            var s = steps[index];
            HUDController.Instance?.ShowTutorial(s.titleKey, s.bodyKey, s.keyLabel);
        }

        void Complete()
        {
            _showing = false;
            AudioManager.Play("SFX_UI_Confirm", 0.5f);
            HUDController.Instance?.HideTutorial();
            if (_next >= steps.Length) Finished = true;
        }
    }
}
