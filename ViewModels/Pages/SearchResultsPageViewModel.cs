using MusicPlayer.Models;
using System.Collections.ObjectModel;

namespace MusicPlayer.ViewModels.Pages
{
    public class SearchResultsPageViewModel : SongCollectionPageViewModel
    {
        public SearchResultsPageViewModel(string playListTitle, ObservableCollection<Song> playlist,
            Predicate<object>? predicate = null, string[]? liveProperties = null) : base(playListTitle, playlist, predicate, liveProperties) { }
    }
}
