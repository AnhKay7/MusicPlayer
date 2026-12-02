using MusicPlayer.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Data;

namespace MusicPlayer.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public MusicLibrary Library { get; } = new MusicLibrary();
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
        }
    }
}
