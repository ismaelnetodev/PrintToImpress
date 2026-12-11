using System.Diagnostics;
using Microsoft.Xna.Framework.Audio;
using MonoGameLibrary;

namespace PrintToImpress.Audio;

internal static class GameSounds
{
    private static bool _audioUnavailable;

    public static SoundEffectInstance Play(string name, float volume, bool loop = false)
    {
        if (_audioUnavailable)
            return null;

        try
        {
            // Use game-wide content so confirmations and the completion cue survive scene changes.
            var sound = Core.Content.Load<SoundEffect>($"Audio/{name}");
            return Core.Audio.PlaySoundEffect(sound, volume, pitch: 0f, pan: 0f, isLooped: loop);
        }
        catch (NoAudioHardwareException exception)
        {
            _audioUnavailable = true;
            Debug.WriteLine(exception.Message);
            return null;
        }
    }
}
