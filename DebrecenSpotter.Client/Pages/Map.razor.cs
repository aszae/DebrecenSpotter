using System.Security.Claims;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.JSInterop;

namespace DebrecenSpotter.Client.Pages;

public partial class Map
{
    [SupplyParameterFromQuery(Name = "spottingId")]
    public int? SpottingId { get; set; }

    private DotNetObjectReference<Map>? dotNetRef;
    private List<SightResponseDto> sights = [];
    private List<SpottingResponseDto> spottings = [];
    private SightResponseDto? selectedSight;
    private SpottingResponseDto? selectedSpotting;
    private int? currentUserId;
    private bool isAdmin;
    private bool isDeletingSelectedPoint;
    private bool spottingImageFailed;
    private MapMarkerFilter selectedMapMarkerFilter = MapMarkerFilter.All;
    private bool isMapFilterMenuOpen;
    private string? loadError;
    private bool isLoadingMapData = true;

    protected override async Task OnInitializedAsync()
    {
        var authenticationState = await AuthStateProvider.GetAuthenticationStateAsync();
        if (int.TryParse(authenticationState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            currentUserId = userId;
        }

        isAdmin = authenticationState.User.IsInRole("Admin");
    }

    private string MapFilterButtonLabel => selectedMapMarkerFilter switch
    {
        MapMarkerFilter.SightsOnly => "Filter map points, currently showing sights only",
        MapMarkerFilter.SpottingsOnly => "Filter map points, currently showing spottings only",
        MapMarkerFilter.LikedByMe => "Filter map points, currently showing points you liked",
        MapMarkerFilter.MySpottings => "Filter map points, currently showing your spottings",
        MapMarkerFilter.VisitedByMe => "Filter map points, currently showing sights you visited",
        _ => "Filter map points, currently showing all points"
    };

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        dotNetRef = DotNetObjectReference.Create(this);
        try
        {
            await JS.InvokeVoidAsync("debrecenMap.init", "debrecen-map", dotNetRef, Array.Empty<MapMarkerDto>());
        }
        catch (JSException)
        {
            loadError = "Could not initialize the map.";
            isLoadingMapData = false;
            await InvokeAsync(StateHasChanged);
            return;
        }

        await LoadMapDataAsync();
        await UpdateMapMarkersAsync("Could not display map points.");

        if (SpottingId is int spottingId)
        {
            if (spottings.Any(spotting => spotting.Id == spottingId))
            {
                await OnMarkerClicked("spotting", spottingId);
                try
                {
                    var focused = await JS.InvokeAsync<bool>("debrecenMap.focusMarker", "spotting", spottingId);
                    if (!focused)
                    {
                        loadError = "Could not locate the selected spotting on the map.";
                    }
                }
                catch (JSException)
                {
                    loadError = "Could not focus the map on the selected spotting.";
                }
            }
            else
            {
                loadError ??= "The selected spotting could not be found.";
            }
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadMapDataAsync()
    {
        loadError = null;
        var sightsFailed = false;
        var spottingsFailed = false;
        var sightsRequest = Http.GetFromJsonAsync<List<SightResponseDto>>("api/sights");
        var spottingsRequest = Http.GetFromJsonAsync<List<SpottingResponseDto>>("api/spottings");

        try
        {
            sights = await sightsRequest ?? throw new JsonException("The sights response was empty.");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            sights = [];
            sightsFailed = true;
        }

        try
        {
            var loadedSpottings = await spottingsRequest ?? throw new JsonException("The spottings response was empty.");
            var cutoff = DateTime.UtcNow.AddHours(-24);
            spottings = loadedSpottings.Where(spotting => spotting.TimeOfCreation >= cutoff).ToList();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            spottings = [];
            spottingsFailed = true;
        }

        if (sightsFailed && spottingsFailed)
        {
            loadError = "Could not load map points from the server.";
        }
        else if (sightsFailed || spottingsFailed)
        {
            loadError = "Some map points could not be loaded from the server.";
        }
        isLoadingMapData = false;
    }

    private List<MapMarkerDto> BuildMapMarkers()
    {
        var markers = new List<MapMarkerDto>(sights.Count + spottings.Count);

        if (selectedMapMarkerFilter is not MapMarkerFilter.SpottingsOnly and not MapMarkerFilter.MySpottings)
        {
            var filteredSights = selectedMapMarkerFilter switch
            {
                MapMarkerFilter.LikedByMe => sights.Where(s => s.IsLikedByCurrentUser),
                MapMarkerFilter.VisitedByMe => sights.Where(s => s.IsVisitedByCurrentUser),
                _ => sights
            };

            markers.AddRange(filteredSights.Select(s => new MapMarkerDto(
                s.Id,
                "sight",
                s.Name,
                s.Latitude,
                s.Longitude)));
        }

        if (selectedMapMarkerFilter is not MapMarkerFilter.SightsOnly and not MapMarkerFilter.VisitedByMe)
        {
            var filteredSpottings = selectedMapMarkerFilter switch
            {
                MapMarkerFilter.LikedByMe => spottings.Where(sp => sp.IsLikedByCurrentUser),
                MapMarkerFilter.MySpottings => spottings.Where(sp => sp.UserId == currentUserId),
                _ => spottings
            };

            markers.AddRange(filteredSpottings.Select(sp => new MapMarkerDto(
                sp.Id,
                "spotting",
                string.IsNullOrWhiteSpace(sp.Description) ? string.Empty : sp.Description,
                sp.Latitude,
                sp.Longitude)));
        }

        return markers;
    }

    private void ToggleMapFilterMenu()
    {
        isMapFilterMenuOpen = !isMapFilterMenuOpen;
        if (isMapFilterMenuOpen)
        {
            isCreateMenuOpen = false;
        }
    }

    private async Task SelectMapMarkerFilterAsync(MapMarkerFilter filter)
    {
        selectedMapMarkerFilter = filter;
        isMapFilterMenuOpen = false;

        if (!isLoadingMapData)
        {
            await UpdateMapMarkersAsync("Could not update map filters.");
        }
    }

    [JSInvokable]
    public async Task OnMarkerClicked(string type, int id)
    {
        isMapFilterMenuOpen = false;
        isCreateMenuOpen = false;

        if (string.Equals(type, "sight", StringComparison.OrdinalIgnoreCase))
        {
            selectedSight = sights.FirstOrDefault(s => s.Id == id);
            selectedSpotting = null;
            ResetSightCardState();
            ResetSpottingCardState();
        }
        else if (string.Equals(type, "spotting", StringComparison.OrdinalIgnoreCase))
        {
            selectedSpotting = spottings.FirstOrDefault(sp => sp.Id == id);
            selectedSight = null;
            ResetSpottingCardState();
        }

        StateHasChanged();
        if (selectedSight is not null)
        {
            await LoadSightGalleryAsync(selectedSight);
        }
    }

    private void CloseDetails()
    {
        selectedSight = null;
        selectedSpotting = null;
        CloseSightImageFocus();
        ResetSpottingCardState();
    }

    private string? ResolveImageUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        var apiOrigin = Http.BaseAddress is not null
            ? Http.BaseAddress.GetLeftPart(UriPartial.Authority)
            : "https://localhost:7207";

        return $"{apiOrigin}/{path.TrimStart('/')}";
    }

    private async Task LogoutAsync()
    {
        await AuthStateProvider.MarkUserAsLoggedOutAsync();
        Navigation.NavigateTo("/login");
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("debrecenMap.dispose");
        }
        catch (JSException)
        {
            // The page may be disposed after its JavaScript runtime has shut down.
        }

        dotNetRef?.Dispose();
    }

    private sealed class DeviceLocation
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

    private sealed record MapMarkerDto(
        int Id,
        string Type,
        string Title,
        double Latitude,
        double Longitude);

}