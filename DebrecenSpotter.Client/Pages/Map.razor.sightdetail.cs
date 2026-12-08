using System.Net.Http.Json;
using System.Text.Json;
using DebrecenSpotter.Client.Extensions;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Components.Forms;

namespace DebrecenSpotter.Client.Pages;

public partial class Map
{
    private bool coverImageFailed;
    private bool isTogglingLike;
    private bool isTogglingVisit;
    private bool isSightGalleryOpen;
    private bool isLoadingGallery;
    private bool isUploadingSightImage;
    private bool isSightImageEditorOpen;
    private bool galleryFetchedForCurrentSight;
    private bool galleryLoadFailed;
    private int galleryRequestVersion;
    private List<string> sightGalleryUrls = [];
    private string? activeLightboxUrl;
    private string? galleryUploadError;
    private string newSightImageDescription = string.Empty;
    private IBrowserFile? newSightGalleryImage;

    private async Task ToggleLikeAsync()
    {
        var sight = selectedSight;
        if (sight is null || isTogglingLike) return;

        loadError = null;
        isTogglingLike = true;
        var prevLiked = sight.IsLikedByCurrentUser;
        var prevCount = sight.LikesCount;

        sight.IsLikedByCurrentUser = !prevLiked;
        sight.LikesCount = Math.Max(0, prevCount + (sight.IsLikedByCurrentUser ? 1 : -1));

        try
        {
            using var response = prevLiked
                ? await Http.DeleteAsync($"api/sights/{sight.Id}/likes")
                : await Http.PostAsync($"api/sights/{sight.Id}/likes", null);

            if (!response.IsSuccessStatusCode)
            {
                sight.IsLikedByCurrentUser = prevLiked;
                sight.LikesCount = prevCount;
                loadError = "Could not save the like.";
            }
            else if (selectedMapMarkerFilter == MapMarkerFilter.LikedByMe)
            {
                await UpdateMapMarkersAsync("Could not update map points after saving the like.");
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            sight.IsLikedByCurrentUser = prevLiked;
            sight.LikesCount = prevCount;
            loadError = "An error occurred while sending the like.";
        }
        finally
        {
            isTogglingLike = false;
        }
    }

    private async Task ToggleVisitAsync()
    {
        var sight = selectedSight;
        if (sight is null || isTogglingVisit) return;

        loadError = null;
        isTogglingVisit = true;
        var prevVisited = sight.IsVisitedByCurrentUser;
        var prevCount = sight.VisitsCount;

        sight.IsVisitedByCurrentUser = !prevVisited;
        sight.VisitsCount = Math.Max(0, prevCount + (sight.IsVisitedByCurrentUser ? 1 : -1));

        try
        {
            using var response = prevVisited
                ? await Http.DeleteAsync($"api/sights/{sight.Id}/visits")
                : await Http.PostAsync($"api/sights/{sight.Id}/visits", null);

            if (!response.IsSuccessStatusCode)
            {
                sight.IsVisitedByCurrentUser = prevVisited;
                sight.VisitsCount = prevCount;
                loadError = "Could not save the visit.";
            }
            else if (selectedMapMarkerFilter == MapMarkerFilter.VisitedByMe)
            {
                await UpdateMapMarkersAsync("Could not update map points after saving the visit.");
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            sight.IsVisitedByCurrentUser = prevVisited;
            sight.VisitsCount = prevCount;
            loadError = "An error occurred while sending the visit.";
        }
        finally
        {
            isTogglingVisit = false;
        }
    }

    private void ResetSightCardState()
    {
        coverImageFailed = false;
        isSightGalleryOpen = false;
        isLoadingGallery = false;
        isUploadingSightImage = false;
        isSightImageEditorOpen = false;
        galleryFetchedForCurrentSight = false;
        galleryLoadFailed = false;
        galleryUploadError = null;
        newSightImageDescription = string.Empty;
        newSightGalleryImage = null;
        galleryRequestVersion++;
        activeLightboxUrl = null;
        sightGalleryUrls = [];
    }

    private async Task ToggleSightGalleryAsync()
    {
        isSightGalleryOpen = !isSightGalleryOpen;

        var sight = selectedSight;
        if (!isSightGalleryOpen || sight is null || galleryFetchedForCurrentSight || isLoadingGallery)
            return;

        loadError = null;
        galleryLoadFailed = false;
        var requestVersion = ++galleryRequestVersion;
        isLoadingGallery = true;

        try
        {
            var images = await Http.GetFromJsonAsync<List<SightImageResponseDto>>($"api/sights/{sight.Id}/images")
                ?? throw new JsonException("The sight images response was empty.");
            if (selectedSight != sight || !isSightGalleryOpen || requestVersion != galleryRequestVersion)
                return;

            foreach (var image in images)
            {
                AddResolvedUrl(sightGalleryUrls, image.ImagePath);
            }
            galleryFetchedForCurrentSight = true;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (selectedSight == sight && requestVersion == galleryRequestVersion)
            {
                galleryLoadFailed = true;
            }
        }
        finally
        {
            if (selectedSight == sight && requestVersion == galleryRequestVersion)
            {
                isLoadingGallery = false;
            }
        }
    }

    private void OpenSightImageEditor()
    {
        if (selectedSight is null) return;

        galleryUploadError = null;
        newSightImageDescription = string.Empty;
        newSightGalleryImage = null;
        isSightImageEditorOpen = true;
    }

    private void CloseSightImageEditor()
    {
        if (isUploadingSightImage) return;

        isSightImageEditorOpen = false;
        galleryUploadError = null;
        newSightImageDescription = string.Empty;
        newSightGalleryImage = null;
    }

    private void SelectSightGalleryImage(InputFileChangeEventArgs args)
    {
        if (args.File.Size > MaxImageSize)
        {
            newSightGalleryImage = null;
            galleryUploadError = "Image size must not exceed 10 MB.";
            return;
        }

        newSightGalleryImage = args.File;
        galleryUploadError = null;
    }

    private async Task SubmitSightImageAsync()
    {
        var sight = selectedSight;
        var image = newSightGalleryImage;
        if (sight is null || image is null || isUploadingSightImage) return;

        if (string.IsNullOrWhiteSpace(newSightImageDescription))
        {
            galleryUploadError = "Description is required.";
            return;
        }

        if (newSightImageDescription.Length > 300)
        {
            galleryUploadError = "Description cannot exceed 300 characters.";
            return;
        }

        isUploadingSightImage = true;
        galleryUploadError = null;

        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(newSightImageDescription.Trim()), "Description");
            content.Add(await CreateImageContentAsync(image), "image", image.Name);

            using var response = await Http.PostAsync($"api/sights/{sight.Id}/images", content);
            if (!response.IsSuccessStatusCode)
            {
                if (selectedSight == sight)
                {
                    galleryUploadError = await response.ReadErrorMessageAsync("Could not upload the sight image.");
                }
                return;
            }

            var createdImage = await response.Content.ReadFromJsonAsync<SightImageResponseDto>();
            if (createdImage is null ||
                createdImage.Id <= 0 ||
                createdImage.SightId != sight.Id ||
                string.IsNullOrWhiteSpace(createdImage.ImagePath))
            {
                if (selectedSight == sight)
                {
                    galleryUploadError = "The server returned an invalid image response.";
                }
                return;
            }

            if (selectedSight == sight)
            {
                AddResolvedUrl(sightGalleryUrls, createdImage.ImagePath);
                galleryLoadFailed = false;
                isSightImageEditorOpen = false;
                galleryUploadError = null;
                newSightImageDescription = string.Empty;
                newSightGalleryImage = null;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            if (selectedSight == sight)
            {
                galleryUploadError = "Could not connect to the server to upload the image.";
            }
        }
        catch (JsonException)
        {
            if (selectedSight == sight)
            {
                galleryUploadError = "The server returned an invalid image response.";
            }
        }
        catch (IOException)
        {
            if (selectedSight == sight)
            {
                galleryUploadError = "Could not read the selected image. Choose a smaller image and try again.";
            }
        }
        finally
        {
            if (selectedSight == sight)
            {
                isUploadingSightImage = false;
            }
        }
    }
}