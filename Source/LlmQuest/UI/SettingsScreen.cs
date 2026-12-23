using LlmQuest.Model;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class SettingsScreen
{
	private readonly Action<GameSettings> _onChanged;
	private readonly Action _onBack;
	private GameSettings _settings;

	public SettingsScreen(GameSettings settings, Action<GameSettings> onChanged, Action onBack)
	{
		ArgumentNullException.ThrowIfNull(settings);
		ArgumentNullException.ThrowIfNull(onChanged);
		ArgumentNullException.ThrowIfNull(onBack);

		_settings = settings;
		_onChanged = onChanged;
		_onBack = onBack;

		BuildUI();
		Refresh();

		_buttonToggleFullscreen.Click += (_, _) => Apply(Clone(fullscreen: !_settings.Fullscreen));
		_buttonMusicDown.Click += (_, _) => Apply(Clone(musicVolume: Math.Max(GameSettings.MinVolume, _settings.MusicVolume - GameSettings.VolumeStep)));
		_buttonMusicUp.Click += (_, _) => Apply(Clone(musicVolume: Math.Min(GameSettings.MaxVolume, _settings.MusicVolume + GameSettings.VolumeStep)));
		_buttonSfxDown.Click += (_, _) => Apply(Clone(sfxVolume: Math.Max(GameSettings.MinVolume, _settings.SfxVolume - GameSettings.VolumeStep)));
		_buttonSfxUp.Click += (_, _) => Apply(Clone(sfxVolume: Math.Min(GameSettings.MaxVolume, _settings.SfxVolume + GameSettings.VolumeStep)));
		_buttonBack.Click += (_, _) => _onBack();
	}

	private void Apply(GameSettings settings)
	{
		_settings = settings;
		Refresh();
		_onChanged(settings);
	}

	private void Refresh()
	{
		GetLabel(_buttonToggleFullscreen).Text = _settings.Fullscreen ? "Fullscreen" : "Windowed";
		_labelMusicVolume.Text = $"{_settings.MusicVolume}%";
		_labelSfxVolume.Text = $"{_settings.SfxVolume}%";
	}

	private GameSettings Clone(bool? fullscreen = null, int? musicVolume = null, int? sfxVolume = null)
	{
		return new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			Fullscreen = fullscreen ?? _settings.Fullscreen,
			MusicVolume = musicVolume ?? _settings.MusicVolume,
			SfxVolume = sfxVolume ?? _settings.SfxVolume,
		};
	}

	private static Label GetLabel(Button button)
	{
		return button.Content as Label
			?? throw new InvalidOperationException($"Button '{button.Id}' does not have a label.");
	}
}
