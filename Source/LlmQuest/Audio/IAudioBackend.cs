namespace LlmQuest.Audio;

public interface IAudioBackend : IDisposable
{
	void PlayMusic(string musicPath, float volume);

	void SetMusicVolume(float volume);

	void StopMusic();

	void PlaySound(string soundPath, float volume);
}
