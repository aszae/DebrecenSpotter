using System.Net.Http.Json;
using System.Text.Json;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.JSInterop;

namespace DebrecenSpotter.Client.Pages;

public partial class Map
{
    private DotNetObjectReference<Map>? dotNetRef;
    private List<SightResponseDto> sights = new();
    private List<SpottingResponseDto> spottings = new();
    private SightResponseDto? selectedSight;
    private SpottingResponseDto? selectedSpotting;
    private string? loadError;
    private bool isLoadingMapData = true;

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
            return;
        }

        await LoadMapDataAsync();
        await UpdateMapMarkersAsync("Could not display map points.");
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
            sights = new();
            sightsFailed = true;
        }

        try
        {
            spottings = await spottingsRequest ?? throw new JsonException("The spottings response was empty.");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            spottings = new();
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

        markers.AddRange(sights.Select(s => new MapMarkerDto(
            s.Id,
            "sight",
            s.Name,
            s.Latitude,
            s.Longitude)));

        markers.AddRange(spottings.Select(sp => new MapMarkerDto(
            sp.Id,
            "spotting",
            string.IsNullOrWhiteSpace(sp.Description) ? "Spotting" : sp.Description,
            sp.Latitude,
            sp.Longitude)));

        return markers;
    }

    [JSInvokable]
    public void OnMarkerClicked(string type, int id)
    {
        if (string.Equals(type, "sight", StringComparison.OrdinalIgnoreCase))
        {
            selectedSight = sights.FirstOrDefault(s => s.Id == id);
            selectedSpotting = null;
            ResetSightCardState();
        }
        else if (string.Equals(type, "spotting", StringComparison.OrdinalIgnoreCase))
        {
            selectedSpotting = spottings.FirstOrDefault(sp => sp.Id == id);
            selectedSight = null;
        }

        StateHasChanged();
    }

    private void AddResolvedUrl(List<string> target, string? rawPath)
    {
        var resolved = ResolveImageUrl(rawPath);
        if (!string.IsNullOrWhiteSpace(resolved) && !target.Contains(resolved, StringComparer.OrdinalIgnoreCase))
        {
            target.Add(resolved);
        }
    }

    private void CloseDetails()
    {
        selectedSight = null;
        selectedSpotting = null;
        activeLightboxUrl = null;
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
