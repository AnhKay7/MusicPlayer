using MusicPlayer.Models;
using MusicPlayer.Services;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace MusicPlayer.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        #region Event
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public event EventHandler<string>? ErrorHappened;
        #endregion

        #region Command
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand ShuffleCommand { get; }
        public ICommand RepeatCommand { get; }
        public ICommand PlayPauseCommand { get; }
        public ICommand ToggleMuteCommand { get; }
        public ICommand ToggleFavoriteCommand { get; }
        public ICommand ShowAllSongsCommand { get; }
        public ICommand ShowFavoritesCommand { get; }
        #endregion

        #region Field
        private DispatcherTimer timer = new DispatcherTimer();
        public MusicLibrary Library { get; } = new MusicLibrary();
        public AudioPlayer Player { get; }
        public PlayQueue Queue { get; }
        public ICollectionView SongsView { get; }
        public ICollectionView MostPlayedView { get; }
        private bool favoritesOnly;
        public bool FavoritesOnly
        {
            get => favoritesOnly;
            set
            {
                if (favoritesOnly == value)
                    return;
                favoritesOnly = value;
                SongsView.Refresh();
                OnPropertyChanged();
            }
        }
        private Song? currentSong;
        public Song? CurrentSong
        {
            get => currentSong;
            set
            {
                currentSong = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CurrentEndTimeText));
            }
        }
        private bool isPlaying;
        public bool IsPlaying
        {
            get => isPlaying;
            private set
            {
                if (isPlaying == value)
                    return;
                isPlaying = value;
                OnPropertyChanged();
            }
        }
        private double lastVolumeValue;
        public double Volume
        {
            get => Player.Volume;
            set
            {
                if (value == Player.Volume)
                    return;
                Player.Volume = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(VolumeIcon));
            }
        }
        public string VolumeIcon
        {
            get
            {
                if (Volume == 0)
                {
                    return "🔇";
                }
                else if (Volume > 0.7)
                {
                    return "🔊";
                }
                else
                    return "🔉";
            }
        }
        private double position;
        public double Position
        {
            get => position;
            set
            {
                if (position == value)
                    return;
                position = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CurrentTimeText));
                OnPropertyChanged(nameof(CurrentEndTimeText));
            }
        }

        public string CurrentTimeText
        {
            get
            {
                int totalSeconds = (int)Position;
                int minutes = totalSeconds / 60;
                int seconds = totalSeconds % 60;
                return $"{minutes}:{seconds:D2}";
            }
        }
        public string CurrentEndTimeText
        {
            get
            {
                if (CurrentSong == null)
                    return "-0:00";
                int totalSeconds = (int)Math.Max(CurrentSong.Duration.TotalSeconds - Position, 0);
                int minutes = totalSeconds / 60;
                int seconds = totalSeconds % 60;
                return $"-{minutes}:{seconds:D2}";
            }
        }
        #endregion
        #region Helper
        private bool isProgressBarSeeking;
        #endregion
        public MainViewModel()
        {
            SongsView = CollectionViewSource.GetDefaultView(
                Library.Songs);

            SongsView.Filter = item =>
            {
                if (item is not Song song)
                    return false;

                return !favoritesOnly || song.IsFavorite;
            };

            Player = new AudioPlayer();
            Queue = new PlayQueue();

            var mostPlayed = new ListCollectionView(Library.Songs)
            {
                Filter = item => item is Song { PlayedCount: > 0 }
            };
            mostPlayed.SortDescriptions.Add(new SortDescription(nameof(Song.PlayedCount), ListSortDirection.Descending));
            mostPlayed.SortDescriptions.Add(new SortDescription(nameof(Song.Title), ListSortDirection.Ascending));
            mostPlayed.LiveFilteringProperties.Add(nameof(Song.PlayedCount));
            mostPlayed.IsLiveFiltering = true;
            mostPlayed.IsLiveSorting = true;
            MostPlayedView = mostPlayed;

            // Init Value
            Volume = 0.5;
            timer.Interval = TimeSpan.FromMilliseconds(500);
            FavoritesOnly = false;

            //Event
            Player.SongEnded += HandleSongEnded;
            Player.StateChanged += HandleSongPlayingStateChange;
            timer.Tick += UpdateProgress;

            // Command
            NextCommand = new RelayCommand(PlayNextSong, CanPlayNextOrPreviousSong);
            PreviousCommand = new RelayCommand(PlayPreviousSong, CanPlayNextOrPreviousSong);
            ShuffleCommand = new RelayCommand(ChangeShuffleMode);
            RepeatCommand = new RelayCommand(ChangeRepeatMode);
            PlayPauseCommand = new RelayCommand(PlayPause, () => Player.HasSong);
            ToggleMuteCommand = new RelayCommand(ToggleMute);
            ToggleFavoriteCommand = new RelayCommand<Song>(ToggleFavorite);
            ShowAllSongsCommand = new RelayCommand(() => FavoritesOnly = false);
            ShowFavoritesCommand = new RelayCommand(() => FavoritesOnly = true);
        }
        private void ChangeShuffleMode()
        {
            if (Queue.IsShuffleEnable)
                Queue.TurnOffShuffle();
            else
                Queue.TurnOnShuffle();
        }

        private void ChangeRepeatMode()
        {
            Queue.ChangeRepeatMode();
        }

        public void PlaySong(Song song)
        {
            if (!Player.Play(song.FilePath))
            {
                ErrorHappened?.Invoke(this, "This song no longer exists!!!");
                return;
            }
            CurrentSong?.UnloadCoverArt();
            song.LoadNewCoverArt();
            CurrentSong = song;
        }
        public void PlayNextSong()
        {
            Queue.MoveNext();
            Song? nextSong = Queue.Current;
            if (nextSong != null)
                PlaySong(nextSong);
        }
        public void PlayPreviousSong()
        {
            Queue.MovePrevious();
            Song? previousSong = Queue.Current;
            if (previousSong != null)
                PlaySong(previousSong);
        }
        private bool CanPlayNextOrPreviousSong()
        {
            if (CurrentSong == null || Queue.TotalSongsInQueue < 2)
                return false;
            return true;
        }

        public void PlayFromList(Song song)
        {
            var visibleSongs = SongsView.Cast<Song>().ToList();

            Queue.Load(visibleSongs, song);
            PlaySong(song);
        }

        private void HandleSongEnded(object? sender, EventArgs e)
        {
            switch (Queue.CurrentRepeatMode)
            {
                case PlayQueue.RepeatMode.Off:
                    if (!Queue.IsListFinished)
                        PlayNextSong();
                    break;
                case PlayQueue.RepeatMode.All:
                    PlayNextSong();
                    break;
                default:
                    if (CurrentSong != null)
                        PlaySong(CurrentSong);
                    break;
            }
        }
        private void HandleSongPlayingStateChange(object? sender, EventArgs e)
        {
            IsPlaying = Player.IsPlaying;
            if (IsPlaying)
                timer.Start();
            else
                timer.Stop();
            UpdateProgress(sender, e);
        }
        private void PlayPause()
        {
            if (Player.IsPlaying)
                Player.Pause();
            else
                Player.Resume();
        }
        private void ToggleMute()
        {
            if (Volume > 0)
            {
                lastVolumeValue = Volume;
                Volume = 0;
            }
            else
            {
                Volume = lastVolumeValue;
            }
        }
        private void ToggleFavorite(Song song)
        {
            try
            {
                Library.ToggleFavorite(song);
                if (FavoritesOnly)
                    SongsView.Refresh();
            }
            catch (Exception ex)
            {
                ErrorHappened?.Invoke(this, ex.Message);
            }
        }
        private void UpdateProgress(object? sender, EventArgs e)
        {
            Player.UpdateListeningProgress();
            if (isProgressBarSeeking)
                return;
            TimeSpan position = Player.GetCurrentPosition;
            Position = position.TotalSeconds;
        }
        public void BeginSeek()
        {
            isProgressBarSeeking = true;
        }
        public void EndSeek()
        {
            isProgressBarSeeking = false;
            Player.SeekCurrentPosition(TimeSpan.FromSeconds(Position));
        }
    }
}
