using Microsoft.Data.Sqlite;
using MusicPlayer.Helper;
using MusicPlayer.Models;
using MusicPlayer.Services;
using MusicPlayer.ViewModels.Pages;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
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
        public event EventHandler<string>? MessageRequested;
        public event EventHandler<Song>? EditTagsRequested;
        #endregion

        #region Command
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand ShuffleCommand { get; }
        public ICommand RepeatCommand { get; }
        public ICommand PlayPauseCommand { get; }
        public ICommand ToggleMuteCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand PlayFromListCommand { get; }
        public ICommand SwitchPageCommand { get; }
        public ICommand PlaySearchSuggestionCommand { get; }
        public ICommand ShowSearchResultsCommand { get; }
        #endregion

        #region Field
        private DispatcherTimer timer = new DispatcherTimer();
        public MusicLibrary Library { get; } = new MusicLibrary();
        public AudioPlayer Player { get; }
        public PlayQueue Queue { get; }
        public ICollectionView MostPlayedView { get; }
        private string searchText;
        public string SearchText
        {
            get => searchText;
            set
            {
                if (searchText == value)
                    return;
                searchText = value;
                searchTextKeywords = TextHelper.NormalizeTextForSearch(searchText).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                IsSearchOpen = !string.IsNullOrWhiteSpace(searchText);
                SearchSongResult = Library.Songs.Where(s => IsThisSongContainSearchText(s, searchTextKeywords)).Take(5).ToList();
                OnPropertyChanged();
            }
        }
        private bool isSearchOpen;
        public bool IsSearchOpen
        {
            get => isSearchOpen;
            set
            {
                if (isSearchOpen == value)
                    return;
                isSearchOpen = value;
                OnPropertyChanged();
            }
        }
        private List<Song> searchSongResult;
        public List<Song> SearchSongResult
        {
            get => searchSongResult;
            private set
            {
                searchSongResult = value;
                OnPropertyChanged();
            }
        }
        private string[] searchTextKeywords = Array.Empty<string>();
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

        private PageViewModel currentPage;
        public PageViewModel CurrentPage
        {
            get => currentPage;
            private set
            {
                currentPage = value;
                OnPropertyChanged();
            }
        }
        public HomePageViewModel HomePage { get; }
        public LibraryPageViewModel LibraryPage { get; }
        public SongCollectionPageViewModel FavoritesPage { get; private set; }
        #endregion

        #region Helper
        private bool isProgressBarSeeking;

        private bool IsThisSongContainSearchText(Song? song, string[] keywords)
        {
            if (song == null)
                return false;

            return keywords.All(word => song.SongInfo.Contains(word, StringComparison.OrdinalIgnoreCase));
        }
        #endregion

        #region Contructor & Init
        public MainViewModel()
        {
            // List view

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

            Player = new AudioPlayer();
            Queue = new PlayQueue();

            // Init Value
            Volume = 0.5;
            timer.Interval = TimeSpan.FromMilliseconds(500);
            searchText = "";
            HomePage = new HomePageViewModel();
            LibraryPage = new LibraryPageViewModel();
            FavoritesPage = new SongCollectionPageViewModel("Your Favorite Song ♡", Library.Songs, item => item is Song { IsFavorite: true }, [nameof(Song.IsFavorite)]);
            currentPage = HomePage;
            searchSongResult = new List<Song>();

            //Event
            Player.SongEnded += HandleSongEnded;
            Player.StateChanged += HandleSongPlayingStateChange;
            timer.Tick += UpdateProgress;
            Player.ListenThresholdReached += RecordCurrentSongListen;
            Library.Songs.CollectionChanged += Songs_CollectionChanged;

            // Command
            NextCommand = new RelayCommand(PlayNextSong, CanPlayNextOrPreviousSong);
            PreviousCommand = new RelayCommand(PlayPreviousSong, CanPlayNextOrPreviousSong);
            ShuffleCommand = new RelayCommand(ChangeShuffleMode);
            RepeatCommand = new RelayCommand(ChangeRepeatMode);
            PlayPauseCommand = new RelayCommand(PlayPause, () => Player.HasSong);
            ToggleMuteCommand = new RelayCommand(ToggleMute);
            RefreshCommand = new RelayCommand(Refresh);
            PlayFromListCommand = new RelayCommand<Song>(PlayFromList);
            SwitchPageCommand = new RelayCommand<PageViewModel>((PageViewModel value) => CurrentPage = value);
            PlaySearchSuggestionCommand = new RelayCommand<Song>(PlaySearchSuggestion);
            ShowSearchResultsCommand = new RelayCommand(ShowSearchResults);
        }
        public void LoadLibrary()
        {
            try
            {
                Library.LoadFromDatabase();

                if (Library.ScanFolders.Count == 0)
                {
                    string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
                    switch (Library.AddScanFolder(folderPath))
                    {
                        case MusicLibrary.AddFolderResult.Success:
                            MessageRequested?.Invoke(this, $"Quet duoc nhac trong thu muc {folderPath}");
                            break;
                        default:
                            MessageRequested?.Invoke(this, $"Khong tim thay thu muc mac dinh.");
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageRequested?.Invoke(this, ex.Message);
            }
        }
        #endregion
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
                MessageRequested?.Invoke(this, "This song no longer exists!!!");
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
            if (CurrentPage is not SongCollectionPageViewModel playListPage)
                return;

            var visibleSongs = playListPage.SongsListView.Cast<Song>().ToList();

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
        private void Refresh()
        {
            try
            {
                List<string> errorList = Library.Refresh();
                if (errorList.Count > 0)
                {
                    string allErrorMessage = string.Join("\n", errorList);
                    MessageRequested?.Invoke(this, $"Some error happen when refresh music library:\n\n{allErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                MessageRequested?.Invoke(this, $"Error happen when refresh. Message: {ex.Message}");
            }
        }
        private void RecordCurrentSongListen(object? sender, EventArgs e)
        {
            if (CurrentSong == null)
                return;

            try
            {
                Library.RecordListen(CurrentSong);
            }
            catch (SqliteException ex)
            {
                MessageRequested?.Invoke(this, $"The play count could not be saved. {ex.Message}");
            }
        }
        private void Songs_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            // e.Action    : loại thay đổi (Add, Remove, Reset, ...)
            // e.OldItems  : các item bị xoá (chỉ có khi Remove/Replace), kiểu IList (không generic)

            if (e.Action == NotifyCollectionChangedAction.Remove && e.OldItems != null)
            {
                foreach (object? oldItem in e.OldItems)
                {
                    if (oldItem is Song song)
                    {
                        Debug.Print($"Remove: {song.Title}");
                        Queue.Remove(song);
                    }
                }
            }
        }
        public void AddScanFolder(string chosenFolderPath)
        {
            try
            {
                switch (Library.AddScanFolder(chosenFolderPath))
                {
                    case MusicLibrary.AddFolderResult.Success:
                        MessageRequested?.Invoke(this, "Succesfully added new music folder.");
                        break;
                    case MusicLibrary.AddFolderResult.Duplicate:
                        MessageRequested?.Invoke(this, "This folder is already in your library.");
                        break;
                    case MusicLibrary.AddFolderResult.NotFound:
                        MessageRequested?.Invoke(this, "Fail: This is not a valid folder.");
                        break;
                    case MusicLibrary.AddFolderResult.SubFolder:
                        MessageRequested?.Invoke(this, "Fail: The parent folder of this folder is already in your library.");
                        break;
                    case MusicLibrary.AddFolderResult.ParentOfExisting:
                        MessageRequested?.Invoke(this, "Fail: This folder contains another folder that is already in your library");
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageRequested?.Invoke(this, ex.Message);
            }
        }
        public void AddSongs(string[] paths)
        {
            try
            {
                List<string> errorList = Library.AddSingleSongFromList(paths);
                if (errorList.Count > 0)
                {
                    string allErrorMessage = string.Join("\n", errorList);
                    MessageRequested?.Invoke(this, $"Some error happen when add new selected songs to your library:\n\n{allErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                MessageRequested?.Invoke(this, $"Error happen when add new selected songs. Message: {ex.Message}");
            }
        }
        public void Shutdown()
        {
            Player.UpdateListeningProgress();
            timer.Stop();
        }
        public void HandleEditTagRequestFromPage(Song song)
        {
            EditTagsRequested?.Invoke(this, song);
        }
        private void PlaySearchSuggestion(Song song)
        {
            var suggestedSongs = Library.Songs
                    .Where(s => s != song)
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(10)
                    .Prepend(song);

            Queue.Load(suggestedSongs, song);
            PlaySong(song);

            IsSearchOpen = false;
        }
        private void ShowSearchResults()
        {
            var keywords = searchTextKeywords;

            CurrentPage = new SearchResultsPageViewModel(
                $"Result for '{searchText}'",
                Library.Songs,
                item => item is Song s && IsThisSongContainSearchText(s, keywords));
            IsSearchOpen = false;
        }
    }
}
