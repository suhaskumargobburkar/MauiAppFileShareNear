using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace MauiAppFileShareNear
{
    public partial class MainPage : ContentPage
    {
        public ObservableCollection<FileItem> Files { get; } = new();

        public MainPage()
        {
            InitializeComponent();
            BindingContext = this;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadFilesAsync();
        }

        private async void OnLoadFilesClicked(object? sender, EventArgs e)
        {
            await LoadFilesAsync();
        }

        private async Task LoadFilesAsync()
        {
            var folderPath = FileSystem.AppDataDirectory;

            try
            {
                await CopySampleFileToInternalStorageAsync(folderPath);

                var filePaths = Directory.EnumerateFiles(folderPath, "*", SearchOption.AllDirectories)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                Files.Clear();
                foreach (var filePath in filePaths)
                {
                    Files.Add(new FileItem(Path.GetRelativePath(folderPath, filePath), filePath));
                }
            }
            catch (UnauthorizedAccessException)
            {
                await DisplayAlert("Access denied", "The app does not have permission to read its internal files.", "OK");
            }
            catch (IOException ex)
            {
                await DisplayAlert("Could not load files", ex.Message, "OK");
            }
        }

        private static async Task CopySampleFileToInternalStorageAsync(string appDataDirectory)
        {
            const string assetPath = "SampleFiles/sample.txt";
            var sampleFolder = Path.Combine(appDataDirectory, "SampleFiles");
            var destinationPath = Path.Combine(sampleFolder, "sample.txt");

            if (File.Exists(destinationPath))
            {
                return;
            }

            Directory.CreateDirectory(sampleFolder);
            await using var source = await FileSystem.OpenAppPackageFileAsync(assetPath);
            await using var destination = File.Create(destinationPath);
            await source.CopyToAsync(destination);
        }

        private async void OnShareFileClicked(object? sender, EventArgs e)
        {
            if (sender is not Button { CommandParameter: string filePath } || !File.Exists(filePath))
            {
                await DisplayAlert("File unavailable", "This file no longer exists or cannot be accessed.", "OK");
                return;
            }

            try
            {
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = $"Share {Path.GetFileName(filePath)}",
                    File = new ShareFile(filePath)
                });
            }
            catch (FeatureNotSupportedException)
            {
                await DisplayAlert("Sharing unavailable", "File sharing is not supported on this device.", "OK");
            }
            catch (PermissionException)
            {
                await DisplayAlert("Permission denied", "The app is not permitted to share this file.", "OK");
            }
        }

        public sealed record FileItem(string Name, string FullPath);
    }
}
