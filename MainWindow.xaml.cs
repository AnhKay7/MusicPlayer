using Microsoft.Win32;
using MusicPlayer.Models;
using MusicPlayer.ViewModels;
using MusicPlayer.Views;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace MusicPlayer
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// REFACTOR!!! ;))
    /// </summary>
    public partial class MainWindow : Window
    {
        #region Fields
        private readonly MainViewModel vm = new MainViewModel();

        #endregion

        #region Init
        public MainWindow()
        {
            InitializeComponent();

            DataContext = vm;

            vm.MessageRequested += HandleMessageFromVM;

            sldProgress.UserSeekStarted += BeginSeek;
            sldProgress.UserSeekCompleted += EndSeek;
        }
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            vm.LoadLibrary();
        }

        private void HandleMessageFromVM(object? sender, string message)
        {
            MessageBox.Show(message);
        }
        #endregion

        #region Progress Bar
        private void BeginSeek(object? sender, EventArgs e)
        {
            vm.BeginSeek();
        }
        private void EndSeek(object? sender, EventArgs e)
        {
            vm.EndSeek();
        }
        #endregion

        #region Play Song
        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (!e.Cancel)
            {
                vm.Shutdown();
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

            vm.AddScanFolder(dialog.FolderName);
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

            vm.AddSongs(dialog.FileNames);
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
    }
}