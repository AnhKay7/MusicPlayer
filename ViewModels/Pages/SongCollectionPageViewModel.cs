using MusicPlayer.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace MusicPlayer.ViewModels.Pages
{
    public class SongCollectionPageViewModel : PageViewModel
    {
        private string title;
        public string Title
        {
            get => title;
            set
            {
                if (title == value)
                    return;
                title = value;
                OnPropertyChanged();
            }
        }
        public ICollectionView SongsListView { get; }
        public SongCollectionPageViewModel(string playListTitle, ObservableCollection<Song> playlist, 
            Predicate<object>? predicate = null, string[]? liveProperties = null)
        {
            title = playListTitle;

            var liveList = new ListCollectionView(playlist)
            {
                Filter = predicate
            };
            if (liveProperties != null)
            {
                foreach (string property in liveProperties)
                    liveList.LiveFilteringProperties.Add(property);
                liveList.IsLiveFiltering = true;
            }

            SongsListView = liveList;
        }
    }
}
