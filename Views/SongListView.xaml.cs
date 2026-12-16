using MusicPlayer.Models;
using MusicPlayer.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace MusicPlayer.Views
{
    public partial class SongListView : UserControl
    {
        public SongListView()
        {
            InitializeComponent();
        }

        private void menuEditTags_Click(object sender, RoutedEventArgs e)
        {
            if (lvSongs.SelectedItem is Song song)
            {
                if (Window.GetWindow(this)?.DataContext is not MainViewModel mainViewModel)
                    return;

                mainViewModel.HandleEditTagRequestFromPage(song);
            }
        }
    }
}
