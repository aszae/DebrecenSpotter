using System.Net.Http.Json;
using System.Text.Json;
using DebrecenSpotter.Client.Extensions;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Components.Forms;

namespace DebrecenSpotter.Client.Pages;

public partial class Map
{
    private const int SightImageDescriptionPreviewLength = 80;
    private const int SpottingDescriptionPreviewLength = 80;

    private bool coverImageFailed;
    private bool isTogglingLike;
    private bool isTogglingVisit;
    private bool isTogglingSpottingLike;
    private bool isSpottingDescriptionExpanded;
    private bool isSightGalleryOpen;
    private bool isLoadingGallery;
    private bool isUploadingSightImage;
    private bool isSightImageEditorOpen;
    private bool galleryFetchedForCurrentSight;
    private bool galleryLoadFailed;
    private int galleryRequestVersion;
    private List<SightImageResponseDto> sightGalleryImages = [];
    private HashSet<int> expandedSightImageDescriptions = [];
    private string? activeLightboxCoverImageUrl;
    private string? activeLightboxImageAlt;
    private int ActiveLightboxImageIndex =>
        activeLightboxImageId is int imageId
            ? sightGalleryImages.FindIndex(image => image.Id == imageId)
            : -1;
    private SightImageResponseDto? ActiveLightboxImage =>
        ActiveLightboxImageIndex >= 0 ? sightGalleryImages[ActiveLightboxImageIndex] : null;
    private string? ActiveLightboxImageUrl =>
        activeLightboxCoverImageUrl ?? ResolveImageUrl(ActiveLightboxImage?.ImagePath);
    private string ActiveLightboxImageAlt =>
        activeLightboxImageAlt ?? selectedSight?.Name ?? "Sight image";
    private string SightGalleryCountLabel =>
        galleryFetchedForCurrentSight ? sightGalleryImages.Count.ToString() : "...";
    private int? activeLightboxImageId;
    private string? galleryUploadError;
    private string? spottingLikeError;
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
            var saved = await SendLikeRequestAsync(
                $"api/sights/{sight.Id}/likes",
                prevLiked,
                message => loadError = message,
                "Could not save the like.",
                "An error occurred while sending the like.");

            if (!saved)
            {
                sight.IsLikedByCurrentUser = prevLiked;
                sight.LikesCount = prevCount;
            }
            else if (selectedMapMarkerFilter == MapMarkerFilter.LikedByMe)
            {
                await UpdateMapMarkersAsync("Could not update map points after saving the like.");
            }
        }
        finally
        {
            isTogglingLike = false;
        }
    }

    private async Task ToggleSpottingLikeAsync()
    {
        var spotting = selectedSpotting;
        if (spotting is null || isTogglingSpottingLike) return;

        isTogglingSpottingLike = true;
        spottingLikeError = null;
        var wasLiked = spotting.IsLikedByCurrentUser;
        var previousLikesCount = spotting.LikesCount;

        spotting.IsLikedByCurrentUser = !wasLiked;
        spotting.LikesCount = Math.Max(0, previousLikesCount + (spotting.IsLikedByCurrentUser ? 1 : -1));

        try
        {
            var saved = await SendLikeRequestAsync(
                $"api/spottings/{spotting.Id}/likes",
                wasLiked,
                message =>
                {
                    if (selectedSpotting == spotting)
                    {
                        spottingLikeError = message;
                    }
                },
                "Could not save the like.",
                "An error occurred while sending the like.");

            if (!saved)
            {
                spotting.IsLikedByCurrentUser = wasLiked;
                spotting.LikesCount = previousLikesCount;
            }
            else if (selectedSpotting == spotting && selectedMapMarkerFilter == MapMarkerFilter.LikedByMe)
            {
                await UpdateMapMarkersAsync("Could not update map points after saving the spotting like.");
            }
        }
        finally
        {
            isTogglingSpottingLike = false;
        }
    }

    private async Task DeleteSelectedPointAsync()
    {
        var sight = selectedSight;
        var spotting = selectedSpotting;
        if (isDeletingSelectedPoint) return;

        string endpoint;
        if (sight is not null)
        {
            if (!isAdmin) return;
            endpoint = $"api/sights/{sight.Id}";
        }
        else if (spotting is not null)
        {
            if (currentUserId != spotting.UserId) return;
            endpoint = $"api/spottings/{spotting.Id}";
        }
        else return;

        isDeletingSelectedPoint = true;
        loadError = null;
        try
        {
            using var response = await Http.DeleteAsync(endpoint);
            if (!response.IsSuccessStatusCode)
            {
                loadError = await response.ReadErrorMessageAsync("Could not delete the map point.");
                return;
            }

            if (sight is not null)
            {
                sights.Remove(sight);
            }
            else if (spotting is not null)
            {
                spottings.Remove(spotting);
            }

            CloseDetails();
            await UpdateMapMarkersAsync("Could not update map points after deletion. Reload the page to see the change.");
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            loadError = "Could not connect to the server to delete the map point.";
        }
        finally
        {
            isDeletingSelectedPoint = false;
        }
    }

    private async Task<bool> SendLikeRequestAsync(
        string endpoint,
        bool wasLiked,
        Action<string> reportError,
        string saveError,
        string requestError)
    {
        try
        {
            using var response = wasLiked
                ? await Http.DeleteAsync(endpoint)
                : await Http.PostAsync(endpoint, null);

            if (!response.IsSuccessStatusCode)
            {
                reportError(saveError);
                return false;
            }

            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            reportError(requestError);
            return false;
        }
    }

    private void ToggleSpottingDescription()
    {
        isSpottingDescriptionExpanded = !isSpottingDescriptionExpanded;
    }

    private void ResetSpottingCardState()
    {
        spottingImageFailed = false;
        isSpottingDescriptionExpanded = false;
        spottingLikeError = null;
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
        activeLightboxImageId = null;
        activeLightboxCoverImageUrl = null;
        activeLightboxImageAlt = null;
        sightGalleryImages = [];
        expandedSightImageDescriptions.Clear();
    }

    private async Task ToggleSightGalleryAsync()
    {
        isSightGalleryOpen = !isSightGalleryOpen;

        var sight = selectedSight;
        if (isSightGalleryOpen && sight is not null)
        {
            loadError = null;
            await LoadSightGalleryAsync(sight);
        }
    }

    private async Task RetrySightGalleryAsync()
    {
        if (selectedSight is { } sight)
        {
            await LoadSightGalleryAsync(sight);
        }
    }

    private async Task LoadSightGalleryAsync(SightResponseDto sight)
    {
        if (selectedSight != sight || galleryFetchedForCurrentSight || isLoadingGallery)
        {
            return;
        }

        galleryLoadFailed = false;
        var requestVersion = ++galleryRequestVersion;
        isLoadingGallery = true;

        try
        {
            var images = await Http.GetFromJsonAsync<List<SightImageResponseDto>>($"api/sights/{sight.Id}/images")
                ?? throw new JsonException("The sight images response was empty.");
            if (selectedSight != sight || requestVersion != galleryRequestVersion)
                return;

            foreach (var image in images)
            {
                AddSightGalleryImage(image);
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
                StateHasChanged();
            }
        }
    }

    private void AddSightGalleryImage(SightImageResponseDto image)
    {
        var imageUrl = ResolveImageUrl(image.ImagePath);
        if (string.IsNullOrWhiteSpace(imageUrl) ||
            sightGalleryImages.Any(existing =>
                string.Equals(ResolveImageUrl(existing.ImagePath), imageUrl, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        sightGalleryImages.Add(image);
    }

    private void ToggleSightImageDescription(int imageId)
    {
        if (!expandedSightImageDescriptions.Remove(imageId))
        {
            expandedSightImageDescriptions.Add(imageId);
        }
    }

    private void OpenSightImageFocus(int imageId)
    {
        activeLightboxImageId = imageId;
        activeLightboxCoverImageUrl = null;
        var image = sightGalleryImages.FirstOrDefault(galleryImage => galleryImage.Id == imageId);
        activeLightboxImageAlt = string.IsNullOrWhiteSpace(image?.Description)
            ? selectedSight?.Name ?? "Sight image"
            : image.Description;
    }

    private void OpenCoverImageFocus(string imageUrl, string altText)
    {
        activeLightboxImageId = null;
        activeLightboxCoverImageUrl = imageUrl;
        activeLightboxImageAlt = altText;
    }

    private void CloseSightImageFocus()
    {
        activeLightboxImageId = null;
        activeLightboxCoverImageUrl = null;
        activeLightboxImageAlt = null;
    }

    private void ChangeSightImageFocus(int offset)
    {
        var targetIndex = ActiveLightboxImageIndex + offset;
        if (targetIndex < 0 || targetIndex >= sightGalleryImages.Count)
        {
            return;
        }

        activeLightboxImageId = sightGalleryImages[targetIndex].Id;
        var image = sightGalleryImages[targetIndex];
        activeLightboxImageAlt = string.IsNullOrWhiteSpace(image.Description)
            ? selectedSight?.Name ?? "Sight image"
            : image.Description;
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
                AddSightGalleryImage(createdImage);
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