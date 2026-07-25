using UnityEngine;

namespace LawnEmpire.Services
{
    public interface IAudioFeedback
    {
        void PlayCut();
        void ResetFeedback();
    }

    public interface IHapticFeedback
    {
        void PlayLightImpact();
    }

    public interface ICameraFeedback
    {
        void Bump(float strength, float duration);
        void ResetFeedback();
    }

    public sealed class NoOpHapticFeedback : IHapticFeedback
    {
        public void PlayLightImpact()
        {
        }
    }

    public sealed class OptionalAudioFeedback : IAudioFeedback
    {
        private readonly AudioSource _source;
        private readonly AudioClip _clip;

        public OptionalAudioFeedback(AudioSource source, AudioClip clip)
        {
            _source = source;
            _clip = clip;
        }

        public void PlayCut()
        {
            if (_source != null && _clip != null)
            {
                _source.PlayOneShot(_clip);
            }
        }

        public void ResetFeedback()
        {
            if (_source != null)
            {
                _source.Stop();
            }
        }
    }
}
