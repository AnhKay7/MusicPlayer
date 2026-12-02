using MusicPlayer.Models;
using MusicPlayer.Services;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;

namespace MusicPlayer.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public event EventHandler<string>? ErrorHappened;
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand ShuffleCommand { get; }
        public ICommand RepeatCommand { get; }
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
            }
        }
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

            Player.SongEnded += SongEndedHandle;

            NextCommand = new RelayCommand(PlayNextSong, CanPlayNextOrPreviousSong);
            PreviousCommand = new RelayCommand(PlayPreviousSong, CanPlayNextOrPreviousSong);
            ShuffleCommand = new RelayCommand(ChangeShuffleMode);
            RepeatCommand = new RelayCommand(ChangeRepeatMode);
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
        public bool CanPlayNextOrPreviousSong()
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

        private void SongEndedHandle(object? sender, EventArgs e)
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
    }
}
