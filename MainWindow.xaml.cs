using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using MusicPlayer.Models;
using MusicPlayer.Services;
using MusicPlayer.ViewModels;
using MusicPlayer.Views;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace MusicPlayer
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        #region Fields
        private DispatcherTimer timer = new DispatcherTimer();
        private double lastVolumeValue = 0.5;
        private readonly MainViewModel vm = new MainViewModel();

        #endregion

        #region Init
        public MainWindow()
        {
            InitializeComponent();

            DataContext = vm;

            vm.ErrorHappened += HandleErrorFromVM;

            vm.Library.Songs.CollectionChanged += Songs_CollectionChanged;

            vm.Player.StateChanged += AudioPlayer_StateChanged;
            vm.Player.ListenThresholdReached += RecordCurrentSongListen;

            timer.Interval = TimeSpan.FromMilliseconds(500);
            timer.Tick += UpdateProgress;

            sldProgress.UserSeekCompleted += SeekAudioPosition;


            SetFavoritesOnly(false);
        }
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                vm.Library.LoadFromDatabase();

                if (vm.Library.ScanFolders.Count == 0)
                {
                    string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
                    switch (vm.Library.AddScanFolder(folderPath))
                    {
                        case MusicLibrary.AddFolderResult.Success:
                            MessageBox.Show($"Quet duoc nhac trong thu muc {folderPath}");
                            break;
                        default:
                            MessageBox.Show($"Khong tim thay thu muc mac dinh.");
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void HandleErrorFromVM(object? sender, string message)
        {
            MessageBox.Show(message);
        }
        #endregion

        #region Progress Bar
        private void UpdateProgress(object? sender, EventArgs e)
        {
            vm.Player.UpdateListeningProgress();
            TimeSpan position = vm.Player.GetCurrentPosition;
            if (!sldProgress.IsUserDragging)
                sldProgress.Value = position.TotalSeconds;
        }
        private void SeekAudioPosition(object? sender, EventArgs e)
        {
            vm.Player.SeekCurrentPosition(TimeSpan.FromSeconds(sldProgress.Value));
        }
        private void sldProgress_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            txtCurrentTime.Text = TimeSpan.FromSeconds(e.NewValue).ToString(@"m\:ss");
        }
        #endregion

        #region Play Song
        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (!e.Cancel)
            {
                // Tính nốt phần nghe sau tick cuối trước khi thoát.
                vm.Player.UpdateListeningProgress();
                timer.Stop();
            }
        }

        private void RecordCurrentSongListen(object? sender, EventArgs e)
        {
            if (vm.CurrentSong == null)
                return;

            try
            {
                vm.Library.RecordListen(vm.CurrentSong);
            }
            catch (SqliteException ex)
            {
                MessageBox.Show(this, $"The play count could not be saved. {ex.Message}", "Play Count Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void lvSongs_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lvSongs.SelectedItem is Song song)
                vm.PlayFromList(song);
        }
        #endregion

        #region PlayingBar

        private void butPlayStop_Click(object sender, RoutedEventArgs e)
        {
            if (!vm.Player.HasSong)
                return;
            if (vm.Player.IsPlaying)
                vm.Player.Pause();
            else
                vm.Player.Resume();
        }
        private void AudioPlayer_StateChanged(object? sender, EventArgs e)
        {
            btnPlayStop.Content = vm.Player.IsPlaying ? "⏸" : "▶";
            if (vm.Player.IsPlaying)
                timer.Start();
            else
                timer.Stop();
            UpdateProgress(sender, e);
        }
        #endregion

        #region Volume
        private void ChangeVolumeIcon()
        {
            double value = sldVolume.Value;
            if (value == 0)
            {
                txtVolumeIcon.Text = "🔇";
            }
            else if (value > 0.7)
            {
                txtVolumeIcon.Text = "🔊";
            }
            else
                txtVolumeIcon.Text = "🔉";
        }
        private void sldVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            vm.Player.Volume = e.NewValue;
            ChangeVolumeIcon();
        }
        private void txtVolumeIcon_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sldVolume.Value > 0)
            {
                lastVolumeValue = sldVolume.Value;
                sldVolume.Value = 0;
            }
            else
            {
                sldVolume.Value = lastVolumeValue;
            }
        }
        #endregion

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            btnAdd.ContextMenu.PlacementTarget = btnAdd;
            btnAdd.ContextMenu.IsOpen = true;
        }

        private void menuAddFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog();
            dialog.Title = "Select Music Folder";
            bool? result = dialog.ShowDialog();
            if (result != true)
            {
                Debug.Print("User cancel choosing folder");
                return;
            }

            try
            {
                string chosenFolderPath = dialog.FolderName;
                switch (vm.Library.AddScanFolder(chosenFolderPath))
                {
                    case MusicLibrary.AddFolderResult.Success:
                        MessageBox.Show("Succesfully added new music folder.");
                        break;
                    case MusicLibrary.AddFolderResult.Duplicate:
                        MessageBox.Show("This folder is already in your library.");
                        break;
                    case MusicLibrary.AddFolderResult.NotFound:
                        MessageBox.Show("Fail: This is not a valid folder.");
                        break;
                    case MusicLibrary.AddFolderResult.SubFolder:
                        MessageBox.Show("Fail: The parent folder of this folder is already in your library.");
                        break;
                    case MusicLibrary.AddFolderResult.ParentOfExisting:
                        MessageBox.Show("Fail: This folder contains another folder that is already in your library");
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                List<string> errorList = vm.Library.Refresh();
                if (errorList.Count > 0)
                {
                    string allErrorMessage = string.Join("\n", errorList);
                    MessageBox.Show(
                        $"Some error happen when refresh music library:\n\n{allErrorMessage}",
                        "Partial Refresh Errors",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                        );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error happen when refresh. Message: {ex.Message}", "Refresh Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void menuManageScanFolder_Click(object sender, RoutedEventArgs e)
        {
            Window manageFolderWindow = new ManageFoldersWindow(vm.Library);
            manageFolderWindow.Owner = this;
            manageFolderWindow.ShowDialog();
        }

        private void menuAddSongs_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog();
            dialog.Title = "Select New Songs";
            dialog.Filter = "MP3 files (*.mp3)|*.mp3";
            dialog.Multiselect = true;
            bool? result = dialog.ShowDialog();
            if (result != true)
            {
                Debug.Print("User cancel choosing new songs");
                return;
            }
            string[] paths = dialog.FileNames;

            try
            {
                List<string> errorList = vm.Library.AddSingleSongFromList(paths);
                if (errorList.Count > 0)
                {
                    string allErrorMessage = string.Join("\n", errorList);
                    MessageBox.Show(
                        $"Some error happen when add new selected songs to your library:\n\n{allErrorMessage}",
                        "Partial Errors",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                        );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error happen when add new selected songs. Message: {ex.Message}", "Add selected song Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                        vm.Queue.Remove(song);
                    }
                }
            }
        }

        private void menuEditTags_Click(object sender, RoutedEventArgs e)
        {
            if (lvSongs.SelectedItem is Song song)
            {
                TagEditorViewModel tagEditorViewModel;

                try
                {
                    tagEditorViewModel = new TagEditorViewModel(song, vm.Library);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error happen when reading {song.Title} tag. Message: {ex.Message}", "File Tag Reading Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Window tagEditorWindow = new TagEditorWindow(tagEditorViewModel);
                tagEditorWindow.Owner = this;
                tagEditorWindow.ShowDialog();
            }
        }

        private void Favorite_Click(
            object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.DataContext is Song song)
            {
                try
                {
                    vm.Library.ToggleFavorite(song);
                    if (vm.FavoritesOnly)
                        vm.SongsView.Refresh();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message,
                        "Favorite Error");
                }
            }
        }

        private void SetFavoritesOnly(bool value)
        {
            vm.FavoritesOnly = value;

            btnAllSongs.Background = vm.FavoritesOnly
                ? Brushes.Transparent
                : Brushes.DarkSlateGray;

            btnFavoritesOnly.Background = vm.FavoritesOnly
                ? Brushes.DarkSlateGray
                : Brushes.Transparent;
        }

        private void btnAllSongs_Click(
            object sender, RoutedEventArgs e)
        {
            SetFavoritesOnly(false);
        }

        private void btnFavoritesOnly_Click(
            object sender, RoutedEventArgs e)
        {
            SetFavoritesOnly(true);
        }
    }
}