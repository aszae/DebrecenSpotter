using System.Net.Http.Json;
using System.Text.Json;
using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Client.Pages;

public partial class Map
{
    private bool coverImageFailed;
    private bool isTogglingLike;
    private bool isTogglingVisit;
    private bool isSightGalleryOpen;
    private bool isLoadingGallery;
    private bool galleryFetchedForCurrentSight;
    private int galleryRequestVersion;
    private List<string> sightGalleryUrls = [];
    private string? activeLightboxUrl;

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
        galleryFetchedForCurrentSight = false;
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
                loadError = "Could not load sight images.";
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
}